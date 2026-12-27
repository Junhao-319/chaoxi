using UnityEngine;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text;
using System.Collections;
using System.IO;
using System;

public sealed class Home3DBreezeBridge : MonoBehaviour {
    [Serializable] class Message {
        public string type="chat-open",source="home3d",background,text,environment;
        public string tts="Breeze TTS 2";
        public bool blur=true,syncMemory=true,lipSync=true;
        public Vector3 position;
    }
    int port=18765;
    bool busy;
    void Awake(){
        var args=Environment.GetCommandLineArgs();
        for(int i=0;i<args.Length;i++){
            string value=args[i]=="--chaoxi-bridge"&&i+1<args.Length?args[i+1]:
                args[i].StartsWith("--chaoxi-bridge=")?args[i].Substring("--chaoxi-bridge=".Length):"";
            if(ushort.TryParse(value,out var p)&&p>0)port=p;
        }
    }
    public IEnumerator Open(string line){
        if(busy)yield break;
        busy=true;
        try{
            yield return new WaitForEndOfFrame();
            var msg=new Message{text=line,position=transform.position,environment=GetComponent<Home3DEnvironmentController>().Status};
            Texture2D frame=null;
            try{
                var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Chaoxi");
                Directory.CreateDirectory(dir);
                frame=ScreenCapture.CaptureScreenshotAsTexture();
                var path=Path.Combine(dir,"home3d_bg.png");
                File.WriteAllBytes(path,frame.EncodeToPNG());
                msg.background=path;
            }catch(IOException){}catch(UnauthorizedAccessException){}finally{if(frame)Destroy(frame);}
            var json=JsonUtility.ToJson(msg);
            var req=Post(port,"/home3d/chat-open",json);
            while(!req.IsCompleted)yield return null;
            if(req.Status==TaskStatus.RanToCompletion&&req.Result!=null)yield break;
            try{
                if(msg.background!=null)File.WriteAllText(Path.Combine(Path.GetDirectoryName(msg.background),"home3d_event.json"),json);
            }catch(IOException){}catch(UnauthorizedAccessException){}
            var voice=Post(18765,"/speak",JsonUtility.ToJson(new Speech{text=line}));
            while(!voice.IsCompleted)yield return null;
            if(voice.Status==TaskStatus.RanToCompletion&&voice.Result!=null)PlayWave(voice.Result);
        }finally{busy=false;}
    }
    static async Task<byte[]> Post(int port,string route,string json){
        try {
            using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false});
            client.Timeout=TimeSpan.FromSeconds(3);
            using var data=new StringContent(json,Encoding.UTF8,"application/json");
            using var result=await client.PostAsync($"http://127.0.0.1:{port}{route}",data).ConfigureAwait(false);
            return result.IsSuccessStatusCode?await result.Content.ReadAsByteArrayAsync().ConfigureAwait(false):null;
        } catch(HttpRequestException){return null;}catch(OperationCanceledException){return null;}
    }
    void PlayWave(byte[] b){
        if(b.Length<44||Encoding.ASCII.GetString(b,0,4)!="RIFF"||BitConverter.ToInt16(b,20)!=1||BitConverter.ToInt16(b,34)!=16)return;
        int channels=BitConverter.ToInt16(b,22),hz=BitConverter.ToInt32(b,24);
        if(channels<1||channels>2||hz<8000||hz>96000)return;
        for(int i=12;i<=b.Length-8;){
            int size=BitConverter.ToInt32(b,i+4);
            if(size<0||size>b.Length-i-8)return;
            if(Encoding.ASCII.GetString(b,i,4)=="data"&&size>=2*channels){
                int frames=size/(2*channels);
                var samples=new float[frames*channels];
                for(int j=0;j<samples.Length;j++)samples[j]=BitConverter.ToInt16(b,i+8+j*2)/32768f;
                var clip=AudioClip.Create("Breeze",frames,channels,hz,false);
                clip.SetData(samples,0);
                GetComponent<AudioSource>().PlayOneShot(clip);
                Destroy(clip,clip.length+1);return;
            }
            i+=8+size+(size%2);
        }
    }
    [Serializable] class Speech {public string text,style="auto";}
}

