// read-tab.js on a clip with known frames, in a cross-origin frame like YouTube's: node test.js [rate ...]; one rate per process runs side by side
// Each frame carries its own number as black / white blocks.
"use strict";
const fs = require("fs"), path = require("path"), os = require("os"), http = require("http");
const { execFileSync } = require("child_process");
const { chromium } = require("playwright");
const dir = fs.mkdtempSync(path.join(os.tmpdir(), "clip-"));
const RATES = { "60": 60, "30": 30, "60000/1001": 59.94, "50": 50, "24": 24 };
const ONLY = process.argv.slice(2);
if (ONLY.length) for (const r of Object.keys(RATES)) if (!ONLY.includes(r)) delete RATES[r];
const clip = r => path.join(dir, r.replace("/", "_") + ".webm");
for (const r of Object.keys(RATES))
  execFileSync("ffmpeg", ["-v", "error", "-f", "lavfi", "-i", `testsrc2=s=640x360:r=${r}:d=9`, "-vf",
    Array.from({ length: 12 }, (_, b) => `drawbox=x=${20 + b * 50}:y=140:w=50:h=80:color=black:t=fill,drawbox=x=${20 + b * 50}:y=140:w=50:h=80:color=white:t=fill:enable='gte(mod(floor(n/${2 ** b}),2),1)'`).join(","),
    "-c:v", "libvpx-vp9", "-deadline", "realtime", "-cpu-used", "8", "-g", "120", "-crf", "24", "-b:v", "0", "-pix_fmt", "yuv420p", "-y", clip(r)]);
const serve = fn => new Promise(ok => { const h = http.createServer(fn).listen(0, () => ok(h.address().port)); });
(async () => {
  const outer = await serve( (q, s) => { s.setHeader("content-type", "text/html"); s.end(`<!doctype html><title>reader-test</title><body style="margin:0"><button id=go>go</button><br><iframe id=f width=640 height=360 style="border:0"></iframe><script>${fs.readFileSync(path.join(__dirname, "read-tab.js"))}</script>`); });
  const inner = await serve( (q, s) => {
    const u = new URL(q.url, "http://x"), r = u.searchParams.get("r");
    if (u.pathname === "/v") {
      const b = fs.readFileSync(clip(r)), m = /bytes=(\d+)-(\d*)/.exec(q.headers.range || "bytes=0-"), a = +m[1], z = m[2] ? +m[2] : b.length - 1;
      s.writeHead(206, { "content-type": "video/webm", "accept-ranges": "bytes", "content-range": `bytes ${a}-${z}/${b.length}`, "content-length": z - a + 1 }); return s.end(b.subarray(a, z + 1));
    }
    s.setHeader("content-type", "text/html");
    s.end(`<!doctype html><body style="margin:0"><video id=v src="/v?r=${encodeURIComponent(r)}" width=640 height=360 muted preload=auto></video><script>
      onmessage = e => { v.currentTime = e.data; v.onseeked = () => v.requestVideoFrameCallback ? requestAnimationFrame(() => requestAnimationFrame(() => parent.postMessage("shown", "*"))) : 0; };
      const up = () => parent.postMessage("up", "*"); if (v.readyState >= 2) up(); else v.onloadeddata = up;</script>`);
  });
  const b = await chromium.launch({ executablePath: process.env.CHROME || "/opt/pw-browsers/chromium", headless: !process.env.DISPLAY, timeout: 20000, args: ["--auto-accept-this-tab-capture"] });
  const p = await b.newPage({ viewport: { width: 700, height: 420 } });
  let stage = "start"; p.on("console", m => { stage = m.text(); });
  p.on("pageerror", e => console.log("page error", String(e)));
  await p.goto("http://localhost:" + outer);
  const giveUp = setTimeout(() => { console.error(Object.keys(RATES) + " fps: gave up after 25 s at: " + stage); process.exit(1); }, 25000).unref();
  const rows = [];
  for (const r of Object.keys(RATES)) {
    await p.evaluate(u => new Promise(ok => { onmessage = () => ok(); f.src = u; }), "http://127.0.0.1:" + inner + "/?r=" + encodeURIComponent(r));
    rows.push(await p.evaluate(async ({ r, rate }) => {
      console.log("sharing the tab");
      window.R = window.R || await TabReader.open(f);
      console.log("shared");
      R.frame = f;
      const seek = async t => {
        await new Promise(ok => { onmessage = () => ok(); f.contentWindow.postMessage(t, "*"); setTimeout(ok, 1500); });
        // The shared picture runs behind the page: let it catch up.
        await R.next(70); await R.next(35);
      };
      const readNo = () => { const d = R.grab(640, 360); let n = 0; for (let k = 0; k < 12; k++) if (d[(180 * 640 + 45 + k * 50) * 4] > 128) n += 2 ** k; return n; };
      const t0 = performance.now(), got = await frameRate(R, seek, 8.34, 0.2), secs = (performance.now() - t0) / 1000;
      console.log("rate read");
      let exact = 0, worst = 0; const N = 40;
      for (let i = 0; i < N; i++) { const n = 10 + (i * 37) % Math.floor(rate * 7); await seek((n + 0.5) / rate); const e = Math.abs(readNo() - n); if (!e) exact++; worst = Math.max(worst, e); }
      return { clip: r, "read fps": got.fps, changes: got.changes, "seconds taken": secs.toFixed(1), "frame seeks exact": exact + "/" + N, "worst frames off": worst };
    }, { r, rate: RATES[r] }));
  }
  console.table(rows);
  await b.close(); fs.rmSync(dir, { recursive: true }); process.exit(0);
})().catch(e => { console.error(e); process.exit(1); });
