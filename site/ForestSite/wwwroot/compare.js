// forest.deter.cloud: /compare - two YouTube videos timed by frame, side by
// side (the moderators' retiming tools' job first, comparing two runs second;
// author, 2026-12-22; mock docs/mocks/T-0961-site.html). Each side is a video
// with its frame rate, a start, an end and splits set frame by frame; the
// table times every split of both and the difference; the bar plays the two
// together, lined up at their starts or at a split.
//
// Everything lives in the page's address (?a=...&b=...&n=...), so the link
// is the share - nothing is stored on the server.
//
// The players are youtube-nocookie.com embeds driven by the IFrame API's
// own postMessage protocol - no YouTube script on this page (the CSP allows
// the frame and nothing else of YouTube's: docs/website.md *Security*).
// In this file: links, YtPlayer (one player), PairSync (two kept together),
// the address, the page. Uses el / runTime / delta / show from app.js.
"use strict";

pages.compare = { tab: "compare", wide: true, open: () => comparePage() };

const YT_ORIGIN = "https://www.youtube-nocookie.com";
const YT_ID = /^[A-Za-z0-9_-]{11}$/;
const CMP_MAX_SPLITS = 100;
const CMP_RATES = [60, 50, 30, 25, 24];
const CMP_SPEEDS = [0.25, 0.5, 1, 1.5, 2];   // YouTube plays no faster than 2x

/// A YouTube link (youtube.com/watch?v=, youtu.be/, /shorts/, /live/,
/// /embed/, or a bare 11-character id) -> { id, t } (t: the link's own
/// start time in seconds), or null for anything else.
function youtubeId(text) {
  text = (text || "").trim();
  if (YT_ID.test(text)) return { id: text, t: 0 };
  let u;
  try { u = new URL(/^[a-z][a-z0-9+.-]*:/i.test(text) ? text : "https://" + text); } catch (e) { return null; }
  if (u.protocol !== "https:" && u.protocol !== "http:") return null;
  const host = u.hostname.toLowerCase().replace(/^(www|m|music)\./, "");
  const parts = u.pathname.split("/").filter(Boolean);
  let id = null;
  if (host === "youtu.be") id = parts[0];
  else if (host === "youtube.com" || host === "youtube-nocookie.com") {
    if (parts[0] === "watch") id = u.searchParams.get("v");
    else if (["embed", "shorts", "live", "v"].includes(parts[0])) id = parts[1];
  }
  if (!id || !YT_ID.test(id)) return null;
  return { id, t: linkSeconds(u.searchParams.get("t") || u.searchParams.get("start") || "") };
}
/// "90", "90s", "1m30s", "1h2m3s" -> seconds; anything else 0.
function linkSeconds(s) {
  const m = /^(?:(\d+)h)?(?:(\d+)m)?(?:(\d+)s?)?$/.exec(s);
  return s && m ? (+(m[1] || 0)) * 3600 + (+(m[2] || 0)) * 60 + (+(m[3] || 0)) : 0;
}

const YT_ERRORS = {
  2: "YouTube says that is not a valid video.",
  5: "The browser's player could not play this video.",
  100: "The video was not found - removed or private.",
  101: "YouTube will not play this video here: the uploader does not allow it on other sites, or it is unavailable (removed / private).",
  150: "YouTube will not play this video here: the uploader does not allow it on other sites, or it is unavailable (removed / private).",
  153: "YouTube refused the player (no referrer reached it - a browser setting or an extension).",
};

/// One embedded player, driven by postMessage. `time` is the last time the
/// player reported (or we seeked to), `at` when; while playing, now()
/// runs on from there at the playback rate.
let ytSeq = 0;
class YtPlayer {
  constructor(box) {
    this.box = box; this.frame = null; this.uid = ++ytSeq; this.knock = 0;
    this.reset();
  }
  reset() {
    this.state = -1; this.time = 0; this.at = performance.now(); this.rate = 1; this.duration = 0;
    this.heard = false; this.up = false; this.error = null; this.silent = false; this.hold = 0; this.moves = 0;
    this.first = 0; this.cueing = false; this.cueUntil = 0;
    // When it was asked to stand still at `time`, 0 = not. Until the next play the clock does
    // not run on, whatever answers to earlier commands still come in.
    this.placed = 0;
  }
  /// Shows the video, paused at t (seconds) once the player is up.
  load(id, t) {
    clearInterval(this.knock);
    this.reset();
    this.first = t || 0;
    const q = new URLSearchParams({ enablejsapi: "1", origin: location.origin, playsinline: "1", rel: "0", iv_load_policy: "3" });
    const f = el("iframe", {
      src: YT_ORIGIN + "/embed/" + id + "?" + q, title: "YouTube video player",
      allow: "autoplay; encrypted-media; picture-in-picture; fullscreen",
      referrerpolicy: "strict-origin-when-cross-origin",
    });
    f.addEventListener("load", () => this.listen());
    this.frame = f;
    this.box.replaceChildren(f);
  }
  /// The API's handshake: say "listening" until the player answers.
  listen() {
    let tries = 0;
    clearInterval(this.knock);
    this.knock = setInterval(() => {
      if (this.heard || !this.frame) { clearInterval(this.knock); return; }
      if (++tries > 40) { clearInterval(this.knock); this.silent = true; return; }
      this.post({ event: "listening", id: this.uid, channel: "widget" });
    }, 250);
  }
  dispose() { clearInterval(this.knock); this.frame = null; this.reset(); }
  post(msg) { if (this.frame && this.frame.contentWindow) this.frame.contentWindow.postMessage(JSON.stringify(msg), YT_ORIGIN); }
  cmd(func, ...args) { this.post({ event: "command", func, args, id: this.uid, channel: "widget" }); }
  receive(data) {
    let m;
    try { m = typeof data === "string" ? JSON.parse(data) : data; } catch (e) { return; }
    if (!m || typeof m !== "object") return;
    if (!this.heard) {
      this.heard = true; this.silent = false;
      for (const ev of ["onReady", "onStateChange", "onPlaybackRateChange", "onError"]) this.cmd("addEventListener", ev);
    }
    // Playing long after it was placed: the viewer pressed play in the video itself.
    if (this.placed && this.state === 1 && performance.now() - this.placed > 1500) { this.placed = 0; this.at = performance.now(); }
    const info = m.info;
    if (m.event === "onReady" && !this.up) {
      this.up = true;
      // A loaded video shows no frame until it has played: play it muted
      // from there (browsers allow that) and pause on the first frame.
      this.cueing = "play"; this.cueUntil = performance.now() + 20000;
      this.cmd("mute"); this.seek(this.first); this.cmd("playVideo");
    }
    if (m.event === "onError") this.error = YT_ERRORS[info] || "YouTube could not play this video (error " + info + ").";
    else if (m.event === "onStateChange" && typeof info === "number") this.setState(info);
    else if ((m.event === "infoDelivery" || m.event === "initialDelivery") && info && typeof info === "object") {
      if (typeof info.playerState === "number") this.setState(info.playerState);
      if (typeof info.playbackRate === "number" && info.playbackRate > 0) { this.time = this.now(); this.at = performance.now(); this.rate = info.playbackRate; }
      if (typeof info.duration === "number") this.duration = info.duration;
      // Right after a seek the player can still report the old place.
      if (typeof info.currentTime === "number" && isFinite(info.currentTime) && performance.now() > this.hold) {
        // currentTimeLastUpdated_: when the player read it (epoch seconds).
        const age = typeof info.currentTimeLastUpdated_ === "number" ? Date.now() - info.currentTimeLastUpdated_ * 1000 : 0;
        this.time = info.currentTime; this.at = performance.now() - (age > 0 && age < 1000 ? age : 0);
      }
    }
  }
  setState(s) {
    if (s === this.state) return;
    const before = this.state;
    this.time = this.now(); this.at = performance.now(); this.state = s;
    if (!this.cueing) return;
    // Cueing: paused once it played, then back to the exact frame.
    // (Not when it was blocked and the viewer pressed play much later. A slow
    // one that began to load in time is still cueing.)
    if (this.cueing === "play" && before !== 3 && performance.now() > this.cueUntil) this.uncue();
    else if (s === 1 && this.cueing === "play") { this.cueing = "pause"; this.cmd("pauseVideo"); }
    else if (s === 2 && this.cueing === "pause") { this.uncue(); this.seek(this.first); }
  }
  /// The first frame is there, or the page moves the video before it was.
  uncue() { this.up = true; if (this.cueing) { this.cueing = false; this.cmd("unMute"); } }
  get ready() { return this.heard && !this.error; }
  /// Playing for the viewer: not the moment that shows the first frame.
  get playing() { return this.state === 1 && !this.cueing; }
  now() { return this.state === 1 && !this.placed ? this.time + (performance.now() - this.at) / 1000 * this.rate : this.time; }
  seek(t) {
    t = Math.max(0, this.duration > 0 ? Math.min(t, this.duration) : t);
    this.time = t; this.at = performance.now(); this.hold = this.at + 600; this.moves++;
    this.cmd("seekTo", t, true);
  }
  play() { this.uncue(); this.placed = 0; this.moves++; this.cmd("playVideo"); }
  /// Draws its picture again, its time and number unchanged: a frame off and back (T-1353). The
  /// player's own time reports wait meanwhile. Not when it was moved or played in between.
  redraw(off, ms) {
    const t = this.time, moves = this.moves;
    this.hold = performance.now() + 600 + ms;
    this.cmd("seekTo", off, true);
    setTimeout(() => { if (this.frame && this.moves === moves) { this.cmd("seekTo", t, true); this.hold = performance.now() + 600; } }, ms);
  }
  pause() { this.uncue(); this.cmd("pauseVideo"); }
  /// Paused at t. A video that never played starts when it is sought, hence the second pause.
  place(t) { this.pause(); this.seek(t); this.placed = performance.now(); if (this.state !== 2) this.cmd("pauseVideo"); }
  setRate(r) { this.cmd("setPlaybackRate", r); }
}

// --- two videos kept together ------------------------------------------------------------

/// Two videos kept together by waiting only (T-1279's prototype; one video
/// alone runs through it too).
///
/// The rule: while playing, nothing is ever sought. The side that is ahead
/// pauses until the other has caught up. A pause keeps the player's buffer, a
/// seek throws it away, and a seek that rebuffers is what made the old page
/// chase itself. Only the side that is ahead is ever held, so the two can
/// never both be waiting for each other.
class PairSync {
  static HOLD = 0.06;   // hold the side ahead by more than this (s at 1x)
  static LOOSE = 0.2;   // holds in quick succession loosen that up to this: a small offset beats a stutter
  static JUMP = 1.5;    // a video that moves this much by itself was moved in its own controls

  constructor() { this.mode = "paused"; this.P = []; this.rate = 1; this.onStop = null; }

  /// Players in time order [{ player, ref, to }]: ref = the video times that
  /// line up, to = where to put it first, null = it is there already.
  start(list, now) {
    this.P = list.map(x => x.player);
    this.refs = list.map(x => x.ref);
    this.sides = this.P.map(() => ({ want: "pause", askedAt: now, ran: false, settled: 0, held: false, lead: 0.12, resumeAt: 0, readySince: 0, last: null }));
    this.since = now; this.lastTick = now; this.slack = PairSync.HOLD; this.heldAt = -1e9;
    const moved = list.filter(x => x.to !== null);
    if (!moved.length) return this.go(now);
    this.P.forEach((p, i) => { if (list[i].to !== null) p.place(list[i].to); else p.pause(); });
    this.mode = "lining";
  }
  pause() { this.mode = "paused"; for (const p of this.P) p.pause(); }
  /// Stopped by player p: it broke, ended, or was paused or moved in its own controls.
  stop(p, jumped) { this.pause(); if (this.onStop) this.onStop(p, !!jumped); }

  go(now) {
    this.mode = "playing";
    this.P.forEach((p, i) => { p.setRate(this.rate); this.ask(i, "play", now); });
  }
  ask(i, want, now) {
    const s = this.sides[i];
    s.want = want; s.askedAt = now; s.ran = false; s.settled = 0;
    if (want === "play") this.P[i].play(); else this.P[i].pause();
  }
  run(i) { return this.P[i].now() - this.refs[i]; }

  /// Every 50 ms (a timer, not the frame loop: a hidden tab stops frames).
  tick(now) {
    if (this.mode === "paused") return;
    const P = this.P, dt = (now - this.lastTick) / 1000;
    this.lastTick = now;
    const over = P.find((p, i) => !p.ready || (p.state === 0 && this.sides[i].ran));   // one broke, or ended since it was started
    if (over) return this.stop(over);

    if (this.mode === "lining") {
      // All have settled after the seek (not buffering for 0.3 s): go together.
      let all = true;
      P.forEach((p, i) => {
        const s = this.sides[i];
        if (p.state === 3 || now - s.askedAt < 300) { s.readySince = 0; all = false; return; }
        if (!s.readySince) s.readySince = now;
        if (now - s.readySince < 300) all = false;
      });
      // A player that only buffers once it plays is caught by the hold rule.
      if (all || now - this.since > 8000) this.go(now);
      return;
    }

    // Moved in its own controls: both stop there. Lining them up again is the viewer's PLAY.
    for (let i = 0; i < P.length; i++) {
      const s = this.sides[i], at = this.run(i), by = s.last === null ? 0 : at - s.last;
      s.last = at;
      if (by < -PairSync.JUMP || by > dt * this.rate + PairSync.JUMP) return this.stop(P[i], true);
    }

    for (let i = 0; i < P.length; i++) {
      const p = P[i], s = this.sides[i], other = P[1 - i], o = this.sides[1 - i];
      const ahead = other ? this.run(i) - this.run(1 - i) : 0;
      if (s.want === "play") {
        if (p.state === 1) {
          if (!s.ran) {
            s.ran = true;
            // How long this player takes from being asked to play: held sides are let go that much early.
            if (s.resumeAt) { s.lead = s.lead * 0.6 + Math.min(1, (now - s.resumeAt) / 1000) * 0.4; s.resumeAt = 0; }
          }
          s.settled = s.settled || now;
          if (other && ahead > this.slack * Math.max(1, this.rate) && now - s.settled > 300 && o.want === "play") {
            if (now - this.heldAt < 3000) this.slack = Math.min(PairSync.LOOSE, this.slack * 1.5);
            this.heldAt = now;
            this.ask(i, "pause", now); s.held = true;
          }
        } else {
          s.settled = 0;
          // Paused by the viewer in the video itself: it had been playing since we asked.
          if (p.state === 2 && s.ran && now - s.askedAt > 1000) return this.stop(p);
          // The command got lost (or autoplay was refused once): ask again.
          if (p.state !== 3 && !s.ran && now - s.askedAt > 2000) { s.resumeAt = 0; this.ask(i, "play", now); }
        }
      } else if (s.held) {
        // Held: go once the other is nearly here, and only while it moves. Never so
        // early that a quick start would have it held again.
        if (p.state === 2 && other.state === 1 && ahead <= Math.min(s.lead, this.slack) * this.rate) { s.held = false; this.ask(i, "play", now); s.resumeAt = now; }
        else if (p.state === 1 && now - s.askedAt > 1000) this.ask(i, "pause", now);   // the pause got lost
      }
    }
  }
}

// --- the address: the whole comparison -------------------------------------------------

/// "?a=<id>~<fps>~<start ms>~<end ms>~<split ms>...&b=...&n=<name>|<name>&an=<label>&bn=<label>"
function cmpRead(params) {
  const ms = s => { const v = /^\d{1,8}$/.test(s || "") ? +s : NaN; return isFinite(v) ? v / 1000 : null; };
  const sides = ["a", "b"].map(k => {
    const s = { id: null, fps: 60, start: null, end: null, marks: [], label: (params.get(k + "n") || "").slice(0, 40) };
    const p = (params.get(k) || "").split("~");
    if (!YT_ID.test(p[0])) return s;
    s.id = p[0];
    const fps = parseFloat(p[1]);
    if (fps >= 1 && fps <= 240) s.fps = fps;
    s.start = ms(p[2]); s.end = ms(p[3]);
    s.marks = p.slice(4, 4 + CMP_MAX_SPLITS).map(ms);
    return s;
  });
  const n = params.get("n");
  const names = n ? n.split("|").slice(0, CMP_MAX_SPLITS).map(x => x.slice(0, 40)) : [];
  const rows = Math.min(CMP_MAX_SPLITS, Math.max(names.length, sides[0].marks.length, sides[1].marks.length));
  while (names.length < rows) names.push("Split " + (names.length + 1));
  for (const s of sides) { while (s.marks.length < rows) s.marks.push(null); s.marks.length = rows; }
  return { sides, names };
}
function cmpWrite(c) {
  const q = new URLSearchParams();
  c.sides.forEach((s, i) => {
    const k = "ab"[i];
    const ms = t => t === null ? "" : String(Math.round(cmpTime(s, t) * 1000));
    if (s.id) {
      const parts = [s.id, String(+s.fps.toFixed(3)), ms(s.start), ms(s.end), ...s.marks.map(ms)];
      while (parts.length > 4 && parts[parts.length - 1] === "") parts.pop();
      q.set(k, parts.join("~"));
    }
    if (s.label) q.set(k + "n", s.label);
  });
  if (c.names.length) q.set("n", c.names.map(x => x.replace(/\|/g, "/")).join("|"));
  // encodeURIComponent keeps ~ readable (URLSearchParams writes %7E).
  const text = [...q].map(([k, v]) => k + "=" + encodeURIComponent(v)).join("&");
  return "/compare" + (text ? "?" + text : "");
}

/// Frame-exact, like the retiming tools: the frame shown at t is floor(t x fps).
/// The 0.6 ms: an address holds a frame's start rounded to the millisecond.
function cmpFrame(s, t) { return Math.floor((t + 0.0006) * s.fps); }
/// A point as it counts: the start of its frame. The points themselves keep
/// the time they were set at, so changing the frame rate and back loses nothing.
function cmpTime(s, t) { return t === null ? null : cmpFrame(s, t) / s.fps; }

// --- the page ----------------------------------------------------------------------------

let cmpLast = "";   // the last comparison of this visit: the COMPARE tab returns to it

function comparePage() {
  if (!location.search && cmpLast) history.replaceState(history.state, "", cmpLast);
  pageTitle("Compare");
  const c = cmpRead(new URLSearchParams(location.search));
  const S = c.sides, sync = new PairSync();
  c.from = -1;     // lined up at: -1 the starts, else a split's index
  c.last = 0;      // the side moved last: the bar's time is read from it
  c.kept = null;     // refs() of two videos not lined up yet, as last moved together
  c.places = null;   // where that left each video: one moved in its own controls since is read again
  c.speed = 1;
  let urlTimer = 0;
  let settling = 0;   // until then the videos are coming to rest after playing together

  const nameOf = i => S[i].label || "Run " + "AB"[i];
  const at = (s, k) => k < 0 ? s.end : s.marks[k];           // a table row's point; -1 = End
  const base = s => s.start === null ? 0 : cmpTime(s, s.start);   // no start yet: the video's own time
  const signed = t => (t < 0 ? "-" : "") + runTime(Math.abs(t));

  const clear = el("button", { class: "act lite", type: "button", onclick: () => {
    history.replaceState(history.state, "", cmpWrite(c)); history.pushState(null, "", "/compare");   // Back brings the comparison back
    cmpLast = null; route();
  } }, "Clear");
  function keep() {
    clear.hidden = cmpWrite(c) === "/compare";
    clearTimeout(urlTimer);
    urlTimer = setTimeout(() => history.replaceState(history.state, "", cmpWrite(c)), 300);
  }
  function changed() {
    keep(); drawFacts(); drawTable(); drawMarks();
  }

  // --- the points. Setting a frame rate, a start, an end or a split goes through
  // these two and nothing else, whoever found the frame: the viewer now, a reader
  // of the video's picture later (T-1279).

  function setRate(i, fps) { S[i].fps = fps; changed(); }
  /// key: "start", "end" or a split's index; t: the video's time in seconds.
  function setPoint(i, key, t) {
    if (key === "start") c.kept = null;   // run time counts from the new start
    if (key === "start" || key === "end") S[i][key] = t; else S[i].marks[key] = t;
    changed();
  }

  // --- one side --------------------------------------------------------------------

  /// The side's player when it can be used; else says what is missing.
  function player(i) {
    const { s, link } = panes[i];
    if (!s.id) { link.focus(); return null; }
    if (s.player.ready) return s.player;
    if (!s.player.error && !s.player.silent) say(i, "Still loading", "quiet");
    return null;
  }
  function say(i, text, cls = "quiet error") { const m = panes[i].msg; m.textContent = text; m.hidden = !text; m.className = cls; }
  /// Moves one video alone; the other stays. t in seconds, shown at the middle of its frame.
  function move(i, t) {
    const p = player(i);
    if (!p) return;
    say(i, "");
    pauseAll(i);
    c.last = i; c.kept = null;
    p.place(middle(S[i], t));
  }
  const middle = (s, t) => (Math.max(0, cmpFrame(s, t)) + 0.5) / s.fps;
  function step(i, n) { const p = player(i); if (p) move(i, (Math.max(0, cmpFrame(S[i], p.now()) + n)) / S[i].fps); }
  /// Sets a point to the frame on screen.
  function setHere(i, key) {
    const p = player(i);
    if (!p) return;
    say(i, "");
    setPoint(i, key, p.now());
  }
  function splitHere(i) {
    if (!player(i)) return;
    let k = S[i].marks.indexOf(null);
    if (k < 0) k = addSplit();
    if (k < 0) { say(i, CMP_MAX_SPLITS + " splits at most"); return; }
    setHere(i, k);
    panes[i].split.textContent = splitName(k);   // said beside the button until the next change: the table can be out of view
  }
  function addSplit() {
    if (c.names.length >= CMP_MAX_SPLITS) return -1;
    c.names.push("Split " + (c.names.length + 1));
    for (const s of S) s.marks.push(null);
    return c.names.length - 1;
  }
  function removeSplit(k) {
    c.names.splice(k, 1);
    for (const s of S) s.marks.splice(k, 1);
    if (c.from === k) c.from = -1; else if (c.from > k) c.from--;
    changed();
  }

  function readLink(i, sure) {
    const { s, link, vid } = panes[i], text = link.value.trim(), v = youtubeId(text);
    if (text && !v) { if (sure) say(i, "Not a YouTube link"); return; }
    if (v && v.id === s.id && !s.player.error && !s.player.silent) { say(i, ""); return; }
    // An emptied field takes the video away once it is left; the points stay until another video comes.
    if (!v && (!s.id || !sure)) { say(i, ""); return; }
    pauseAll();
    const other = v && v.id !== s.of, had = other && (s.start !== null || s.end !== null || s.marks.some(m => m !== null));
    if (other) { s.start = s.end = null; s.marks = s.marks.map(() => null); c.from = -1; }
    s.id = v ? v.id : null;
    if (v) s.of = v.id;
    c.kept = null;
    if (v) s.player.load(v.id, v.t || (s.start === null ? 0 : middle(s, s.start)));
    else { s.player.dispose(); vid.replaceChildren(el("span", null, "Paste a YouTube link")); }
    say(i, had ? "Another video: start, end and splits cleared" : "", "quiet");
    changed();
  }

  const act = (cls, text, onclick, more) => el("button", { class: cls, type: "button", onclick, ...more }, text);
  /// A chevron opener and the list it opens in place; items(): [text, pick] each time it opens.
  function opener(id, items) {
    const text = el("span", { class: "vt" });
    const list = el("div", { class: "inl", id, hidden: "" });
    const b = act("act lite", [text, el("i", { class: "cv" })], () => toggle(list.hidden), { "aria-expanded": "false", "aria-controls": id });
    function toggle(open) {
      if (open) list.replaceChildren(...items().map(([t, pick]) => act("", t, () => { toggle(false); b.focus(); pick(); })));
      list.hidden = !open;
      b.classList.toggle("on", open); b.setAttribute("aria-expanded", String(open));
    }
    for (const x of [b, list]) x.addEventListener("keydown", e => { if (e.key === "Escape" && !list.hidden) { toggle(false); b.focus(); } });
    return { b, list, text };
  }

  const panes = S.map((s, i) => {
    const run = "Run " + "AB"[i];
    const vid = el("div", { class: "vid" }, el("span", null, "Paste a YouTube link"));
    s.player = new YtPlayer(vid);
    s.of = s.id;   // the video the points were set in
    const label = el("input", { type: "text", maxlength: "40", placeholder: "Runner", "aria-label": run + ": runner", value: s.label,
      oninput: () => { s.label = label.value.trim(); changed(); } });
    const link = el("input", { type: "url", spellcheck: "false", autocomplete: "off", placeholder: "YouTube link", "aria-label": run + ": YouTube link",
      value: s.id ? "youtu.be/" + s.id : "", oninput: () => readLink(i, false), onchange: () => readLink(i, true),
      onkeydown: e => { if (e.key !== "Enter") return; readLink(i, true); if (s.id) link.blur(); } });
    const msg = el("p", { class: "quiet error", role: "status", hidden: "" });
    const top = el("section", { class: "cside", "aria-label": run }, el("div", { class: "bhead cb" }, el("span", null, run.toUpperCase())),
      el("div", { class: "cin" }, el("label", { class: "find" }, label), el("label", { class: "find" }, link)), msg, vid);

    const frame = document.createTextNode(""), clock = el("em"), start = el("b"), end = el("b"), split = el("b"), total = el("b");
    const go = key => act("act lite", "Go", () => { if (s[key] !== null) move(i, cmpTime(s, s[key])); else player(i); }, { "aria-label": "Go to the " + key });
    const goStart = go("start"), goEnd = go("end");
    const points = (key, b) => el("span", { class: "cacts" }, act("act", "Set", () => setHere(i, key), { "aria-label": "Set the " + key + " to this frame" }), b);
    const rate = opener("fps" + "AB"[i], () => CMP_RATES.filter(r => r !== s.fps).map(r => [r + " FPS", () => setRate(i, r)]));
    const row = (name, b, acts) => [el("dt", null, name), el("dd", null, b, acts)];
    const facts = el("section", { class: "cside", "aria-label": run + ": frames" },
      el("dl", { class: "cfacts" },
        row("Frame", el("b", null, frame, clock), el("span", { class: "words steps" }, [-10, -1, 1, 10].map(n =>
          act("", (n > 0 ? "+" : "−") + Math.abs(n), () => step(i, n), { "aria-label": (n > 0 ? "Forward " : "Back ") + Math.abs(n) + (Math.abs(n) === 1 ? " frame" : " frames") })))),
        row("Start", start, points("start", goStart)), row("End", end, points("end", goEnd)),
        row("Split", split, el("span", { class: "cacts" }, act("act", "Split here", () => splitHere(i)))),
        row("Time", total, el("span", { class: "cacts" }, rate.b))),
      rate.list);
    return { s, top, facts, vid, link, msg, frame, clock, start, end, split, total, goStart, goEnd, rate, shown: { silent: false } };
  });
  const broken = s => !!s.id && !!s.player.error;   // refused: nothing to step or set
  const grouped = n => String(n).replace(/\B(?=(\d{3})+$)/g, " ");
  function drawFacts() {
    for (const p of panes) {
      const s = p.s;
      p.start.textContent = s.start === null ? "" : grouped(cmpFrame(s, s.start));
      p.end.textContent = s.end === null ? "" : grouped(cmpFrame(s, s.end));
      const T = s.start === null || s.end === null ? null : cmpTime(s, s.end) - cmpTime(s, s.start);
      p.total.textContent = T === null ? "" : signed(T);
      p.total.className = T < 0 ? "r" : "w";
      p.split.textContent = "";
      p.facts.querySelectorAll(".steps button, .cacts button:not([aria-controls])").forEach(b => { b.disabled = broken(s); });
      if (s.id) { p.goStart.disabled ||= s.start === null; p.goEnd.disabled ||= s.end === null; }
      p.rate.text.textContent = +s.fps.toFixed(3) + " fps";
    }
  }

  // --- both: run time ---------------------------------------------------------------
  // The bar's clock is RUN TIME, counted from the start of the first video there
  // is (A's, or B's alone). refs(): each video's time at run time 0. Lined up
  // at the starts or at a split when every video has that point; until then the
  // two keep whatever offset the viewer gave them.

  const here = i => cmpTime(S[i], S[i].player.now());   // the start of the frame on screen
  const live = () => [0, 1].filter(i => S[i].id && S[i].player.ready);
  function lined(k) {
    const on = live();
    const points = on.map(i => k < 0 ? S[i].start : S[i].marks[k]);
    if (!on.length || points.includes(null)) return null;
    const T = k < 0 ? 0 : cmpTime(S[on[0]], points[0]) - base(S[on[0]]);
    const refs = [null, null];
    on.forEach((i, n) => { refs[i] = cmpTime(S[i], points[n]) - T; });
    return refs;
  }
  /// The side the bar's time is read from.
  const lead = () => { const on = live(); return on.includes(c.last) ? c.last : on.length ? on[0] : -1; };
  function refs() {
    const r = lined(c.from) || (c.from >= 0 && lined(-1));
    if (r) return r;
    // Read once and kept while the two stay where that left them: read again at
    // every step, two frame rates' rounding would eat the offset.
    const on = live(), k = c.kept;
    const stays = i => k[i] !== null && (sync.mode !== "paused" || Math.abs(S[i].player.now() - c.places[i]) < 0.4 / S[i].fps);
    if (k && on.every(stays)) return k;
    const m = lead(), R = m < 0 ? 0 : here(m) - base(S[m]);
    return S.map((s, i) => on.includes(i) ? here(i) - R : null);
  }
  function runNow() { const m = lead(); return m < 0 ? 0 : here(m) - refs()[m]; }
  /// The bar's length: to the later End once every video has one, else as far as the videos go.
  function runLength() {
    const on = live(), r = refs();
    const far = Math.min(...on.map(i => S[i].player.duration > 0 ? S[i].player.duration - r[i] : Infinity));
    const ends = on.length && on.every(i => S[i].end !== null) ? Math.max(...on.map(i => cmpTime(S[i], S[i].end) - r[i])) : Infinity;
    const L = Math.min(far, ends);
    return { L: isFinite(L) && L > 0 ? L : 0, ends: ends <= far };
  }
  const playing = () => sync.mode !== "paused" || S.some(s => s.player.playing);
  /// Pauses what plays, and puts each on the frame its number says: a browser can leave an
  /// older picture up (a hidden page's is drawn a few times a second). but: the side that is
  /// moved next anyway.
  function pauseAll(but = -1) {
    const both = sync.mode !== "paused";
    const on = live().filter(i => i !== but && (S[i].player.playing || (both && sync.P.includes(S[i].player))));
    sync.pause();
    on.forEach(rest);
    if (both) { settling = 0; c.places = S.map(s => s.player.now()); }
  }
  /// Paused on the frame it is at. Not one that has ended: a seek would start it again.
  function rest(i) { const p = S[i].player; if (p.state === 0) p.pause(); else p.place(middle(S[i], p.now())); }
  /// A page shown again: a video paused while it was hidden can keep an older picture, 7 to 25 frames
  /// off its number, and a seek within the frame it is on draws none (T-1353). A step does: so each
  /// paused one goes a frame off and back to the same time, its number never moving. One ended is left.
  const REDRAW_MS = 120;
  function redraw(i) {
    const s = S[i], p = s.player, t = p.now();
    if (p.state === 2 && !p.playing) p.redraw(t >= 1 / s.fps ? t - 1 / s.fps : t + 1 / s.fps, REDRAW_MS);
  }
  let shownTimer = 0;
  function onShown() {
    if (document.hidden || sync.mode !== "paused") return;
    clearTimeout(shownTimer);
    shownTimer = setTimeout(() => { if (!document.hidden && sync.mode === "paused") live().forEach(redraw); }, REDRAW_MS);
  }
  document.addEventListener("visibilitychange", onShown);

  /// Every video to run time R of these refs, then on playing when `play`.
  function put(R, r, play) {
    const on = live();
    if (!on.length) return;
    c.kept = r;
    // No video before its first frame or past its end: the two stay lined up.
    R = Math.max(R, ...on.map(i => -r[i]));
    R = Math.min(R, ...on.map(i => S[i].player.duration > 0 ? S[i].player.duration - r[i] : Infinity));
    const list = on.map(i => {
      const to = middle(S[i], r[i] + R), p = S[i].player;
      const there = play && p.state === 2 && Math.abs(p.now() - to) < PairSync.HOLD;
      return { player: p, ref: r[i], to: there ? null : to };
    });
    if (play) { sync.rate = c.speed; sync.start(list, performance.now()); return; }
    sync.pause();
    for (const x of list) x.player.place(x.to);
    settling = 0;
    c.places = S.map(s => s.player.now());
  }
  function skip(seconds) { if (ready()) put(runNow() + seconds, refs(), sync.mode !== "paused"); }
  function stepBoth(n) { if (ready()) put(runNow() + n / S[lead()].fps, refs(), false); }
  /// Something to play; else the cursor goes where the first link belongs, or the side still loading says so.
  function ready() {
    const waits = [0, 1].filter(i => S[i].id && !S[i].player.ready && !S[i].player.error && !S[i].player.silent);
    if (waits.length) { waits.forEach(player); return false; }
    if (live().length) { live().forEach(i => { if (panes[i].msg.textContent === "Still loading") say(i, ""); }); return true; }
    if (!S[0].id || !S[1].id) panes[S[0].id ? 1 : 0].link.focus();
    return false;
  }
  function toggle() {
    if (playing()) { pauseAll(); return; }
    if (!ready()) return;
    const { L } = runLength(), R = runNow();
    if (L && R >= L - 0.05) lineUp(c.from, true); else put(R, refs(), true);
  }
  /// To the start or a split of every video, and lined up there from now on.
  function lineUp(k, play) {
    if (!ready()) return;
    c.from = k;
    drawMarks();
    const r = lined(k) || S.map((s, i) => live().includes(i) ? base(s) : null), first = live()[0];
    put(k < 0 ? 0 : cmpTime(S[first], S[first].marks[k]) - r[first], r, play);
  }

  // --- the bar (the look of replay.js's, whose one clock two videos have not) ---------

  const done = el("b"), now = el("s"), clock = el("span"), length = el("i"), wait = el("i", { role: "status" });
  const line = el("div", { class: "tl", role: "slider", tabindex: "0", "aria-label": "Run time of both", "aria-valuemin": "0" }, done, now);
  const play = el("button", { type: "button", class: "play", onclick: toggle });
  const pace = el("span", { class: "spv" }, "1×");
  const speed = el("button", { type: "button", class: "spd", title: "Playback speed", onclick: () => {
    c.speed = CMP_SPEEDS[(CMP_SPEEDS.indexOf(c.speed) + 1) % CMP_SPEEDS.length];
    pace.textContent = c.speed + "×";
    sync.rate = c.speed;
    for (const i of live()) S[i].player.setRate(c.speed);
  } }, el("i", null, "SPEED"), " ", pace);
  const splitName = k => c.names[k].trim() || "Split " + (k + 1);
  // The one it is on is listed too: picking it goes back there.
  const from = opener("from", () => [-1, ...c.names.keys()].filter(k => k < 0 || lined(k)).map(k =>
    ["FROM " + (k < 0 ? "START" : splitName(k).toUpperCase()), () => lineUp(k, sync.mode !== "paused")]));
  const key = (caps, word) => el("span", null, el("kbd", null, caps), word);
  const bar = el("div", { class: "rb cbar" }, line,
    el("div", { class: "rw" }, el("span", { class: "lf" }, play, clock, length, wait), speed, el("span", { class: "vw" }, from.b)),
    from.list,
    el("div", { class: "words steps both" }, act("", "−1 S", () => skip(-1)), act("", "−1 F", () => stepBoth(-1)), act("", "+1 F", () => stepBoth(1)), act("", "+1 S", () => skip(1))),
    el("div", { class: "keys" }, key("SPACE", "PLAY BOTH"), key("← →", "1 S"), key("SHIFT + ← →", "10 S"), key(", .", "FRAME"), key("SHIFT + , .", "10 FRAMES")));

  // Dragging shows the time; the videos go there on letting go (a seek each).
  let held = null;
  const seconds = e => { const r = line.getBoundingClientRect(); return Math.max(0, Math.min(1, (e.clientX - r.left) / r.width)) * runLength().L; };
  line.addEventListener("pointerdown", e => { if (e.button === 0 && runLength().L) { line.setPointerCapture(e.pointerId); held = seconds(e); } });
  line.addEventListener("pointermove", e => { if (held !== null) held = seconds(e); });
  line.addEventListener("pointerup", () => { if (held !== null) { const t = held; held = null; if (ready()) put(t, refs(), sync.mode !== "paused"); } });
  line.addEventListener("pointercancel", () => { held = null; });
  line.addEventListener("keydown", e => {
    if ((e.key !== "Home" && e.key !== "End") || !ready()) return;
    e.preventDefault();
    put(e.key === "Home" ? 0 : runLength().L, refs(), sync.mode !== "paused");
  });

  let marks = [], marksFor = "";
  function drawMarks() { marksFor = ""; from.text.textContent = "From " + (c.from < 0 ? "start" : splitName(c.from)); }
  /// The splits' marks: the first video's, as the clock is.
  function placeMarks(L) {
    const first = live()[0], want = L.toFixed(2) + "/" + first;
    if (want === marksFor) return;
    marksFor = want;
    marks.forEach(m => m.remove());
    marks = first === undefined || !L ? [] : S[first].marks.filter(t => t !== null).map(t => cmpTime(S[first], t) - base(S[first]))
      .filter(t => t > 0 && t < L).map(t => el("u", { style: "left:" + t / L * 100 + "%" }));
    done.after(...marks);
  }

  // --- the splits -------------------------------------------------------------------

  const table = el("div", { class: "board csplits" });
  const add = act("act", "Add split", () => { if (addSplit() >= 0) changed(); });
  function drawTable() {
    const rows = [...c.names.keys(), -1], cell = (cls, ...kids) => el("span", { class: cls }, ...kids);
    // Per side and row: the time since the start and since the row above that has one.
    const times = S.map(s => {
      let prev = 0;
      return rows.map(k => {
        if (at(s, k) === null) return null;
        const cum = cmpTime(s, at(s, k)) - base(s), seg = cum - prev;
        prev = cum;
        return { cum, seg };
      });
    });
    // A segment is compared only when both sides' one covers the same splits.
    const above = (i, j) => { while (--j >= 0) if (times[i][j]) return j; return -1; };
    const colour = d => Math.abs(d) < 0.0005 ? "" : d > 0 ? "r" : "g";
    const started = S.every(s => s.start !== null);
    const time = (i, j, k) => {
      const x = times[i][j];
      if (!x) return act("act lite sm2", "Set", () => setHere(i, k < 0 ? "end" : k), { "aria-label": nameOf(i) + ": set " + (k < 0 ? "the end" : splitName(k)) + " to this frame", disabled: broken(S[i]) });
      const early = x.seg < 0;   // set out of order
      const loose = S[i].start === null;   // no run time yet: greyed
      return [act("seek" + (early ? " r" : loose ? " norun" : ""), signed(x.cum), () => move(i, cmpTime(S[i], at(S[i], k))),
        { title: early ? "Earlier than the split above" : loose ? "The video's own time: no start set" : "Go to this moment" }),
        el("small", { class: early ? "r" : null }, signed(x.seg))];
    };
    const diff = j => {
      const a = times[0][j], b = times[1][j];
      if (!a || !b || !started) return null;
      const d = b.cum - a.cum, sd = b.seg - a.seg;
      return [el("b", { class: colour(d) }, delta(d)), above(0, j) === above(1, j) ? el("small", { class: colour(sd) }, delta(sd)) : null];
    };
    // The keyboard stays where it was: the same cell of the new table.
    const cellOf = document.activeElement.closest(".csplits .brow > span"), row = cellOf && cellOf.parentNode;
    const focus = row && [[...table.children].indexOf(row), [...row.children].indexOf(cellOf)];
    table.replaceChildren(
      el("div", { class: "bhead" }, cell("", "SPLIT"), cell("tm", nameOf(0).toUpperCase()), cell("tm", nameOf(1).toUpperCase()),
        el("span", { class: "dl", title: nameOf(1) + " minus " + nameOf(0) }, S[0].label || S[1].label ? "DELTA" : "B − A"), cell("")),
      ...rows.map((k, j) => el("div", { class: "brow" },
        cell("nm", k < 0 ? "End" : el("input", { class: "sname", type: "text", maxlength: "40", value: c.names[k], "aria-label": "Split name",
          oninput: e => { c.names[k] = e.target.value; keep(); drawMarks(); } })),
        cell("tm", time(0, j, k)), cell("tm", time(1, j, k)), cell("dl", diff(j)),
        cell("rm", k < 0 ? null : remover(k)))));
    if (focus) {
      const now = table.children[Math.min(focus[0], rows.length)], to = now.children[focus[1]].querySelector("button, input") || now.querySelector("button, input");
      if (to) to.focus();
    }
    add.disabled = c.names.length >= CMP_MAX_SPLITS;
  }

  /// A split with times asks once more: there is no way back.
  function remover(k) {
    let sure = S.every(s => s.marks[k] === null);
    const b = act("act lite sm2", "Remove", () => {
      if (sure) { removeSplit(k); return; }
      sure = true;
      b.style.minWidth = b.offsetWidth + "px";   // the columns stay where they are
      b.textContent = "Sure?";
      setTimeout(() => { sure = false; b.textContent = "Remove"; }, 4000);
    }, { "aria-label": "Remove " + splitName(k) });
    return b;
  }

  const copy = act("act", "Copy link", async () => {
    history.replaceState(history.state, "", cmpWrite(c));
    let said = "Copied";
    try { await navigator.clipboard.writeText(location.href); } catch (e) { said = "Copy the address bar"; }
    copy.textContent = said; copy.classList.add("on");
    setTimeout(() => { copy.textContent = "Copy link"; copy.classList.remove("on"); }, 1400);
  });

  clear.hidden = cmpWrite(c) === "/compare";
  show(el("div", { class: "headrow" }, el("h1", null, "Compare"), el("div", { class: "acts" }, clear, copy)),
    el("div", { class: "cgrid" }, panes.map(p => p.top)), bar,
    el("div", { class: "cgrid f" }, panes.map(p => p.facts)), table,
    el("div", { class: "under-acts" }, add));
  drawFacts(); drawTable(); drawMarks();
  S.forEach(s => { if (s.id) s.player.load(s.id, s.start === null ? 0 : middle(s, s.start)); });

  // --- every frame: the clocks ---------------------------------------------------------

  let raf = 0;
  const shown = {};
  /// Runs f when the value is not the one drawn last.
  const once = (seen, name, value, f) => { if (seen[name] !== value) { seen[name] = value; f(value); } };
  function draw() {
    raf = requestAnimationFrame(draw);
    for (const [i, p] of panes.entries()) {
      const s = p.s, pl = s.player, on = s.id && pl.ready;
      once(p.shown, "frame", on ? grouped(cmpFrame(s, pl.now())) : "", v => { p.frame.data = v; });
      once(p.shown, "clock", on ? signed(cmpTime(s, pl.now()) - base(s)) : "", v => { p.clock.textContent = v; });
      once(p.shown, "error", s.id ? pl.error : null, v => {
        if (v) p.vid.replaceChildren(el("span", null, v, el("a", { class: "lnk", href: "https://youtu.be/" + s.id, target: "_blank", rel: "noopener" }, "Open on YouTube ↗")));
        drawFacts(); drawTable();
      });
      once(p.shown, "silent", pl.silent, v => say(i, v ? "The player does not answer: an extension may be blocking it" : ""));
    }
    const { L } = runLength(), R = held !== null ? held : runNow(), text = signed(R), full = L ? "/ " + runTime(L) : "";
    once(shown, "at", (L ? Math.max(0, Math.min(1, R / L)) * 100 : 0).toFixed(3) + "%", v => { done.style.width = v; now.style.left = v; });
    once(shown, "text", text, v => { clock.textContent = v; line.setAttribute("aria-valuetext", v); line.setAttribute("aria-valuenow", Math.max(0, R).toFixed(3)); });
    once(shown, "full", full, v => { length.textContent = v; line.setAttribute("aria-valuemax", L.toFixed(3)); });
    once(shown, "playing", playing(), v => { play.classList.toggle("on", v); play.setAttribute("aria-label", v ? "Pause both" : "Play both"); });
    placeMarks(L);
  }
  raf = requestAnimationFrame(draw);

  // One stopped the two: it stays where the viewer or its end left it, the other rests on its frame.
  sync.onStop = (p, jumped) => {
    const i = S.findIndex(s => s.player === p);
    if (jumped) c.last = i;
    live().filter(j => j !== i && sync.P.includes(S[j].player)).forEach(rest);   // one still loading is not of the two
  };
  // Keeping the two together runs on its own timer: a hidden tab stops frames, not timers.
  let before = 0, apart = 0;
  const syncTimer = setInterval(() => {
    const t = performance.now();
    sync.tick(t);
    if (sync.mode !== "paused") settling = t + 700;
    if (t < settling) c.places = S.map(s => s.player.now());
    // The end of the later run: the videos go no further by themselves.
    const { L, ends } = runLength(), R = runNow();
    if (sync.mode === "playing" && ends && L && before < L && R >= L) pauseAll();
    before = R;
    // A wait the viewer notices says so; the short ones that keep the two together do not.
    const waits = sync.mode !== "paused" && sync.P.some(p => p.state !== 1);
    apart = waits ? apart || t : 0;
    once(shown, "wait", apart && t - apart > 1000 ? "SYNCING" : "", v => { wait.textContent = v; });
  }, 50);

  function onMessage(e) {
    if (e.origin !== YT_ORIGIN) return;
    for (const s of S) if (s.player.frame && e.source === s.player.frame.contentWindow) s.player.receive(e.data);
  }
  function onKey(e) {
    if (e.defaultPrevented || e.ctrlKey || e.metaKey || e.altKey) return;
    const on = e.target instanceof Element ? e.target : document.body;
    if (on.closest("input, select, textarea")) return;
    if (e.key === " " && on.closest("a, button")) return;   // it presses what has the focus
    switch (e.key) {
      case " ": case "k": if (!e.repeat) toggle(); break;
      case "ArrowLeft": skip(e.shiftKey ? -10 : -1); break;
      case "ArrowRight": skip(e.shiftKey ? 10 : 1); break;
      case "j": skip(-10); break;   // YouTube's own keys
      case "l": skip(10); break;
      case ",": case "<": stepBoth(e.shiftKey ? -10 : -1); break;
      case ".": case ">": stepBoth(e.shiftKey ? 10 : 1); break;
      default: return;
    }
    e.preventDefault();
  }
  // A click leaves no focus behind: SPACE stays play / pause after it.
  function onClick(e) { const b = e.detail && document.activeElement; if (b && b.matches("#view button")) b.blur(); }
  window.addEventListener("message", onMessage);
  document.addEventListener("keydown", onKey);
  document.addEventListener("click", onClick);
  cleanup = () => {
    const left = cmpWrite(c);
    cmpLast = cmpLast !== null && left !== "/compare" ? left : "";
    cancelAnimationFrame(raf); clearInterval(syncTimer); clearTimeout(urlTimer);
    window.removeEventListener("message", onMessage);
    document.removeEventListener("keydown", onKey);
    document.removeEventListener("click", onClick);
    document.removeEventListener("visibilitychange", onShown); clearTimeout(shownTimer);
    for (const s of S) s.player.dispose();
  };
}
