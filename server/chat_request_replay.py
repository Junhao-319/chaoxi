"""Share a single upstream chat turn across retries of that same send."""
import hashlib
import json
import re
import threading
import time


class _Turn:
    def __init__(self, fingerprint):
        self.fingerprint = fingerprint
        self.events = []
        self.ready = threading.Condition()
        self.finished_at = None

    def publish(self, event):
        with self.ready:
            self.events.append(event)
            self.ready.notify_all()

    def produce(self, generate):
        try:
            for event in generate():
                self.publish(event)
                if 'done' in event:
                    break
            else:
                self.publish({'done': {'ok': False, 'error': '回复未完成'}})
        except Exception:
            self.publish({'done': {'ok': False, 'error': '回复中断'}})
        finally:
            with self.ready:
                self.finished_at = time.monotonic()
                self.ready.notify_all()

    def subscribe(self):
        offset = 0
        while True:
            with self.ready:
                self.ready.wait_for(lambda: offset < len(self.events) or self.finished_at is not None)
                if offset == len(self.events):
                    return
                event = self.events[offset]
                offset += 1
            yield event


class ChatRequestReplay:
    def __init__(self, ttl=1200, max_turns=64):
        self.ttl = ttl
        self.max_turns = max_turns
        self.turns = {}
        self.lock = threading.Lock()

    def stream(self, request_id, text, media, generate):
        if not isinstance(request_id, str) or not re.fullmatch(r'[a-f0-9-]{32,36}', request_id):
            return generate()
        data = json.dumps([text, media], ensure_ascii=False, sort_keys=True)
        fingerprint = hashlib.sha256(data.encode()).digest()
        with self.lock:
            now = time.monotonic()
            for key, old in list(self.turns.items()):
                if old.finished_at is not None and now - old.finished_at >= self.ttl:
                    del self.turns[key]
            turn = self.turns.get(request_id)
            if turn is not None:
                if fingerprint != turn.fingerprint:
                    return iter([{'done': {'ok': False, 'error': '重试内容已变化，请重新发送'}}])
                return turn.subscribe()
            if len(self.turns) >= self.max_turns:
                finished = ((old.finished_at, key) for key, old in self.turns.items() if old.finished_at is not None)
                _, oldest = min(finished, default=(None, None))
                if oldest is None:
                    return iter([{'done': {'ok': False, 'error': '消息排队中，请稍后重试'}}])
                del self.turns[oldest]
            turn = self.turns[request_id] = _Turn(fingerprint)
            threading.Thread(target=turn.produce, args=(generate,), daemon=True).start()
            return turn.subscribe()

    def clear(self):
        with self.lock:
            self.turns.clear()
