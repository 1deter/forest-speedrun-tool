// The replay bar of a spot's and a run's page: the tool's own
// (docs/mocks/T-0712-modes.html bar(), built in T-0783) minus what the site has
// not. It holds the clock and nothing of the map: the page draws the map from
// onTime and switches it from onView.
//
//   const bar = new ReplayBar({ onTime: t => map.setTime(t), onView: v => ... });
//   show(..., el("div", { class: "mapbox" }, canvas), bar.el);
//   bar.setLength(41.208, [14.63, 26.532]);   // seconds; the splits' marks, without the end
//   cleanup = () => bar.dispose();            // its keys are the whole page's
//
// Full screen (body.fs): the page moves bar.el there and adds the class fsbar.
// Uses el / runTime from app.js.
"use strict";

class ReplayBar {
  static SPEEDS = [0.5, 1, 2, 4];
  static FRAME = 1 / 30;   // a run's path is recorded 30 times a second

  /// views: the words on the right, [] = none; view: the one it starts in.
  constructor({ onTime = null, onView = null, views = ["2D", "3D", "FOLLOW"], view = "2D" } = {}) {
    this.time = 0; this.length = 0; this.speed = 1; this.playing = false;
    this.views = views; this.view = view; this.onTime = onTime; this.onView = onView;
    this.raf = 0; this.last = 0; this.held = false;

    this.done = el("b"); this.now = el("s"); this.marks = [];
    this.line = el("div", { class: "tl", role: "slider", tabindex: "0", "aria-label": "Replay time", "aria-valuemin": "0" }, this.done, this.now);
    this.play = el("button", { type: "button", class: "play", onclick: () => this.toggle() });
    this.clock = el("span"); this.total = el("i");
    this.pace = el("span", { class: "spv" });
    const speed = el("button", { type: "button", class: "spd", title: "Playback speed", onclick: () => this.nextSpeed() }, el("i", null, "SPEED"), " ", this.pace);
    this.words = views.map(v => el("button", { type: "button", title: v === "FOLLOW" ? "The camera moves with the picked run" : null, onclick: () => this.setView(v) }, v));
    this.drag = el("span");
    const key = (caps, word) => el("span", null, caps.map(c => el("kbd", null, c)), word);
    this.el = el("div", { class: "rb" }, this.line,
      el("div", { class: "rw" },
        el("span", { class: "lf" }, this.play, this.clock, this.total),
        speed,
        el("span", { class: "vw" }, views.length > 1 ? [el("kbd", null, "V"), el("span", { class: "words", role: "group", "aria-label": "View" }, this.words)] : null)),
      el("div", { class: "keys" }, key(["SPACE"], "PAUSE"), key(["← →"], "5 S"), key(["SHIFT + ← →"], "1 S"), key([", ."], "FRAME"),
        key(["↑ ↓"], "SPEED"), this.drag, key(["SCROLL"], "ZOOM")));

    // A click leaves no focus behind: SPACE stays play / pause after picking a speed with the mouse.
    this.el.addEventListener("click", e => { const b = e.detail && e.target.closest("button"); if (b) b.blur(); });
    this.line.addEventListener("pointerdown", e => {
      if (e.button !== 0) return;
      this.held = true;   // playback waits while the mark is held
      this.line.setPointerCapture(e.pointerId);
      this.seekTo(e.clientX);
    });
    this.line.addEventListener("pointermove", e => { if (this.held) this.seekTo(e.clientX); });
    for (const end of ["pointerup", "pointercancel"]) this.line.addEventListener(end, () => { this.held = false; });
    this.onKey = e => this.key(e);
    document.addEventListener("keydown", this.onKey);

    this.setSpeed(1);
    this.markView();
    this.markPlaying();
    this.setLength(0);
  }

  /// The longest run shown and where its splits are (seconds). Keeps the time.
  setLength(seconds, splits = []) {
    this.length = Math.max(0, seconds || 0);
    this.marks.forEach(m => m.remove());
    this.marks = splits.filter(t => t > 0 && t < this.length).map(t => el("u", { style: "left:" + t / this.length * 100 + "%" }));
    this.done.after(...this.marks);
    this.total.textContent = "/ " + runTime(this.length);
    this.line.setAttribute("aria-valuemax", this.length.toFixed(3));
    this.setTime(this.time);
  }

  setTime(t) {
    this.time = Math.max(0, Math.min(this.length, t));
    const at = (this.length ? this.time / this.length * 100 : 0) + "%", text = runTime(this.time);
    this.done.style.width = at; this.now.style.left = at;
    this.clock.textContent = text;
    this.line.setAttribute("aria-valuenow", this.time.toFixed(3)); this.line.setAttribute("aria-valuetext", text);
    if (this.onTime) this.onTime(this.time);
  }

  start() {
    if (this.playing || !this.length) return;
    if (this.time >= this.length) this.setTime(0);   // finished: from the start again
    this.playing = true; this.last = 0;
    this.markPlaying();
    this.raf = requestAnimationFrame(now => this.tick(now));
  }
  pause() { this.playing = false; cancelAnimationFrame(this.raf); this.markPlaying(); }
  toggle() { if (this.playing) this.pause(); else this.start(); }

  setSpeed(s) { this.speed = s; this.pace.textContent = s + "×"; }
  /// The button goes round; the keys stop at the ends.
  nextSpeed() { const s = ReplayBar.SPEEDS; this.setSpeed(s[(s.indexOf(this.speed) + 1) % s.length]); }
  stepSpeed(by) { const s = ReplayBar.SPEEDS; this.setSpeed(s[Math.max(0, Math.min(s.length - 1, s.indexOf(this.speed) + by))]); }

  setView(v) {
    if (v === this.view) return;
    this.view = v;
    this.markView();
    if (this.onView) this.onView(v);
  }

  dispose() { this.pause(); document.removeEventListener("keydown", this.onKey); }

  // --- inside ---

  tick(now) {
    if (!this.playing) return;
    if (this.last && !this.held) this.setTime(this.time + (now - this.last) / 1000 * this.speed);
    this.last = now;
    if (this.time >= this.length && !this.held) return this.pause();
    this.raf = requestAnimationFrame(t => this.tick(t));
  }
  seekTo(x) { const r = this.line.getBoundingClientRect(); this.setTime((x - r.left) / r.width * this.length); }
  markPlaying() { this.play.classList.toggle("on", this.playing); this.play.setAttribute("aria-label", this.playing ? "Pause" : "Play"); }
  markView() {
    this.words.forEach((w, i) => { const on = this.views[i] === this.view; w.classList.toggle("sel", on); w.setAttribute("aria-pressed", String(on)); });
    this.drag.replaceChildren(el("kbd", null, "DRAG"), this.view === "2D" ? "MOVE" : "TURN");
  }

  key(e) {
    if (e.defaultPrevented || e.ctrlKey || e.metaKey || e.altKey) return;
    const on = e.target instanceof Element ? e.target : document.body;
    if (on.closest("input, select, textarea, [contenteditable]")) return;
    if (e.key === " " && on.closest("a, button")) return;   // it presses what has the focus
    const step = e.shiftKey ? 1 : 5;
    switch (e.key) {
      case " ": if (!e.repeat) this.toggle(); break;
      case "ArrowLeft": this.setTime(this.time - step); break;
      case "ArrowRight": this.setTime(this.time + step); break;
      case ",": this.pause(); this.setTime(this.time - ReplayBar.FRAME); break;
      case ".": this.pause(); this.setTime(this.time + ReplayBar.FRAME); break;
      case "ArrowUp": this.stepSpeed(1); break;
      case "ArrowDown": this.stepSpeed(-1); break;
      case "v": case "V":
        if (this.views.length < 2) return;
        this.setView(this.views[(this.views.indexOf(this.view) + 1) % this.views.length]); break;
      default: return;
    }
    e.preventDefault();   // the page does not scroll under a key the bar took
  }
}
