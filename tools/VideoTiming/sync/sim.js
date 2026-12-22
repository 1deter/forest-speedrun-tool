// The page as it is (site/ForestSite/wwwroot/compare.js, unchanged) and
// PairSync, each driving the same two simulated YouTube players over the same
// network trace, in simulated time: node sim.js [runs per case]
//
// The simulated player keeps the real one's habits: commands arrive late,
// playing starts late, a seek outside the buffer throws the buffer away, the
// time is reported 4 times a second. The network stalls by a seeded trace.
"use strict";
const fs = require("fs"), path = require("path");
const { chromium } = require("playwright");
const ROOT = path.resolve(__dirname, "../../..");
const read = f => fs.readFileSync(path.join(ROOT, "site/ForestSite/wwwroot", f), "utf8");

const SHIM = `
let T = 0, seq = 0; const timers = new Map();
performance.now = () => T; Date.now = () => T;
window.setTimeout = (f, d) => { timers.set(++seq, { at: T + (d || 0), f }); return seq; };
window.setInterval = (f, d) => { timers.set(++seq, { at: T + d, f, every: d }); return seq; };
window.clearTimeout = window.clearInterval = id => timers.delete(id);
window.requestAnimationFrame = () => 0; window.cancelAnimationFrame = () => {};
function advance(ms, each) {
  const end = T + ms;
  while (T < end) {
    T += 5;
    for (const [id, t] of [...timers]) if (t.at <= T && timers.has(id)) { if (t.every) t.at += t.every; else timers.delete(id); t.f(); }
    each && each();
  }
}
function rng(s) { return () => { s |= 0; s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
class Sim {
  constructor(seed, net) {
    this.r = rng(seed); this.net = net; this.t = 0; this.state = 5; this.want = false; this.lo = this.hi = 0;
    this.stallTo = 0; this.nextStall = net.every ? this.r() * net.every * 2000 : 1e12; this.last = 0; this.startAt = 0; this.bufferings = 0; this.reported = -1e9;
  }
  cmd(func, args) {
    const d = 20 + this.r() * 80;
    window.setTimeout(() => {
      if (func === "playVideo") { if (!this.want) { this.want = true; this.startAt = T + 40 + this.r() * 160; } }
      else if (func === "pauseVideo") { this.want = false; this.set(2); }
      else if (func === "seekTo") {
        this.t = args[0];
        // Seeks inside the buffer still cost a moment; outside they start over.
        if (this.t < this.lo || this.t > this.hi) { this.lo = this.hi = this.t; }
        this.startAt = Math.max(this.startAt, T + 100 + this.r() * 300);
        if (this.want) this.set(3);
      }
    }, d);
  }
  set(s) { if (s === this.state) return; if (s === 3) this.bufferings++; this.state = s; this.send({ event: "onStateChange", info: s }); }
  send(m) { this.out && this.out(m); }
  step() {
    const dt = (T - this.last) / 1000; this.last = T;
    if (T > this.nextStall) { this.stallTo = T + 300 + this.r() * this.net.len * 2000; this.nextStall = this.stallTo + this.r() * this.net.every * 2000; }
    if (T > this.stallTo && this.hi < this.t + 30) this.hi += dt * this.net.speed;
    if (this.want && T >= this.startAt) {
      if (this.state !== 1) this.set(this.hi - this.t > this.net.need ? 1 : 3);   // asked to play with nothing to play: buffering, not paused
      if (this.state === 1) { if (this.hi - this.t < 0.02) this.set(3); else this.t += dt; }
    }
    if (T - this.reported >= 250) { this.reported = T; this.send({ event: "infoDelivery", info: { currentTime: this.t, playerState: this.state, duration: 3600, playbackRate: 1 } }); }
  }
}
function attach(p, sim) {
  p.frame = { contentWindow: { postMessage: s => { const m = JSON.parse(s); if (m.event === "command" && !["mute", "unMute", "addEventListener"].includes(m.func)) sim.cmd(m.func, m.args); } } };
  sim.out = m => window.setTimeout(() => p.receive(m), 5 + sim.r() * 20);
  p.heard = true; p.duration = 3600;
}
let made = [];
function measure(sims, refs, start, seconds) {
  let playing = 0, off = [], jumps = 0, prev = sims.map(s => s.t), dead = 0, deadMax = 0;
  const seeks0 = sims.map(s => s.bufferings);
  advance(seconds * 1000, () => {
    sims.forEach(s => s.step());
    sims.forEach((s, i) => { if (Math.abs(s.t - prev[i]) > 0.05) jumps++; prev[i] = s.t; });
    if (sims[0].state === 1 && sims[1].state === 1) { playing++; off.push(Math.abs(sims[0].t - refs[0] - sims[1].t + refs[1])); dead = 0; }
    else { dead += 5; deadMax = Math.max(deadMax, dead); }
  });
  off.sort((a, b) => a - b);
  return { together: playing * 5 / 1000 / seconds, median: off[off.length >> 1] || 0, p95: off[Math.floor(off.length * .95)] || 0,
    jumps, bufferings: sims[0].bufferings + sims[1].bufferings - seeks0[0] - seeks0[1], longestStop: deadMax / 1000,
    ran: (sims[0].t - start) / seconds };
}
`;
const NETS = {
  "good":            { speed: 6, need: 0.3, every: 0, len: 0 },
  "short stalls":    { speed: 2.5, need: 0.5, every: 15, len: 1 },
  "slow":            { speed: 1.15, need: 1, every: 20, len: 1.5 },
  "choppy":          { speed: 1.4, need: 1, every: 12, len: 4 },
  "too slow to play": { speed: 0.9, need: 2, every: 0, len: 0 },
};
(async () => {
  const runs = +process.argv[2] || 30, secs = 180;
  const b = await chromium.launch(), out = [];
  for (const [name, net] of Object.entries(NETS)) for (const who of ["now", "new"]) {
    const page = await b.newPage();
    const errs = []; page.on("pageerror", e => errs.push(String(e)));
    await page.route("**/*", r => r.fulfill({ contentType: "text/html", body: "<!doctype html><main id=view></main>" }));
    await page.goto("http://sim.test/compare?a=aaaaaaaaaaa~60~100000&b=bbbbbbbbbbb~60~250000");
    const app = read("app.js"), cut = n => { const i = app.indexOf("function " + n + "("); return app.slice(i, app.indexOf("\n", i) + 1); };
    const fn = n => { const i = app.indexOf("function " + n + "("); return app.slice(i, app.indexOf("\n}", i) + 3); };
    await page.addScriptTag({ content: SHIM + "\nvar cleanup; const view = document.getElementById('view');\n" + fn("el") + fn("time") + cut("delta") + cut("show")
      + read("compare.js").replace('"use strict";', "") + "\n" + fs.readFileSync(path.join(__dirname, "pair-sync.js"), "utf8").replace('"use strict";', "") });
    const res = await page.evaluate(({ who, net, runs, secs }) => {
      const all = [], refs = [100, 250];
      // comparePage makes its own two players; catch them.
      YtPlayer.prototype.load = function () { made.push(this); };
      for (let k = 0; k < runs; k++) {
        T = 0; timers.clear(); made = [];
        const sims = [new Sim(k * 2 + 1, net), new Sim(k * 2 + 2, net)];
        if (who === "now") {
          comparePage();
          made.forEach((p, i) => attach(p, sims[i]));
          [...document.querySelectorAll("button")].find(x => x.textContent.includes("Play both")).click();
        } else {
          const P = [0, 1].map(() => new YtPlayer(document.createElement("div"), () => {}));
          P.forEach((p, i) => attach(p, sims[i]));
          const y = new PairSync(P); y.refs = refs; y.lineUp(0, true, T);
          window.setInterval(() => y.tick(T), 50);
        }
        advance(5000, () => sims.forEach(s => s.step()));
        all.push(measure(sims, refs, sims[0].t, secs));
        if (who === "now") cleanup();
        all[all.length - 1].end = sims.map(s => s.state + "/" + s.want).join(" ") + " worst " + all[all.length - 1].longestStop;
      }
      return all;
    }, { who, net, runs, secs });
    if (errs.length) console.log("page errors:", errs.slice(0, 3));
    if (process.env.TRACE) console.log(name, who, res.filter(r => r.longestStop > 20).map(r => r.end));
    const avg = k => res.reduce((a, r) => a + r[k], 0) / res.length;
    out.push({ network: name, page: who, "playing together": (avg("together") * 100).toFixed(0) + "%", "offset median ms": Math.round(avg("median") * 1000),
      "offset p95 ms": Math.round(avg("p95") * 1000), "jumps / 3 min": avg("jumps").toFixed(1), "bufferings / 3 min": avg("bufferings").toFixed(1),
      "worst stop s": Math.max(...res.map(r => r.longestStop)).toFixed(1), "speed": avg("ran").toFixed(2), "min speed": Math.min(...res.map(r => r.ran)).toFixed(2) });
    await page.close();
  }
  console.table(out);
  await b.close();
})();
