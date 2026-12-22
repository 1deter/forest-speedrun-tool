// forest.deter.cloud: a run's page, /attempt/<id> (docs/run-mode.md phase 3; the
// game's Copy link opens it). The replay first, beside it the run's facts, its
// check and its splits; what a moderator reads with the video open sits behind
// MODERATOR DETAILS. Every time on the page is the run's timer, the clock the
// video shows. Public once the run finished: nothing here can be edited.
// Mock: docs/mocks/T-0961-site.html, A RUN. Uses app.js and replaymap.js.
"use strict";

pages.attempt = { tab: "runs", wide: true, open: parts => parts[1] ? runPage(parts[1]) : notFound() };

const RULED = " A moderator still rules on a record, from the video.";
// The check's word and what it means (T-0479: the tool never decides a run).
const CHECKS = {
  green: ["ok", "Checked", "The log matches what the site received, on time, and nothing else ran in the game." + RULED],
  amber: ["warn", "Partly checked", "Nothing contradicts it; the rest needs the video's codes." + RULED],
  disagrees: ["warn", "Needs a look", "The log disagrees with itself." + RULED],   // the site's own checks of the log (T-0476)
  red: ["bad", "Problems found", "Something contradicts the run, or something ran that a run does not allow." + RULED],
  running: ["", "In progress", "The run is still going, or its log has not arrived yet."],
};
/// The server's finding levels as the dot's colour.
const DOTS = { ok: "ok", green: "ok", allowed: "ok", warn: "warn", amber: "warn", pending: "warn", bad: "bad", red: "bad", note: "" };

/// GET for this page, with the admin's token when this browser holds one: an
/// unfinished run is only its runner's and the admins' to see (T-0650).
async function runApi(path) {
  const token = adminToken();
  if (!token) return api(path);
  const asked = visit;
  const r = await fetch("/api" + path, { headers: { "X-Admin-Token": token } });
  if (asked !== visit) return new Promise(() => {});   // the reader left, as api() does
  if (!r.ok) throw await apiError(r);
  return r.json();
}

/// A dot in the check's colour and its words.
function finding(level, text, cls) {
  return el("div", { class: ["ln", DOTS[level] || "", cls || ""].filter(Boolean).join(" ") }, el("i", { "aria-hidden": "true" }), el("span", null, text));
}
/// An action that opens `target` in place; onOpen(open) after each press.
function opener(word, cls, target, id) {
  target.id = id;
  const b = el("button", { type: "button", class: cls, "aria-expanded": "false", "aria-controls": id, onclick: () => set(target.hidden) }, word);
  function set(open) { target.hidden = !open; b.classList.toggle("on", open); b.setAttribute("aria-expanded", String(open)); }
  target.hidden = true;
  b.close = () => set(false);
  return b;
}
const chevron = () => el("i", { class: "cv", "aria-hidden": "true" });
const capital = s => s ? s[0].toUpperCase() + s.slice(1) : "";

async function runPage(id) {
  loading();
  let a;
  try { a = await runApi("/attempts/" + encodeURIComponent(id)); }
  catch (e) { return e.status === 404 ? notFound() : failed(e); }   // a private one answers as a missing one

  const category = a.rules ? a.rules.name : a.categoryName || a.category || "Run", runner = a.runnerName || a.runner;
  pageTitle(category + " · " + runner);
  const finished = a.ended && a.endReason === "finished" && a.finalTimerMs > 0;
  const splits = finished ? runSplits(a) : [];
  const rules = a.rules ? rulesBlock(a) : null;

  const replay = runReplay(a, category, runner, splits);
  cleanup = () => replay.dispose();

  show(
    el("div", { class: "headrow" },
      el("h1", null, a.categoryId ? el("a", { class: "hl", href: boardHref(a.board || { id: a.categoryId }) }, category) : category, " · " + runner),
      rules ? el("div", { class: "acts" }, opener("Rules", "act", rules, "rules")) : null),
    rules,
    el("div", { class: "spotgrid" }, el("section", { class: "mapcol" }, replay.el),
      el("section", { class: "datacol" },
        factsBlock(a, finished),
        checkBlock(a),
        a.ended ? null : el("div", { class: "empty" }, "Splits and the route show when the run ends."),
        finished ? splitsTable(a, splits) : null,
        a.ended ? moderatorBlock(a, id) : null)));
  // Shown first: the map fits the route to its size on the page.
  replay.setRuns(replay.runs, true);
}

function boardHref(board) {
  return "/category/" + encodeURIComponent(board.id) + (board.difficulty ? "?difficulty=" + encodeURIComponent(board.difficulty) : "");
}

// --- the replay --------------------------------------------------------------------------

/// The rows of the splits table: the run's own splits, then its end. t, seg: ms.
function runSplits(a) {
  let before = 0;
  return [...(a.splits || []).map((s, i) => [s.name || "Split " + (i + 1), s.timerMs]), ["End", a.finalTimerMs]].map(([name, t]) => {
    const row = { name, t, seg: t - before };
    before = t;
    return row;
  });
}

/// The route on the run's timer: the log has a position a second.
function runReplay(a, category, runner, splits) {
  const path = (a.path || []).filter(p => p[5] >= 0).map(p => [p[5], p[1], p[2], p[3], p[4]]);
  const last = path.length ? path[path.length - 1][0] : 0;
  const zones = [];
  const mark = (t, role, label) => { const p = RunMap.at(path, t); zones.push({ kind: "zone", role, label, at: [p[1], p[2], p[3]], radius: 3 }); };
  if (path.length > 1) {
    mark(0, "start", "Start");
    splits.forEach((s, i) => mark(s.t / 1000, i === splits.length - 1 ? "end" : "check", s.name));
  }
  const replay = new ReplayMap({ title: category, zones });
  replay.runs = path.length > 1 ? [{ id: a.id, color: "#5fb3ff", path, name: runner, time: a.finalTimerMs > 0 ? a.finalTimerMs / 1000 : last }] : [];
  replay.setFocus(a.id);
  if (path.length > 1) replay.bar.setLength(Math.max(last, a.finalTimerMs / 1000), splits.map(s => s.t / 1000));
  else if (a.ended) replay.setNote("No route in this run's log");
  return replay;
}

// --- the run, its check ------------------------------------------------------------------

function factsBlock(a, finished) {
  const rows = [], add = (k, v, cls) => rows.push(el("dt", null, k), el("dd", { class: cls }, v));
  if (finished) {
    add("Time", runTime(a.finalTimerMs / 1000), "w");
    if (a.loads) add("Load-removed", runTime(a.loads.lrtMs / 1000));
    add("Place", placeOf(a));
  } else if (a.ended) add("Ended", (capital(a.endReason) || "Unknown") + (a.finalTimerMs > 0 ? " at " + runTime(a.finalTimerMs / 1000) : ""));
  add("Date", date(a.issued || a.received) || "Unknown");
  if (a.ended) add("Start", a.start ? ["New game", a.start.difficulty, a.start.spawn + " spawn"].join(", ")
    : a.spot ? el("a", { class: "lnk", href: "/spot/" + encodeURIComponent(a.spot) }, "From a spot") : "By hand");
  return el("div", { class: "rules open runfacts" }, el("div", { class: "bhead" }, "RUN"), el("dl", null, rows));
}

/// Its place on the board now; a run the runner has beaten names the better one.
function placeOf(a) {
  if (a.held) return "Not listed, held back by the runner";
  const b = a.board;
  if (!b || !b.listed) return "Not listed";
  if (b.place) return String(b.place);
  if (!b.best) return "Not listed";
  const t = runTime(b.best.timerMs / 1000);
  return ["Best run ", b.best.id ? el("a", { class: "lnk", href: "/attempt/" + encodeURIComponent(b.best.id) }, t)
    : el("a", { class: "lnk", href: srcHref(b.best.srcUrl), rel: "noopener", target: "_blank" }, t)];
}

function checkBlock(a) {
  const state = !CHECKS[a.verdict] ? "running" : a.verdict === "amber" && a.checks && a.checks.length ? "disagrees" : a.verdict;
  const [dot, word, says] = CHECKS[state];
  return el("div", { class: "rules open chk" }, el("div", { class: "bhead" }, "CHECK"),
    el("div", { class: "verdict" }, finding(dot, word), el("p", null, says), reasonsOf(a).map(([level, text]) => finding(level, text, "why"))));
}

/// Why the check is not green: the lines that made it so.
function reasonsOf(a) {
  const why = [], flagged = t => t.replace(/^Run mode flagged the attempt: /, "");
  const from = (list, levels) => (list || []).filter(f => levels.includes(f.level)).forEach(f => why.push([f.level, f.text]));
  if (a.verdict === "red") {
    if (a.recording && a.recording.verdict === "red") a.recording.why.forEach(t => why.push(["red", flagged(t)]));
    (a.offRule || []).forEach(t => why.push(["red", t]));
    from(a.findings, ["bad"]);
    if (!why.length) why.push(["red", "The category does not accept a run checked by the video's codes only."]);
  } else if (a.verdict === "amber") {
    (a.checks || []).forEach(c => why.push(["warn", c.text]));
    if (a.recording && a.recording.judged && a.recording.verdict === "amber") a.recording.why.forEach(t => why.push(["warn", t]));
    from(a.findings, ["warn", "pending"]);
    if (a.approved) why.push(["ok", "Approved by a moderator"]);
  }
  return why;
}

// --- the splits ----------------------------------------------------------------------------

/// The run's splits against another run's (the record, the reader's own best) or the
/// best segments: the time ahead or behind at each. Gold: the best segment of the board.
function splitsTable(a, rows) {
  const against = a.board ? a.board.compare : [], gold = a.board ? a.board.gold : [];
  const word = c => "VS " + (c.id ? c.name : "best segments").toUpperCase();
  // On the band a long name is cut, and a phone drops SEGMENTS (the spot page's markup).
  const short = c => ["VS ", c.id ? el("span", { class: "who", title: c.name }, c.name.toUpperCase()) : ["BEST", el("span", { class: "seg" }, " SEGMENTS")]].flat();
  const table = el("div", { class: "board splits" });
  let picked = against[0] || null;
  function draw(focus) {
    const list = el("div", { class: "inl" }, against.filter(c => c !== picked).map(c =>
      el("button", { type: "button", onclick: () => { picked = c; draw(true); } }, word(c))));
    const head = !picked ? null : against.length > 1 ? opener([...short(picked), chevron()], "vs", list, "vslist") : el("span", { class: "vs" }, short(picked));
    table.replaceChildren(...[
      el("div", { class: "bhead" }, el("span", null, "SPLIT"), el("span", { class: "dl" }, head), el("span", { class: "sg" }, "SEGMENT"), el("span", { class: "tm" }, "TIME")),
      against.length > 1 ? list : null,
      ...rows.map((r, i) => {
        const c = picked ? picked.timesMs[i] : -1, d = c >= 0 ? r.t - c : null;
        return el("div", { class: "brow" }, el("span", { class: "nm" }, r.name),
          el("span", { class: "dl" + (d === null ? "" : gold[i] ? " gold" : d < 0 ? " g" : d > 0 ? " r" : "") }, d === null ? "" : delta(d / 1000)),
          el("span", { class: "sg" }, runTime(r.seg / 1000)), el("span", { class: "tm" }, runTime(r.t / 1000)));
      })].filter(Boolean));
    if (focus) head.focus({ preventScroll: true });
  }
  draw(false);
  return table;
}

// --- the rules -------------------------------------------------------------------------------

/// The category's rules as they were for this run (its own version of them).
function rulesBlock(a) {
  const c = a.rules, rows = [];
  const add = (k, v) => { if (v && v.length) rows.push(el("dt", null, k), el("dd", null, Array.isArray(v) ? v.map(x => el("div", null, x)) : v)); };
  const features = policy => c.features.filter(f => f.policy === policy).map(f => f.label +
    (f.key === "logs" && policy === "forced" ? ": " + (c.logcap > 0 ? c.logcap : 5)
      : f.key === "itemcaps" && policy === "forced" && c.caps.length ? ": " + c.caps.map(k => k.name + " " + k.cap).join(", ") : ""));
  if (c.start === "newgame") add("Time starts", c.clock === "control" ? "First control after the plane crash" : "First input after the plane crash");
  add("Time ends", a.rulesEnd);
  add("Difficulty", capital(c.difficulty));
  add("Creative", c.creative === "any" ? "" : capital(c.creative));
  add("Multiplayer", c.multiplayer === "any" ? "" : capital(c.multiplayer));
  if (c.requires === "100-percent") add("Needs", "The 100% list");
  add("On for everyone", features("forced"));
  add("Runner's choice", features("allowed"));
  add("Not allowed", c.banned);
  add("Rules", c.rules.map(r => r.replace(/^\s*-\s*/, "")).filter(Boolean));
  return el("div", { class: "rules open" }, el("div", { class: "bhead" }, "RULES WHEN THIS RAN"), el("dl", null, rows));
}

// --- for a moderator with the video open -------------------------------------------------------

function moderatorBlock(a, id) {
  const band = (name, cls, ...kids) => [el("div", { class: "bhead" }, name), el("div", { class: "modb" + (cls ? " " + cls : "") }, kids.flat(Infinity))];
  const rec = a.recording, codes = !a.rules || a.rules.antisplice;
  const saw = rec && !rec.judged && rec.verdict !== "red" ? [finding("note", "Not judged: the category does not use the codes")]
    : rec ? rec.why.map(t => finding(rec.verdict, t)) : [];
  const log = a.checks && a.checks.length ? a.checks.map(c => finding("warn", c.text))
    : [a.splits && a.splits.length ? finding("ok", "Splits in route order") : null, finding("ok", "Final timer fits the log's real time")];
  const ran = [finding("note", "Forest Overlay " + (a.plugin || "(version unknown)")), (a.findings || []).map(f => [finding(f.level, f.text),
    f.details && f.details.length ? el("div", { class: "quiet" }, f.details.map(d => el("div", null, d))) : null])];
  if (a.report) {
    const text = el("pre", { class: "report", tabindex: "0" }, a.report);
    ran.push(opener("The game's report", "act lite sm", text, "report"), text);
  }
  const mod = el("div", { class: "mod" }, [
    codes ? band("CHECK A CODE", "", codeBox(a, id)) : null,
    band("THE SITE SAW", "", saw),
    band("THE LOG", "", log),
    band("RAN IN THE GAME", "", ran),
    a.moves && a.moves.length ? band("MOVES THE GAME SAW", "", a.moves.map(m => finding(m.maybeBanned ? "warn" : "note",
      clockShort(m.timerMs) + " " + m.label + (m.detail ? ": " + m.detail : "") + "." +
        (m.maybeBanned ? " The category may not allow it: " + m.maybeBanned : "")))) : null,
    band("EVENTS", "ev", eventRows(a))].flat());
  return [el("div", { class: "under-acts" }, opener(["Moderator details", chevron()], "act lite", mod, "mod")), mod];
}

/// "6:02.4"; a moment off the timer (before it started) is a dash.
function clockShort(ms) { return ms >= 0 ? (ms < 60000 ? "0:" + time(ms / 1000, 1).padStart(4, "0") : time(ms / 1000, 1)) : "-"; }

/// The run's log in order: what the game saw, its loads, the end. The moves have their own band.
function eventRows(a) {
  const rows = (a.events || []).filter(e => e.group !== "moves").map(e => [e.realMs, e.timerMs, e.label + (e.detail ? ": " + e.detail : "")]);
  for (const l of a.loads ? a.loads.list : []) rows.push([l.realMs, l.timerMs, "Load, " + (l.lengthMs / 1000).toFixed(3) + " s"]);
  rows.sort((x, y) => x[0] - y[0]);
  if (a.finalTimerMs > 0) rows.push([0, a.finalTimerMs, a.endReason === "finished" ? "Run ended" : "Run ended: " + a.endReason]);
  return rows.length ? rows.map(([, t, text]) => el("div", null, el("span", null, t >= 0 ? runTime(t / 1000) : "-"), el("b", null, text)))
    : [el("div", null, "None in this log")];
}

/// Where a code read off the video shows in the log: the moments should be as far
/// apart as in the video; a spliced-in piece shows codes this log does not have.
function codeBox(a, id) {
  const length = a.codeLength || 6;   // four on a run from before T-0479
  const input = el("input", { type: "text", placeholder: "Code from the video", "aria-label": "Code from the video", maxlength: length + 2, autocomplete: "off", spellcheck: "false" });
  const answer = el("div", { "aria-live": "polite" });
  const say = (level, text) => answer.replaceChildren(finding(level, text));
  async function check() {
    const code = input.value.replace(/[\s-]/g, "");
    if (code.length !== length) return say("note", "A code has " + length + " characters");
    let f;
    try { f = await runApi("/attempts/" + encodeURIComponent(id) + "/code/" + encodeURIComponent(code)); }
    catch (e) { return say("bad", "Could not check: " + e.message); }
    if (!f.matches.length) return say("bad", f.code + " is not in this run's log");
    say("ok", f.code + " shows at " + f.matches.map(m => m.timerMs >= 0 ? runTime(m.timerMs / 1000) : "the start, before the timer").join(", "));
  }
  input.addEventListener("keydown", e => { if (e.key === "Enter") check(); });
  return [el("label", { class: "find code" }, input), el("button", { type: "button", class: "act", onclick: check }, "Check"), answer];
}
