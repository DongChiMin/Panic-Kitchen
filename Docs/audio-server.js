// Server tĩnh cục bộ cho Docs/audio-picker.html (chỉ nghe thử âm thanh).
// Chạy:  node Docs/audio-server.js   → mở http://127.0.0.1:8765
// Chỉ bind 127.0.0.1, chỉ phục vụ trang picker + thư mục audio được liệt kê bên dưới (đọc-only).
const http = require('http');
const fs = require('fs');
const path = require('path');

const PORT = Number(process.env.PORT) || 8765;
const DOCS = __dirname;
const ROOT = path.resolve(__dirname, '..');
const DL = 'C:/Users/Admin/Downloads/Output';
const ROUTES = {
  '/proj/': path.join(ROOT, 'Assets/Overcooked2_SelectedAssets/00_Shared/Audio'),
  '/ext/bj/': path.join(DL, 'BlockJam3D/Asset_BlockJam3D/Assets/AudioClip'),
  '/ext/bju/': path.join(DL, 'BlockJam3D/Asset_BlockJam3D/Assets/Audio/Sounds/BLJ_UI'),
  '/ext/ps/': path.join(DL, 'PocketSortUnityProject/ExportedProject/Assets/AudioClip'),
  '/shared/': path.join(ROOT, 'Assets/_Shared/Audio'), // nhạc/UI của dự án (audio-picker-4)
  // Đợt 2 (audio-picker-2.html)
  '/x/p/': path.join(ROOT, 'Assets/Overcooked2_SelectedAssets/00_Shared/Audio'),
  '/x/tm/': path.join(DL, 'TripleMatch3D/Assets/Resources/audio'),
  '/x/mf/': path.join(DL, 'MatchFactory/Assets/Assets/Resources/audio'),
  '/x/tt/': path.join(DL, 'TapTile/Assets/gameres/core/audio'),
  '/x/cb/': path.join(DL, 'ColorBlast/Asset_ColorBlast/Assets/AudioClip'),
  '/x/bm/': path.join(DL, 'BillMustBePaid/BillMustBePaid/Assets/AudioClip'),
  '/x/ms/': path.join(DL, 'MoneySort/ExportedProject/Assets_MoneySort/AudioClip'),
  '/x/sj/': path.join(DL, 'ShipJam_yoo_export/ExportedProject/Assets/Game/Audio'),
  '/x/oc/': path.join(DL, 'Overcooked2/OvercookedAsset/Assets'),
};
const TYPES = { '.ogg': 'audio/ogg', '.wav': 'audio/wav', '.mp3': 'audio/mpeg', '.html': 'text/html; charset=utf-8' };

function send(req, res, file) {
  fs.stat(file, (err, st) => {
    if (err || !st.isFile()) { res.writeHead(404); return res.end('not found'); }
    const type = TYPES[path.extname(file).toLowerCase()] || 'application/octet-stream';
    const range = /bytes=(\d*)-(\d*)/.exec(req.headers.range || '');
    if (range) {
      const start = range[1] ? parseInt(range[1], 10) : 0;
      const end = range[2] ? Math.min(parseInt(range[2], 10), st.size - 1) : st.size - 1;
      res.writeHead(206, { 'Content-Type': type, 'Accept-Ranges': 'bytes', 'Content-Range': `bytes ${start}-${end}/${st.size}`, 'Content-Length': end - start + 1 });
      return fs.createReadStream(file, { start, end }).pipe(res);
    }
    res.writeHead(200, { 'Content-Type': type, 'Accept-Ranges': 'bytes', 'Content-Length': st.size });
    fs.createReadStream(file).pipe(res);
  });
}

http.createServer((req, res) => {
  const url = decodeURIComponent(req.url.split('?')[0]);
  if (url === '/' || url === '/audio-picker.html') return send(req, res, path.join(DOCS, 'audio-picker.html'));
  if (/^\/audio-picker-\d\.html$/.test(url)) return send(req, res, path.join(DOCS, url.slice(1)));
  for (const [prefix, dir] of Object.entries(ROUTES)) {
    if (url.startsWith(prefix)) {
      const file = path.resolve(dir, url.slice(prefix.length));
      if (!file.startsWith(path.resolve(dir) + path.sep)) { res.writeHead(403); return res.end(); } // chặn ../
      return send(req, res, file);
    }
  }
  res.writeHead(404); res.end('not found');
}).listen(PORT, '127.0.0.1', () => console.log(`Audio picker: http://127.0.0.1:${PORT}`));
