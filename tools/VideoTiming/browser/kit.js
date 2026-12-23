// The measuring run on real YouTube videos (T-1279): node kit.js <out folder> [video id ...]
//   node kit.js <out> --self   a local stand-in player instead of YouTube (checks the kit)
//   node kit.js <out> --sync   two real players kept together for 3 minutes
// Uses the Edge that comes with Windows, in its own empty profile: nobody's
// sign-ins. If YouTube asks to sign in or shows a check, the video is
// recorded as refused and skipped: never sign in, never retry around it.
//
// Per video it writes <id>.json: the frame rate read, how long it took, the
// frames around the hand-timed start and end (small pictures in <id>/), and a
// row of numbers per moment of the whole run (32x18 greys) to detect loads,
// cuts and prompts from. No video is saved.
"use strict";
const fs = require("fs"), path = require("path"), http = require("http"), os = require("os");
const { chromium } = require("playwright");
const [OUT, ...rest] = process.argv.slice(2);
const SELF = rest.includes("--self"), SYNC = rest.includes("--sync"), ids = rest.filter(x => !x.startsWith("--"));
const root = path.resolve(__dirname, "../../..");
const truth = SELF ? [{ vid: "selftest060", start: 3, end: 7, fps: 60, cat: "self" }] : JSON.parse(fs.readFileSync(path.join(__dirname, "../truth.json")));
const PICK = ["LSqmsPObQiI", "QF7HG9Y1Cuw", "hMflRJkDNNs", "kubSoPK6Qxo", "L_Jw0rZhnkQ", "aBfh1hbxdfM", "1Z91B08aDCY", "mCsP0_jT-k4", "xnKGOo3gqjw", "7FZZ9fMJ93w"];
const todo = SELF ? ["selftest060"] : ids.length ? ids : PICK;
fs.mkdirSync(OUT, { recursive: true });
const compare = fs.readFileSync(path.join(root, "site/ForestSite/wwwroot/compare.js"), "utf8");
const YT = compare.slice(compare.indexOf("const YT_ERRORS"), compare.indexOf("// --- the address"));
const listen = fn => new Promise(ok => { const h = http.createServer(fn).listen(0, "127.0.0.1", () => ok(h.address().port)); });
const log = (...a) => console.log(new Date().toISOString().slice(11, 19), ...a);

function standIn(q, s) {
  const u = new URL(q.url, "http://x");
  if (u.pathname === "/v") {
    const b = fs.readFileSync(path.join(OUT, "self.webm")), m = /bytes=(\d+)-(\d*)/.exec(q.headers.range || "bytes=0-"), a = +m[1], z = m[2] ? +m[2] : b.length - 1;
    s.writeHead(206, { "content-type": "video/webm", "accept-ranges": "bytes", "content-range": `bytes ${a}-${z}/${b.length}`, "content-length": z - a + 1 });
    return s.end(b.subarray(a, z + 1));
  }
  s.setHeader("content-type", "text/html");
  s.end(`<!doctype html><body style="margin:0;background:#000"><video id=v src=/v muted preload=auto style="width:100vw;height:100vh"></video><script>
    let on = false; const send = m => parent.postMessage(JSON.stringify(m), "*");
    const st = () => v.seeking ? 3 : v.ended ? 0 : v.paused ? 2 : 1;
    onmessage = e => { const m = JSON.parse(e.data);
      if (m.event === "listening") { if (!on) { on = true; send({ event: "onReady" }); setInterval(() => send({ event: "infoDelivery", info: { currentTime: v.currentTime, playerState: st(), duration: v.duration || 0, playbackRate: v.playbackRate } }), 250); } return; }
      if (m.func === "seekTo") v.currentTime = m.args[0]; if (m.func === "playVideo") v.play(); if (m.func === "pauseVideo") v.pause(); if (m.func === "setPlaybackRate") v.playbackRate = m.args[0]; };
    for (const n of ["seeking", "seeked", "playing", "pause", "ended"]) v.addEventListener(n, () => send({ event: "onStateChange", info: st() }));</script>`);
}

const PAGE = `
const wait = ms => new Promise(r => setTimeout(r, ms));
let P = [], R;
window.addEventListener("message", e => { for (const p of P) if (p.frame && e.source === p.frame.contentWindow) p.receive(e.data); });
async function up(boxes, vids) {
  P = vids.map((v, i) => { const p = new YtPlayer(document.getElementById(boxes[i]), () => {}); p.load(v, 0); return p; });
  const t0 = performance.now();
  while (!P.every(p => p.heard)) { if (performance.now() - t0 > 20000) return "the player never answered"; await wait(100); }
  // Play once, muted, so the player shows pictures (an advert would play here too).
  for (const p of P) { p.cmd("mute"); p.play(); }
  while (!P.every(p => p.state === 1 && p.duration > 0 && p.now() > 0.5)) {
    const bad = P.find(p => p.error); if (bad) return bad.error;
    if (performance.now() - t0 > 60000) return "never started playing";
    await wait(100);
  }
  for (const p of P) p.pause();
  await wait(500);
  return null;
}
let seekSlow = 0;
/// Resolves once the paused player shows t: not buffering, and the picture has stopped changing.
async function seekTo(t) {
  const p = P[0], t0 = performance.now();
  p.seek(t);
  await wait(60);
  let prev = R.grab(48, 27).slice(), same = 0;
  while (same < 3) {
    await R.next(35);
    const now = R.grab(48, 27).slice();
    same = p.state !== 3 && pictureChange(prev, now) < 0.05 ? same + 1 : 0; prev = now;
    if (performance.now() - t0 > 6000) { seekSlow++; return; }
  }
}
function grey(w, h) { const d = R.grab(w, h); let s = ""; for (let i = 0; i < d.length; i += 4) s += String.fromCharCode(Math.round(d[i] * .299 + d[i + 1] * .587 + d[i + 2] * .114)); return btoa(s); }
function still(w, h) { R.grab(w, h); return R.canvas.toDataURL("image/jpeg", 0.85).split(",")[1]; }
async function measure(v) {
  const out = { duration: P[0].duration };
  R = R || await TabReader.open(P[0].frame); R.frame = P[0].frame;
  let t0 = performance.now();
  // In the run, where the picture moves; late enough that 59.94 and 60 differ.
  const span = (v.end - v.start);
  out.rate = await frameRate(R, seekTo, Math.max(8.34, v.start + span * 0.5), 0.2);
  out.rateSeconds = (performance.now() - t0) / 1000;
  return out;
}
/// The whole run at double speed: a row per new picture, with the player's time.
async function scan(from, to) {
  const p = P[0], rows = [], t0 = performance.now();
  await seekTo(from); p.setRate(2); p.play();
  while (p.now() < to && performance.now() - t0 < (to - from) * 1000 + 60000) {
    if (!await R.next(500)) { if (p.state === 0) break; continue; }
    if (p.state === 1) rows.push([+p.now().toFixed(3), grey(32, 18)]);
  }
  p.pause(); p.setRate(1); await wait(400);
  return rows;
}
async function syncRun(refs, seconds) {
  const y = new PairSync(P), off = [], states = []; y.refs = refs; y.lineUp(0, true, performance.now());
  const t0 = performance.now(); let nudged = 0;
  while (performance.now() - t0 < seconds * 1000) {
    await wait(50); const now = performance.now(), s = (now - t0) / 1000;
    // Trouble on purpose: one side thrown elsewhere (its buffer goes) at 60 s and 120 s.
    if (s > 60 * (nudged + 1) && nudged < 2) { P[nudged].seek(P[nudged].now() + (nudged ? -4 : 3)); nudged++; }
    y.tick(now);
    states.push(P[0].state + "" + P[1].state);
    off.push([+s.toFixed(2), +(y.run(0) - y.run(1)).toFixed(3), P[0].state, P[1].state]);
  }
  P.forEach(p => p.pause());
  return { mode: y.mode, stats: y.stats, off };
}`;

(async () => {
  let ytOrigin = "https://www.youtube-nocookie.com", yt = YT;
  if (SELF) {
    require("child_process").execFileSync("ffmpeg", ["-v", "error", "-f", "lavfi", "-i", "testsrc2=s=640x360:r=60:d=9", "-c:v", "libvpx-vp9", "-deadline", "realtime", "-cpu-used", "8", "-g", "120", "-y", path.join(OUT, "self.webm")]);
    ytOrigin = "http://localhost:" + await listen(standIn);
    // listen() binds 127.0.0.1; localhost is another site to the browser, as YouTube is.
  }
  const port = await listen((q, s) => { s.setHeader("content-type", "text/html"); s.end(`<!doctype html><title>video timing</title><style>body{margin:0;background:#000}iframe{border:0;width:100%;height:100%}#a,#b{position:fixed;top:0;width:960px;height:540px}#b{left:960px;display:none}</style><div id=a></div><div id=b></div>`); });
  const b = await chromium.launch({ ...(SELF ? { executablePath: "/opt/pw-browsers/chromium" } : { channel: process.env.CHANNEL || "msedge" }), headless: SELF, args: ["--auto-accept-this-tab-capture", "--autoplay-policy=no-user-gesture-required"] });
  const ctx = await b.newContext({ viewport: { width: SYNC ? 1920 : 960, height: 540 } });
  async function open() {
    const p = await ctx.newPage();
    p.on("pageerror", e => log("page error", String(e)));
    await p.goto("http://127.0.0.1:" + port + "/");
    const elFn = fs.readFileSync(path.join(root, "site/ForestSite/wwwroot/app.js"), "utf8");
    const i = elFn.indexOf("function el(");
    await p.addScriptTag({ content: `const YT_ORIGIN = ${JSON.stringify(ytOrigin)};\n` + elFn.slice(i, elFn.indexOf("\n}", i) + 3) + yt
      + [path.join(__dirname, "read-tab.js"), path.join(__dirname, "../sync/pair-sync.js")].map(f => fs.readFileSync(f, "utf8").replace('"use strict";', "")).join("\n") + PAGE });
    return p;
  }
  if (SYNC) {
    const p = await open();
    await p.evaluate(() => { document.getElementById("b").style.display = "block"; });
    const [x, y] = (ids.length === 2 ? ids : ["1Z91B08aDCY", "9o0FsDdvJhI"]).map(id => truth.find(t => t.vid === id));
    const why = await p.evaluate(v => up(["a", "b"], v), [x.vid, y.vid]);
    const res = why ? { refused: why } : await p.evaluate(r => syncRun(r, 180), [x.start, y.start]);
    fs.writeFileSync(path.join(OUT, "sync.json"), JSON.stringify({ videos: [x.vid, y.vid], ...res }));
    log("sync:", why || JSON.stringify(res.stats)); await b.close(); process.exit(0);
  }
  for (const id of todo) {
    const v = truth.find(t => t.vid === id), res = { ...v };
    const p = await open();
    try {
      const why = await p.evaluate(x => up(["a"], [x]), id);
      if (why) { res.refused = why; log(id, "refused:", why); }
      else {
        Object.assign(res, await p.evaluate(x => measure(x), v));
        log(id, v.cat, "frame rate", res.rate.fps, "(moderator:", v.fps + ")", res.rateSeconds.toFixed(0) + " s");
        // The frames around the moderator's start and end, in the video's own frames.
        const dir = path.join(OUT, id); fs.mkdirSync(dir, { recursive: true });
        for (const key of ["start", "end"]) for (let k = -30; k <= 30; k++) {
          const f = Math.round(v[key] * v.fps) + k; if (f < 0) continue;
          const jpg = await p.evaluate(async t => { await seekTo(t); return still(960, 540); }, (f + 0.5) / v.fps);
          fs.writeFileSync(path.join(dir, `${key}_${k < 0 ? "m" : "p"}${String(Math.abs(k)).padStart(2, "0")}.jpg`), Buffer.from(jpg, "base64"));
        }
        log(id, "frames around start and end saved");
        res.scan = await p.evaluate(([a, z]) => scan(a, z), [Math.max(0, v.start - 15), Math.min(res.duration - 0.2, v.end + 10)]);
        res.seekSlow = await p.evaluate(() => seekSlow);
        log(id, res.scan.length, "moments read; slow seeks:", res.seekSlow);
      }
    } catch (e) { res.failed = String(e); log(id, "failed:", res.failed.slice(0, 200)); }
    fs.writeFileSync(path.join(OUT, id + ".json"), JSON.stringify(res));
    await p.close();
  }
  await b.close(); process.exit(0);
})();
