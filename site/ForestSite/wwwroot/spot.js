// forest.deter.cloud: /spot/<id>[/<route>], a spot - the map with its runs
// (replaymap.js), the runners and the picked run's splits.
// A runner's dot puts their run on the map, their row picks whose splits show
// and whom FOLLOW follows: the picked run is on the map while any run is. ?run=<id> (the Discord PB posts) picks one.
// Uses el / api / runTime / delta / date / show / loading from app.js.
"use strict";

pages.spot = { tab: "practice", wide: true, deep: Infinity, open: parts => parts[1] ? spotPage(parts[1], parts[2]) : notFound() };

/// A run's line on the map: neither the accent's yellow nor the zones' red and green.
const RUN_COLORS = ["#5fb3ff", "#d58cff", "#46d9d0", "#ff9a5a", "#eaeaea", "#ff8fc4", "#8f9bff", "#b9c97a"];

async function spotPage(id, routeId) {
  loading();
  let spot;
  try { spot = await api("/spots/" + encodeURIComponent(id)); } catch (e) { return e.status === 404 ? notFound() : failed(e, "Spot"); }
  pageTitle(spot.name);
  const route = spot.routes.find(x => x.route === routeId) || spot.routes[0], board = route.board;
  const nameOf = b => b.name || b.runner;

  // --- what is shown ---
  const shown = new Map();   // run id -> its colour: the runs on the map
  board.slice(0, 3).forEach((b, i) => shown.set(b.id, RUN_COLORS[i]));
  let lent = null;           // a run on the map only because its row was picked: it leaves with the next pick
  const kept = new Set();    // runs off the map that full screen still lists
  let picked = board[0] || null;   // whose splits show
  let own = null;                  // the signed-in runner's row
  let versus = null;               // what the reader chose to compare to: "best", a run's id, or null = the usual one
  const linked = Number(new URLSearchParams(location.search).get("run"));
  const toRun = linked && board.find(b => b.id === linked);
  if (toRun) { picked = toRun; if (!shown.has(toRun.id)) shown.set(toRun.id, nextColor()); }
  function nextColor() {
    const used = new Set(shown.values());
    return RUN_COLORS.find(c => !used.has(c)) || RUN_COLORS[shown.size % RUN_COLORS.length];
  }

  // --- the runs' lines, fetched once each ---
  const runs = new Map();   // run id -> its JSON (path, events, buildings, loads)
  const asked = new Map();
  function load(runId) {
    if (!asked.has(runId)) asked.set(runId, api("/runs/" + runId).catch(() => ({ path: [], failed: true })).then(j => { runs.set(runId, j); return j; }));
    return asked.get(runId);
  }

  // --- the map ---
  const zones = [];
  const addZone = (t, role, label) => { if (t && (t.kind === "zone" || t.kind === "box" || t.kind === "poly")) zones.push(Object.assign({ role, label }, t)); };
  addZone(route.start, "start", "Start");
  route.checks.forEach((t, i) => addZone(t, "check", route.splitNames[i] || "Split " + (i + 1)));
  addZone(route.end, "end", route.splitNames[route.splitNames.length - 1] || "End");
  // A place to teleport to has no zones: where it puts the runner.
  if (!zones.length && route.spawn) zones.push({ role: "start", label: "Spawn", kind: "zone", at: route.spawn, radius: 2 });

  const map = new ReplayMap({
    title: spot.name, zones,
    onPick: run => pick(board.find(b => b.id === run.id)),
    // Taken off in full screen: it stays in the list there, to be put back.
    onDot: runId => { kept.add(runId); toggle(runId); },
  });
  cleanup = () => map.dispose();

  /// Hands the map the runs shown, best first: at once, and again when the
  /// lines not fetched yet have arrived.
  function drawRuns(refit) {
    handRuns(refit);
    const missing = [...shown.keys()].filter(x => !runs.has(x));
    if (missing.length) Promise.all(missing.map(load)).then(() => handRuns(refit));
  }
  function handRuns(refit) {
    map.setRuns(board.filter(b => shown.has(b.id) || kept.has(b.id)).map(b => {
      const j = runs.get(b.id) || {};
      return { id: b.id, color: shown.get(b.id) || null, path: j.path || [], name: nameOf(b), time: b.duration, own: b === own };
    }), refit);
    const lost = board.filter(b => shown.has(b.id) && runs.has(b.id) && !(runs.get(b.id).path || []).length), failed = lost.filter(b => runs.get(b.id).failed);
    map.setNote(!board.length ? "" : !shown.size ? "No run on the map" : failed.length ? "Could not load " + failed.map(nameOf).join(", ")
      : lost.length ? "No line recorded: " + lost.map(nameOf).join(", ") : "");
    marksAndLength();
  }
  /// The picked run's structures and markers, and the bar's length and split marks.
  function marksAndLength() {
    const on = picked && shown.has(picked.id), j = on && runs.get(picked.id);
    map.setMarks(j && ((j.events || []).length || (j.buildings || []).length)
      ? { run: { id: picked.id }, events: j.events || [], buildings: j.buildings || [] } : null);
    map.bar.setLength(Math.max(0, ...board.filter(b => shown.has(b.id)).map(b => b.duration)), on ? picked.splits.slice(0, -1).map(num).filter(isFinite) : []);
  }

  // --- the runners ---
  const rows = new Map();   // run id -> { row, dot }
  board.forEach((b, i) => {
    const dot = el("button", { type: "button", onclick: () => { kept.delete(b.id); toggle(b.id); } });
    const notes = [b.flagged && ["Under review", "Much faster than the best so far: a moderator looks at it before it counts"],
      b.modApi && ["ModAPI", "Played with ModAPI mods loaded"], b.mods && ["Mods", "Played with other mods loaded: " + b.mods]].filter(Boolean);
    const row = el("div", { class: "brow rrow", tabindex: "0", onclick: e => { if (!e.target.closest("button")) pick(b); } },
      el("span", { class: "rk" }, i + 1), el("span", { class: "dc" }, dot),
      el("span", { class: "nm" }, el("span", { class: "l1" }, el("span", { class: "n", title: nameOf(b) }, nameOf(b))),
        notes.length ? el("span", { class: "under", title: notes.map(n => n[1]).join("\n") }, notes.map(n => n[0]).join(" · ")) : null),
      el("span", { class: "tm" }, runTime(b.duration)), el("span", { class: "dt" }, date(b.recorded)));
    row.addEventListener("keydown", e => { if (e.key === "Enter" && e.target === row) pick(b); });
    rows.set(b.id, { row, dot });
  });
  // A long list would push the splits off the screen: the first rows, and any that is picked, on the map or the reader's.
  const FIRST = 10;
  let all = board.length <= FIRST + 2;
  const more = all ? null : el("button", { class: "act lite", type: "button", "aria-expanded": "false",
    onclick: () => { all = !all; more.setAttribute("aria-expanded", String(all)); markRows(); } });
  function markRows() {
    if (more) more.textContent = all ? "Show the first " + FIRST : "Show all " + board.length;
    for (const [i, b] of board.entries()) {
      const { row, dot } = rows.get(b.id), on = shown.has(b.id);
      row.hidden = !all && i >= FIRST && b !== picked && b !== own && !on;
      row.classList.toggle("pk", b === picked);
      if (b === picked) row.setAttribute("aria-current", "true"); else row.removeAttribute("aria-current");
      row.classList.toggle("own", b === own);
      dot.className = on ? "dot" : "dot off";
      if (on) dot.style.setProperty("--c", shown.get(b.id));
      dot.title = on ? "Hide on the map" : "Show on the map";
      dot.setAttribute("aria-label", "Show " + nameOf(b) + " on the map");
      dot.setAttribute("aria-pressed", String(on));
    }
  }
  function toggle(runId) {
    if (!shown.delete(runId)) shown.set(runId, nextColor());
    if (runId === lent) lent = null;
    const next = picked && !shown.has(picked.id) && board.find(b => shown.has(b.id));
    if (next) { picked = next; map.setFocus(next.id); }
    redraw();
  }
  function pick(b) {
    if (!b || b === picked && shown.has(b.id)) return;
    picked = b;
    if (lent) shown.delete(lent);
    lent = shown.has(b.id) ? null : b.id;
    if (lent) shown.set(lent, nextColor());
    map.setFocus(b.id);
    redraw();
  }
  function redraw() {
    markRows(); drawSplits(); drawRuns(false);
    const b = picked;
    if (b && !runs.has(b.id)) load(b.id).then(() => { if (picked === b) { drawSplits(); marksAndLength(); } });   // its load-removed time
  }

  // --- the picked run's splits ---
  const splits = el("div", { class: "board splits" });
  /// What a run can be compared to: the best segments, the record, the
  /// reader's own best and the runs on the map - never the run itself.
  function versusList() {
    const others = board.filter(b => b !== picked && (b === board[0] || b === own || shown.has(b.id)));
    let sum = 0;
    return [{ key: "best", name: "best segments", splits: route.bestSegments.map(t => sum += num(t)) },
      ...others.map(b => ({ key: b.id, name: nameOf(b), splits: b.splits.map(num) }))];
  }
  function drawSplits(focusVs) {
    splits.hidden = !picked;
    if (!picked) return;
    const list = versusList(), against = list.find(x => x.key === versus) || list[1] || list[0], j = runs.get(picked.id) || {};
    const choices = el("div", { class: "inl", hidden: true }, list.filter(x => x !== against).map(x =>
      el("button", { type: "button", onclick: e => { versus = x.key; drawSplits(!e.detail); } }, "VS " + x.name.toUpperCase())));
    // One run on the route: nothing to compare it to, its best segments are its own.
    const only = list.length < 2, alone = route.runs < 2;
    const name = against.key === "best" ? ["BEST", el("span", { class: "seg" }, " SEGMENTS")] : el("span", { class: "who", title: against.name }, against.name.toUpperCase());
    const vs = alone ? null : only ? el("span", { class: "vs" }, "VS ", name) : el("button", { type: "button", class: "vs", "aria-expanded": "false", onclick: () => {
      choices.hidden = !choices.hidden;
      vs.classList.toggle("on", !choices.hidden); vs.setAttribute("aria-expanded", String(!choices.hidden));
    } }, "VS ", name, el("i", { class: "cv" }));
    const line = (cls, name, cmp, cmpCls, seg, t) => el("div", { class: "brow" + cls }, el("span", { class: "nm" }, name),
      el("span", { class: "dl" + cmpCls }, cmp), el("span", { class: "sg" }, seg), el("span", { class: "tm" }, t));
    const sums = [];
    // Load-removed: only where the game loaded, so the two times differ.
    if (j.loads > 0 && j.lrt != null) sums.push(["Load-removed", j.loads + (j.loads === 1 ? " load" : " loads"), j.lrt]);
    if (isFinite(num(route.sumOfBest))) sums.push(["Sum of best", "", route.sumOfBest]);
    splits.replaceChildren(
      el("div", { class: "bhead" }, el("span", null, "SPLIT"), el("span", { class: "dl" }, vs), el("span", { class: "sg" }, "SEGMENT"), el("span", { class: "tm" }, "TIME")),
      choices,
      ...route.splitNames.map((name, i) => {
        const t = num(picked.splits[i]), d = t - num(against.splits[i]), seg = segAt(picked.splits, i);
        const gold = !alone && seg <= num(route.bestSegments[i]) + 0.0005;   // the best anyone has done it
        return line("", name, alone ? "" : delta(d), !isFinite(d) ? "" : gold ? " gold" : d < -0.0005 ? " g" : d > 0.0005 ? " r" : "", runTime(seg), runTime(t));
      }),
      ...sums.map(([name, seg, t], i) => line(i ? " sum2" : " sum", name, "", "", seg, runTime(t))));
    if (focusVs && !only) vs.focus({ preventScroll: true });
  }

  // --- the page ---
  const timed = route.end.kind !== "none";
  const others = spot.routes.filter(x => x !== route);
  const routeLink = x => el("a", { href: "/spot/" + encodeURIComponent(spot.id) + (x === spot.routes[0] ? "" : "/" + encodeURIComponent(x.route)) },
    x === spot.routes[0] ? "Current route" : "Older route · " + date(x.firstSeen), " · " + x.runs + (x.runs === 1 ? " run" : " runs"));
  show(
    el("div", { class: "headrow" }, el("h1", null, spot.name)),
    el("div", { class: "spotgrid" },
      el("section", { class: "mapcol" }, map.el),
      el("section", { class: "datacol" },
        timed ? el("div", { class: "board runs" },
          el("div", { class: "bhead" }, el("span", { class: "rk" }, "#"), el("span"), el("span", null, "RUNNER"), el("span", { class: "tm" }, "TIME"), el("span", { class: "dt" }, "DATE")),
          board.map(b => rows.get(b.id).row)) : null,
        more ? el("div", { class: "older" }, more) : null,
        board.length ? null : el("div", { class: "empty" }, timed ? "No runs yet. A run finished in the game shows here." : "No timer: a place to teleport to."),
        splits,
        others.map(x => el("div", { class: "older" }, routeLink(x))))));

  // A click with the mouse leaves no focus behind: SPACE stays play / pause.
  view.querySelector(".datacol").addEventListener("click", e => { if (e.detail && document.activeElement !== document.body) document.activeElement.blur(); });

  if (picked) map.setFocus(picked.id); else map.bar.el.classList.add("still");
  markRows();
  drawSplits();
  drawRuns(true);
  if (picked) load(picked.id).then(() => drawSplits());   // its load-removed time

  // The reader's own row, once it is known who they are.
  const who = me || await loadMe();
  if (!who.runner || !board.length || !view.contains(splits)) return;
  own = board.find(b => b.runner === who.runner) || null;
  if (!own && route === spot.routes[0]) {
    // Their best came from another install linked to them: the account page's list knows its place.
    const mine = (await api("/me/best").catch(() => [])).find(x => x.kind === "spot" && x.href === "/spot/" + encodeURIComponent(spot.id));
    own = mine && board[mine.place - 1] || null;
  }
  if (own) { markRows(); drawSplits(); drawRuns(false); }
}
