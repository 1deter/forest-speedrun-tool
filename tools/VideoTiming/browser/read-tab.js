// Reading a video's frame rate and frames in the viewer's own browser
// (T-1279, prototype). The page asks to share its own tab, so it sees the
// pixels the embedded player shows; the player itself gives neither.
"use strict";

class TabReader {
  /// From a click: the browser asks the viewer to share this tab.
  static async open(frame) {
    const stream = await navigator.mediaDevices.getDisplayMedia({
      video: { frameRate: { ideal: 60 }, cursor: "never" }, audio: false, preferCurrentTab: true, selfBrowserSurface: "include" });
    const r = new TabReader();
    r.stream = stream; r.frame = frame;
    r.video = document.createElement("video");
    r.video.muted = true; r.video.srcObject = stream;
    // A tab where nothing moves sends no picture at all, and play() waits for
    // the first one: repaint one pixel until it is here.
    const dot = document.createElement("i");
    dot.style.cssText = "position:fixed;right:0;bottom:0;width:1px;height:1px;";
    document.body.append(dot);
    let k = 0;
    const blink = setInterval(() => { dot.style.background = ++k % 2 ? "#000" : "#111"; }, 30);
    try { await r.video.play(); } finally { clearInterval(blink); dot.remove(); }
    r.canvas = document.createElement("canvas");
    r.g = r.canvas.getContext("2d", { willReadFrequently: true });
    return r;
  }
  close() { for (const t of this.stream.getTracks()) t.stop(); }
  /// The player's box out of the tab's picture, scaled to w x h.
  grab(w, h) {
    const b = this.frame.getBoundingClientRect(), k = this.video.videoWidth / innerWidth;
    this.canvas.width = w; this.canvas.height = h;
    this.g.drawImage(this.video, b.left * k, b.top * k, b.width * k, b.height * k, 0, 0, w, h);
    return this.g.getImageData(0, 0, w, h).data;
  }
  /// The next picture the tab shows after now.
  next(ms) {
    return new Promise(done => {
      const t = setTimeout(() => done(false), ms);
      this.video.requestVideoFrameCallback(() => { clearTimeout(t); done(true); });
    });
  }
}

/// The mean change between two small pictures (0..255).
function pictureChange(a, b) {
  let d = 0;
  for (let i = 0; i < a.length; i += 4) d += Math.abs(a[i] - b[i]) + Math.abs(a[i + 1] - b[i + 1]) + Math.abs(a[i + 2] - b[i + 2]);
  return d / (a.length * 0.75);
}

/// The frame rate by stepping, not by playing: ask the paused player for
/// times 1/240 s apart and count how often the picture changes. seek(t) must
/// resolve once the player shows t. Playing would be capped by the screen.
/// Returns { fps, changes, span }: the nearest rate YouTube keeps.
const YT_RATES = [23.976, 24, 25, 29.97, 30, 48, 50, 59.94, 60];
async function frameRate(reader, seek, from, span) {
  const step = 1 / 240, n = Math.round(span / step), at = [];
  let prev = null;
  for (let i = 0; i <= n; i++) {
    await seek(from + i * step);
    const p = reader.grab(96, 54).slice();
    if (prev && pictureChange(prev, p) > 0.15) at.push(from + i * step);
    prev = p;
  }
  // The smallest gap that explains the changes; still pictures only skip whole frames.
  let best = null;
  for (const r of YT_RATES) {
    let bad = 0;
    for (const t of at) { const f = t * r, late = f - Math.floor(f + 1e-6); if (late / r > step * 1.5) bad++; }
    const seen = at.length / (span * r);
    if (at.length && bad / at.length < 0.1 && (!best || seen > best.seen)) best = { fps: r, seen, bad };
  }
  return { fps: best && best.fps, changes: at.length, span };
}
