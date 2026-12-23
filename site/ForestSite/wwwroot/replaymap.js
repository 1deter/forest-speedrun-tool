// The map block of a spot's and a run's page: the 2D map (map.js), the 3D view
// (map3d.js, loaded the first time it is asked for), the replay bar under them
// (replay.js) and the same over the whole window (FULL SCREEN, Esc leaves).
//
//   const rm = new ReplayMap({ title, zones, onTime, onPick, onDot });
//   show(..., rm.el);                         // the map and its bar, inside the page's .mapcol
//   rm.setRuns(runs, true);                   // true: fit them in view
//   rm.setFocus(id);                          // the run with the larger dot, the one FOLLOW rides with
//   rm.setMarks({ run, events, buildings });  // or null
//   rm.setNote("No runs");                    // words over the map, "" = none
//   rm.bar.setLength(41.208, [14.63]);        // the page says how long the replay is
//   cleanup = () => rm.dispose();
//
// A run: { id, color, path: [[t, x, y, z, speed]...] } and for the list in full
// screen name, time (seconds), own. It goes to both maps untouched. shown: false
// or no color = off the map, an empty dot in the list.
// onPick(run, t): a line was clicked (the clock is there already). onDot(id): a
// dot in the list was pressed; without onDot the dots are no buttons.
// Uses el / runTime from app.js, RunMap, ReplayBar.
"use strict";

class ReplayMap {
  constructor({ title = "", zones = [], onTime = null, onPick = null, onDot = null } = {}) {
    this.title = title; this.zones = zones; this.onTime = onTime; this.onPick = onPick; this.onDot = onDot;
    this.runs = []; this.focus = null; this.marks = null; this.gone = false;
    this.view3d = null; this.loading = null;
    this.full = null;    // the full screen's own elements while it is open
    this.speeds = [];    // its list's speeds: [run, span]

    this.canvas = el("canvas", { class: "map", role: "img", "aria-label": "Map of the route" });
    this.canvas3d = el("canvas", { class: "map", role: "img", "aria-label": "3D view of the route", hidden: true });
    this.note = el("div", { class: "mapnote", role: "status", hidden: true });
    // The stage moves between the page and the full screen as one piece, so the
    // view, the zoom and the 3D picture stay.
    this.stage = el("div", { class: "stage" }, this.canvas, this.canvas3d, this.note);
    this.open = el("button", { type: "button", class: "act", onclick: e => this.enter(!e.detail) }, "Full screen");
    this.box = el("div", { class: "mapbox" }, this.stage, el("div", { class: "onmap" }, this.open));

    this.map = new RunMap(this.canvas);
    this.map.setZones(zones);
    this.pagePad = this.map.pad;
    const pick = (run, t) => { this.bar.pause(); this.bar.setTime(t); if (this.onPick) this.onPick(run, t); };
    this.map.onPick = pick;
    this.hooks = { onPick: pick };
    this.bar = new ReplayBar({ onTime: t => this.time(t), onView: v => this.setView(v) });
    this.el = el("div", null, this.box, this.bar.el);

    this.onKey = e => { if (e.key === "Escape" && this.full && !e.defaultPrevented) { e.preventDefault(); this.exit(); } };
    document.addEventListener("keydown", this.onKey);
  }

  /// The runs on the map (and, off it, the ones the full screen's list keeps).
  setRuns(runs, refit = false) {
    this.runs = runs;
    const shown = this.shown();
    this.map.setRuns(shown, refit);
    if (this.view3d) this.view3d.setRuns(shown, refit);
    if (this.full) this.legend();
    this.time(this.bar.time);
  }
  setFocus(id) { this.focus = id; this.map.setFocus(id); if (this.view3d) this.view3d.setFocus(id); }
  setMarks(marks) { this.marks = marks; this.map.setMarks(marks); if (this.view3d) this.view3d.setMarks(marks); }
  setNote(text) { this.said = text; this.say(text); }

  dispose() {
    this.gone = true;
    if (this.full) this.exit();
    document.removeEventListener("keydown", this.onKey);
    this.bar.dispose();
    RunMap.terrain.maps.delete(this.map);   // or every page opened keeps its map and runs for good
    if (this.view3d) this.view3d.dispose();
  }

  // --- inside ---

  shown() { return this.runs.filter(r => r.color && r.shown !== false); }
  say(text) { this.note.textContent = text || ""; this.note.hidden = !text; }

  /// The replay bar's clock moved.
  time(t) {
    this.map.setTime(t);
    if (this.view3d) this.view3d.setTime(t);
    for (const [run, span] of this.speeds) {
      const at = RunMap.at(run.path, t), text = at ? at[4].toFixed(1) + " m/s" : "";
      if (span.textContent !== text) span.textContent = text;
    }
    if (this.onTime) this.onTime(t);
  }

  async setView(v) {
    if (v !== "2D" && !this.view3d && !await this.load3d()) return;
    const now = this.bar.view, flat = now === "2D";   // another word may have been picked while it loaded
    if (this.gone || !this.view3d) return;
    this.canvas.hidden = !flat; this.canvas3d.hidden = flat;
    if (!flat) this.view3d.setMode(now === "FOLLOW" ? "follow" : "orbit");
    this.view3d.setVisible(!flat);
    if (flat) this.map.draw();
  }

  /// map3d.js (three.js) the first time it is needed; its URL carries a version
  /// (index.html's data-map3d-src). False: it did not start, back to 2D.
  async load3d() {
    if (!this.loading) {
      const src = (document.querySelector("[data-map3d-src]") || { dataset: {} }).dataset.map3dSrc || "/map3d.js";
      this.say("Loading 3D");
      this.canvas.hidden = true; this.canvas3d.hidden = false;   // shown first: the first fit needs its size
      this.loading = import(src).then(mod => mod.create(this.canvas3d, this.hooks)).then(v => {
        if (this.gone) return v.dispose();
        v.setZones(this.zones); v.setFocus(this.focus); v.setRuns(this.shown(), true);
        v.setMarks(this.marks); v.setTime(this.bar.time);
        this.view3d = v;
        this.say(this.said);
      });
    }
    try { await this.loading; return true; } catch (e) {
      this.loading = null;
      if (this.gone) return false;
      console.warn("3D did not start: " + (e && e.message || e));
      this.canvas.hidden = false; this.canvas3d.hidden = true;
      this.bar.setView("2D");
      this.say("3D did not start");
      return false;
    }
  }

  // --- full screen ---

  /// byKey: opened from the keyboard. Only then does a button get the focus,
  /// here and on the way out - or SPACE would press it in place of playing.
  enter(byKey = false) {
    if (this.full) return;
    this.byKey = byKey;
    this.scroll = window.scrollY;
    this.leave = el("button", { type: "button", class: "act x", onclick: () => this.exit() }, el("kbd", null, "ESC"), "Exit full screen");
    this.list = el("div", { class: "legend" });
    this.full = el("div", { class: "fsview", role: "dialog", tabindex: "-1", "aria-modal": "true", "aria-label": "Replay, full screen" },
      this.fsmap = el("div", { class: "fsmap" }), el("div", { class: "fstop" }, el("span", { class: "fst" }, this.title), this.leave), this.list);
    this.move(() => {
      this.fsmap.append(this.stage);
      this.bar.el.classList.add("fsbar");
      this.full.append(this.bar.el);
      document.body.append(this.full);
      document.body.classList.add("fs");
      this.map.pad = { top: 64, bottom: 150, side: 48 };   // the title's line, the bar and its keys
    });
    this.legend();
    this.time(this.bar.time);
    (byKey ? this.leave : this.full).focus({ preventScroll: true });
  }

  exit() {
    const pad = this.pagePad;
    this.move(() => {
      this.box.prepend(this.stage);
      this.bar.el.classList.remove("fsbar");
      this.el.append(this.bar.el);
      this.full.remove();
      document.body.classList.remove("fs");
      this.map.pad = pad;
    });
    this.full = null; this.speeds = [];
    if (this.gone) return;   // the page is being left
    window.scrollTo(0, this.scroll);
    if (this.byKey) this.open.focus({ preventScroll: true });
  }

  /// Moves the stage; what the 2D map shows grows or shrinks with its box
  /// (a view nobody moved is fitted again by the map itself).
  move(how) {
    const c = this.canvas, size = () => Math.min(c.clientWidth, c.clientHeight), was = size();
    how();
    const now = size();
    if (was && now && this.map.view && !this.map.fitted) { this.map.view.scale *= now / was; this.map.draw(); }
  }

  /// The runs in the corner, each with its speed at the clock.
  legend() {
    this.speeds = [];
    this.list.replaceChildren(...this.runs.map(run => {
      const on = !!run.color && run.shown !== false, style = "--c:" + (run.color || "#777"), cls = "dot" + (on ? "" : " off");
      const speed = el("span", { class: "sp" });
      if (on) this.speeds.push([run, speed]);
      return el("div", { class: "lrow" + (run.own ? " own" : "") + (on ? "" : " off") },
        el("span", { class: "dc" }, this.onDot
          ? el("button", { type: "button", class: cls, style, title: on ? "Hide from the map" : "Show on the map", "aria-label": run.name + " on the map", "aria-pressed": String(on), "data-run": run.id, onclick: e => this.dot(run.id, !e.detail) })
          : el("span", { class: cls, style })),
        el("span", { class: "n" }, run.name), el("span", { class: "tm" }, runTime(run.time)), speed);
    }));
  }
  /// The page answers a dot with setRuns, which draws the list again: the keyboard's focus stays on the dot.
  dot(id, byKey) {
    this.onDot(id);
    if (!byKey) return this.full.focus({ preventScroll: true });
    const again = [...this.list.querySelectorAll("button")].find(b => b.dataset.run === String(id));
    if (again) again.focus({ preventScroll: true });
  }
}
