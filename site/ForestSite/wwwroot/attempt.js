// forest.deter.cloud: a run mode attempt's page, /attempt/<id> (run mode
// phase 3, docs/run-mode.md). The link the game copies (Runs tab, Copy
// link). The verdict in plain words, the two halves it comes from - what
// the site saw during the run (the codes' chain and its checkpoints) and
// what ran in the game (the report) - and a "check a code" box for a
// verifier with the video open. Public: reports are never editable.
// Uses el / api / time / show / loading / failed from app.js.
"use strict";

const VERDICTS = {
  // What green means (T-0479; REVIEW.md: the tool never decides a run): the log matches what the site received, on time.
  green: ["Checked", "The log matches what the site received, on time, and nothing else ran in the game."],
  amber: ["Partly checked", "Nothing contradicts it, but some of it can only be checked against the codes in the video."],
  // Amber from the site's checks of the log (T-0476; forest-ux 2026-12-01): it wins over the codes' amber.
  amberLog: ["Needs a look", "The log disagrees with itself, see below."],
  red: ["Problems found", "Something below contradicts the run, or something ran that a run does not allow."],
  running: ["In progress", "The attempt is still running, or its log has not reached the site yet."],
};
const MARKS = { ok: "✓", bad: "✗", pending: "…", warn: "!", allowed: "✓", note: "i", green: "✓", amber: "…", red: "✗" };

/// ms -> "1:23" (the attempt's real time, as the log's lines say it).
function clock(ms) {
  const s = Math.floor(ms / 1000);
  return s >= 3600 ? Math.floor(s / 3600) + ":" + String(Math.floor(s / 60) % 60).padStart(2, "0") + ":" + String(s % 60).padStart(2, "0")
                   : Math.floor(s / 60) + ":" + String(s % 60).padStart(2, "0");
}

/// [level, text, details?]: details (internal names) behind a fold.
function lineList(items) {
  return el("ul", { class: "findings" }, items.map(([level, text, details]) =>
    el("li", { class: "f-" + level }, el("span", { class: "mark", "aria-hidden": "true" }, MARKS[level] || "·"),
      el("div", null, text, details && details.length ? el("details", { class: "raw" }, el("summary", null, "Which parts (the game's own names)"),
        el("ul", { class: "partlist" }, details.map(d => el("li", null, d)))) : null))));
}

/// api(), with the admin's token when this browser holds one (admin.js).
async function attemptApi(path) {
  const t = typeof adminToken === "function" ? adminToken() : "";
  if (!t) return api(path);
  const r = await fetch("/api" + path, { headers: { "X-Admin-Token": t } });
  if (!r.ok) throw new Error((await r.json().catch(() => ({}))).error || r.statusText);
  return r.json();
}

async function attemptPage(id) {
  document.title = "Run attempt · Forest Practice Runs";
  loading();
  const mine = visit;
  let a;
  // A reset or unfinished attempt is private (T-0650): its runner sees it signed in from the game
  // (the session cookie, T-0652), an admin signed in on /admin with their token.
  try { a = await attemptApi("/attempts/" + encodeURIComponent(id)); }
  catch (e) {
    if (mine !== visit) return;
    if (e.message !== "no such attempt") return failed(e);
    return show(el("div", { class: "about" },
      el("h1", null, "Run attempt"),
      el("p", { class: "error" }, "No such attempt, or it is private."),
      el("p", null, "A reset or unfinished attempt is seen only by its runner. If it is yours, ",
        el("a", { href: "/signin" }, "sign in"), " (from the game, or with speedrun.com) and open this link again.")));
  }
  if (mine !== visit) return;
  const [head, says] = VERDICTS[a.verdict === "amber" && a.checks && a.checks.length ? "amberLog" : a.verdict] || VERDICTS.running;
  const catName = a.rules ? a.rules.name : a.category;
  document.title = (catName || "Run") + " attempt" + (a.runnerName ? " by " + a.runnerName : "") + " · Forest Practice Runs";

  const when = a.issued || a.received;
  const cat = a.rules;   // the category version the report names (phase 4)
  const facts = [
    ["Category", cat ? cat.name + " (version " + cat.version + ")" : a.category || "-"],
    ["Runner", a.runnerName || a.runner],
    // A new-game start has no spot page: its Start row below says where it began.
    ...(a.start ? [] : [["Spot", a.spot ? el("a", { href: "/spot/" + encodeURIComponent(a.spot) }, a.spot) : "none (started by hand)"]]),
    ["Game", a.mode || "-"],
    ...(a.start ? [["Start", "New game, " + a.start.difficulty + ", " + a.start.spawn + " spawn"]] : []),
    ["Started", a.startedAt ? a.startedAt + " (the runner's clock)" : a.started || (when ? new Date(when).toLocaleString() : "-")],
    ["Timer", a.finalTimerMs > 0 ? time(a.finalTimerMs / 1000) : "-"],
    // Load-removed time: the timer without the game's loads (logs with load lines).
    ...(a.loads && a.finalTimerMs > 0 ? [["Load-removed", time(a.loads.lrtMs / 1000) + " (" + a.loads.count +
      (a.loads.count === 1 ? " load, " : " loads, ") + time(a.loads.timedMs / 1000) + " on the timer)"]] : []),
    ["Length", a.durationMs > 0 ? clock(a.durationMs) + " real time" : "-"],
    ["Ended", a.ended ? a.endReason || "-" : "not yet"],
    ["Online", a.online ? "yes - " + a.checkpoints + " checkpoint(s) reached the site during the run" : "no - started offline"],
    ["Plugin", a.plugin || "-"],
  ];

  // Check a code: the box a verifier types a code from the video into.
  // Six characters; four on an attempt from before T-0479 (the log's own length, codeLength).
  const codeLen = a.codeLength || 6;
  const codeWord = codeLen === 4 ? "four" : "six";
  const input = el("input", { class: "search code", maxlength: codeLen + 2, placeholder: "Code", "aria-label": "Code from the video",
    autocomplete: "off", spellcheck: "false" });
  const result = el("div", { class: "coderesult", "aria-live": "polite" });
  async function check() {
    const code = input.value.replace(/[\s-]/g, "");
    if (code.length !== codeLen) { result.replaceChildren(el("p", { class: "sub" }, "A code on this attempt is " + codeWord + " characters.")); return; }
    result.replaceChildren(el("p", { class: "sub" }, "Checking…"));
    let f;
    try { f = await attemptApi("/attempts/" + encodeURIComponent(id) + "/code/" + encodeURIComponent(code)); }
    catch (e) { result.replaceChildren(el("p", { class: "error" }, "Could not check: " + e.message)); return; }
    if (!a.ended) { result.replaceChildren(el("p", { class: "sub" }, "The attempt's log has not reached the site yet, so there is nothing to check against.")); return; }
    if (!f.matches.length) {
      result.replaceChildren(el("p", { class: "f-bad" }, "“" + f.code + "” is not in this attempt's log. Check you read it right " +
        "(O and 0 count as the same, and so do I, L and 1). A video showing codes that are not here is not this attempt."));
      return;
    }
    result.replaceChildren(el("p", { class: "f-ok" }, "“" + f.code + "” shows " + f.matches.map(m =>
      "at " + clock(m.realMs) + " into the attempt" + (m.timerMs >= 0 ? " (timer " + time(m.timerMs / 1000) + ")" : "")).join(", ") + "."));
  }
  input.addEventListener("keydown", e => { if (e.key === "Enter") check(); });

  // The category's rules as they were for this attempt: what the overlay
  // allowed, the banned moves (checked by eye for now) and the rules.
  // The numbers a forced feature ran with (a manhunt's log / item caps).
  function forcedNumbers(c) {
    const parts = [];
    if (c.features.some(f => f.key === "logs" && f.policy === "forced")) parts.push("logs held " + (c.logcap > 0 ? c.logcap : 5));
    if (c.features.some(f => f.key === "itemcaps" && f.policy === "forced"))
      parts.push((c.caps || []).length ? "item caps " + c.caps.map(k => k.name + " " + k.cap).join(", ") : "no item caps set");
    return parts.length ? el("p", null, "Set for everyone: " + parts.join("; ") + ".") : null;
  }
  let rules = null;
  if (cat) {
    const special = cat.features.filter(f => f.policy !== "locked");
    rules = el("section", null,
      el("h2", null, "The category's rules"),
      el("p", { class: "note" }, cat.name + ", version " + cat.version + " - as the moderators had it when this attempt ran." +
        (cat.antisplice ? "" : " This category does not use the anti-splice codes.")),
      special.length ? el("p", null, "Overlay features: " + special.map(f => f.label + " (" + (f.policy === "forced" ? "on for everyone" : "runner's choice") + ")").join(", ") +
        ". Everything else is locked.") : el("p", null, "Every overlay feature that changes the game is locked."),
      forcedNumbers(cat),
      cat.banned.length ? el("div", null, el("h3", null, "Banned moves (check the video)"), el("ul", null, cat.banned.map(b => el("li", null, b)))) : null,
      cat.rules.length ? el("details", { class: "raw" }, el("summary", null, "Rules"), el("ul", null, cat.rules.map(r => el("li", null, r)))) : null);
  }

  // Moves the game saw (the plugin's detection): leads for the verifier,
  // never part of the verdict.
  const moves = a.moves && a.moves.length ? el("section", null,
    el("h2", null, "Moves the game saw"),
    el("p", { class: "note" }, "The game noticed these during the attempt. They are not a verdict: check them on the video " +
      "at the time shown, against the category's banned moves."),
    lineList(a.moves.map(m => [m.maybeBanned ? "warn" : "note",
      clock(m.realMs) + " - " + m.label + ": " + m.detail +
        (m.pos ? " (at " + m.pos.map(v => Math.round(v)).join(", ") + ")" : "") + "." +
        (m.maybeBanned ? " The category bans “" + m.maybeBanned + "” - this may be it." : "")]))) : null;

  // What happened in the run (the audit log, src/Data/RunAudit): the
  // rundown to skim first, the timeline behind it, filtered by kind. Like
  // the moves, what the game saw - never part of the verdict.
  let audit = null;
  if (a.events && a.events.length) {
    const rows = a.events.map(e => el("tr", { "data-group": e.group },
      el("td", { class: "r" }, clock(e.realMs)),
      el("td", { class: "r" }, e.timerMs >= 0 ? time(e.timerMs / 1000, 1) : ""),
      el("td", null, e.label),
      el("td", { class: "name" }, e.detail || "",
        e.pos ? el("span", { class: "sub" }, " (at " + e.pos.map(v => Math.round(v)).join(", ") + ")") : null)));
    const groups = [["", "All", a.events.length]].concat((a.eventGroups || []).map(g => [g.id, g.label, g.count]));
    const chips = groups.map(([id, label, n]) => el("button", {
      class: "chip" + (id === "" ? " on" : ""), type: "button", "aria-pressed": id === "" ? "true" : "false",
      onclick: ev => pick(id, ev.currentTarget) }, label + " (" + n + ")"));
    function pick(id, btn) {
      for (const c of chips) { const yes = c === btn; c.classList.toggle("on", yes); c.setAttribute("aria-pressed", yes ? "true" : "false"); }
      for (const r of rows) r.hidden = id !== "" && r.dataset.group !== id;
    }
    audit = el("section", null,
      el("h2", null, "What happened in the run"),
      el("p", { class: "note" }, "What the game saw during the attempt, as it happened. Times are real time from the attempt's start, " +
        "the same clock as the codes, so a line can be found on the video. Not a verdict."),
      a.rundown && a.rundown.length ? lineList(a.rundown.map(t => ["note", t])) : null,
      el("details", { class: "raw", open: a.events.length <= 150 ? "" : null },
        el("summary", null, "Timeline (" + a.events.length + " line" + (a.events.length === 1 ? "" : "s") + ")"),
        el("div", { class: "chips", role: "group", "aria-label": "Show only" }, chips),
        el("div", { class: "tablewrap" }, el("table", { class: "timeline" },
          el("thead", null, el("tr", null, el("th", { class: "r" }, "Time"), el("th", { class: "r" }, "Timer"),
            el("th", null, "What"), el("th", null, "Detail"))),
          el("tbody", null, rows)))));
  }

  // The route on the map (the log's 1 Hz positions): the spot page's map,
  // line and ghost dot, with a play / scrub bar. Not for a log with no
  // positions (still running, or from before they were kept).
  let replay = null;
  const path = a.path || [];
  if (path.length >= 2) {
    const canvas = el("canvas", { "aria-label": "Map of the attempt's route" });
    const map = new RunMap(canvas);
    const layers = mapLayers(map, null);
    const end = path[path.length - 1][0];
    const clk = el("span", { class: "clock" }, clock(0));
    const slider = el("input", { type: "range", min: 0, max: 1000, value: 0, step: 1, "aria-label": "Time" });
    const play = el("button", { type: "button", title: "Play / pause", "aria-label": "Play" }, "▶");
    const speed = el("select", { "aria-label": "Playback speed" }, [1, 2, 4, 8].map(s => el("option", { value: s, selected: s === 2 }, s + "×")));
    let t = 0, playing = false, raf = 0, last = 0;
    const setTime = v => {
      t = Math.max(0, Math.min(end, v));
      clk.textContent = clock(t * 1000);
      slider.value = Math.round(t / end * 1000);
      map.setTime(t);
    };
    const tick = now => {
      if (!playing) return;
      if (last) setTime(t + (now - last) / 1000 * Number(speed.value));
      last = now;
      if (t >= end) { playing = false; play.textContent = "▶"; play.setAttribute("aria-label", "Play"); return; }
      raf = requestAnimationFrame(tick);
    };
    play.addEventListener("click", () => {
      playing = !playing;
      play.textContent = playing ? "❚❚" : "▶";
      play.setAttribute("aria-label", playing ? "Pause" : "Play");
      if (playing) { if (t >= end) setTime(0); last = 0; raf = requestAnimationFrame(tick); }
    });
    slider.addEventListener("input", () => { playing = false; play.textContent = "▶"; setTime(slider.value / 1000 * end); });
    cleanup = () => { playing = false; cancelAnimationFrame(raf); };
    map.setRuns([{ color: "#e5c501", path }], true);
    replay = el("section", null,
      el("h2", null, "The route"),
      el("p", { class: "note" }, "Where the runner was each second of the attempt (real time, the same clock as the codes). Drag to pan, scroll to zoom."),
      el("div", { class: "mapwrap" }, canvas, el("div", { class: "maptools" }, layers),
        el("div", { class: "scrub" }, play, slider, clk, speed)));
  }

  const recording = a.recording && a.recording.judged === false && a.recording.verdict !== "red"
    ? el("p", { class: "sub" }, "Not judged: " + (cat ? cat.name : "this category") + " does not use the anti-splice codes. A log that contradicts the site would still show here.")
    : a.recording ? lineList(a.recording.why.map(t => [a.recording.verdict, t]))
    : el("p", { class: "sub" }, a.online ? a.checkpoints + " checkpoint(s) so far. The verdict comes when the log arrives." : "Nothing yet.");
  // The site's own checks of the log against itself (T-0476):
  // amber, with the time; no category or client turns them off.
  const checks = !a.checks ? null : el("section", null,
    el("h2", null, "Checks on the log"),
    el("p", { class: "note" }, "The site compares the log with itself: the splits in route order, and the final timer against the log's real time."),
    lineList(a.checks.length ? a.checks.map(c => ["warn", c.text])
      : [["ok", "Nothing in the log contradicts itself."]]));
  const findings = a.findings ? lineList(a.findings.map(f => [f.level, f.text, f.details]))
    : el("p", { class: "sub" }, "The game's report comes with the log, at the attempt's end.");

  show(
    // Played with ModAPI loaded (T-0295; the author's words).
    el("h1", null, "Run attempt", a.modApi ? el("span", { class: "tag bad" }, "ModAPI Detected") : null,
      a.mods ? el("span", { class: "tag bad", title: "Other mods loaded: " + a.mods }, "Mods Detected: " + a.mods) : null,
      a.held ? el("span", { class: "tag" }, "Held back") : null),
    el("p", { class: "sub" }, [catName, a.runnerName || a.runner, when ? date(when) : null].filter(Boolean).join(" · ")),
    // Held back by the runner (T-0292; the author's words): not in any list until they show it.
    a.held ? el("p", { class: "note" }, "The runner has not shown this run yet: it is not in the lists.")
      : a.heldUntil ? el("p", { class: "note" }, "Held back by the runner until " + date(a.heldUntil) + ".") : null,
    el("section", { class: "verdict v-" + (VERDICTS[a.verdict] ? a.verdict : "running") },
      el("div", { class: "vhead" }, el("span", { class: "mark", "aria-hidden": "true" }, MARKS[a.verdict] || "…"), head),
      el("p", null, says),
      // The category's rules the attempt broke (wrong spot or start state, where the clock started or
      // stopped; T-0872): the reason the box is red when the codes and the report are fine.
      a.offRule && a.offRule.length ? lineList(a.offRule.map(t => ["red", t])) : null,
      // Whatever the colour: the tool does not rule on a run (T-0479).
      el("p", { class: "note" }, "This is not a ruling on the run. For a record, a moderator compares this attempt's path and events with the video.")),
    el("div", { class: "tablewrap" }, el("table", { class: "facts" }, el("tbody", null,
      facts.map(([k, v]) => el("tr", null, el("th", null, k), el("td", null, v)))))),
    replay,
    rules,
    moves,
    audit,
    cat && !cat.antisplice ? null : el("section", null,
      el("h2", null, "Check a code"),
      el("p", { class: "note" }, "In run mode the game shows a " + codeWord + "-character code at the top of the screen that changes every second. " +
        "Pause the video at a few moments, type the code you see, and compare where it shows: the moments should be as far apart here " +
        "as in the video. A spliced-in piece shows codes from another attempt, which are not in this log."),
      el("div", { class: "signin" }, input, el("button", { class: "chip", onclick: check }, "Check")),
      result),
    el("section", null,
      el("h2", null, "What the site saw during the run"),
      recording),
    checks,
    el("section", null,
      el("h2", null, "What ran in the game"),
      findings,
      a.report ? el("details", { class: "raw" }, el("summary", null, "The report as the game wrote it"), el("pre", null, a.report)) : null),
    el("p", { class: "btnrow" },
      a.ended ? el("a", { class: "btn", href: "/api/attempts/" + encodeURIComponent(id) + "/log", download: id + ".log" }, "Download the log") : null,
      el("span", { class: "sub" }, "Attempt " + id)));
}
