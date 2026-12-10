/* 空壳：不缓存、不导航，只为了让还记着旧 SW 的客户端能干净退役。 */
self.addEventListener('install', function () { self.skipWaiting(); });
self.addEventListener('activate', function (e) {
  e.waitUntil(self.registration.unregister().then(function () { return true; }).catch(function () {}));
});
self.addEventListener('fetch', function () {});
