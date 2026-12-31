// forest.deter.cloud: /category/<id> - a run category's board, a runner a row
// with their fastest verified time. The game's Runs tab loads the top 50 of
// the same board (/api/categories/<id>/board.txt) and links here for the rest.
// Query: ?difficulty=<d> (only a category with a board for each has them; none
// named = the one it opens on), ?view=recent.
// speedrun.com's verified runs rank in (T-0639): such a row has the SRC tag
// and links there, with the runner's slower tool run under it.
"use strict";

pages.category = { tab: "runs", deep: 2, open: parts => parts[1] ? categoryPage(parts[1]) : notFound() };

const BOARD_ORDERS = [["top", "Top times"], ["recent", "Recent"]];
let rulesOpen = "";   // the category whose RULES the reader opened: they stay open when a pick draws the board again

async function categoryPage(id) {
  // Another pick of the board on screen: it stays until the new one is here.
  if (view.dataset.board !== id || !view.querySelector(".picks")) loading();
  const q = new URLSearchParams(location.search), asked = q.get("difficulty") || "";
  const order = q.get("view") === "recent" ? "recent" : "top";
  const visitor = visit, who = me || await loadMe();
  if (visitor !== visit) return;
  let b;
  try {
    b = await api("/categories/" + encodeURIComponent(id) + "/board?" + new URLSearchParams(
      { speedrun: "1", view: order, difficulty: asked || "default", ...(who.runner ? { runner: who.runner } : {}) }));
  } catch (e) { return e.status === 404 ? notFound() : failed(e, "Board"); }   // also a category not published
  pageTitle(b.name);

  /// The page's own address for another pick.
  const link = (difficulty, v) => "/category/" + encodeURIComponent(id) + "?" +
    new URLSearchParams({ ...(difficulty ? { difficulty } : {}), view: v });
  const word = (key, label, on, href) => el("a", { class: on ? "sel" : null, "aria-current": on ? "true" : null, "data-key": key, href }, label);
  const cell = (cls, ...kids) => el("span", { class: cls || null }, ...kids);

  const rules = rulesBand("RULES", b.category, { spawn: b.spawnName, end: b.endName });
  const showRules = on => {
    rulesOpen = on ? id : "";
    rules.classList.toggle("open", on);
    rulesAct.classList.toggle("on", on);
    rulesAct.setAttribute("aria-expanded", String(on));
  };
  const rulesAct = el("button", { class: "act", type: "button", "data-key": "rules", onclick: () => showRules(rulesOpen !== id) }, "Rules");
  showRules(rulesOpen === id);
  const src = cls => b.srcUrl ? el("a", { class: cls, href: srcHref(b.srcUrl), target: "_blank", rel: "noopener" }, "speedrun.com ↗") : null;

  /// Difficulty and order as words; on a phone the difficulty is a value that opens its list in place.
  function picks() {
    const others = b.difficulties.filter(d => d !== b.difficulty);
    const opts = el("div", { class: "opts", hidden: "" }, others.map(d => el("a", { "data-key": "val", href: link(d, order) }, d)));
    const val = el("button", { class: "val dif", type: "button", "data-key": "val", "aria-expanded": "false", "aria-label": "Difficulty: " + b.difficulty, onclick: () => {
      opts.hidden = !opts.hidden;
      val.classList.toggle("open", !opts.hidden);
      val.setAttribute("aria-expanded", String(!opts.hidden));
    } }, el("span", null, b.difficulty), el("i", { class: "cv", "aria-hidden": "true" }));
    return [el("div", { class: "picks" },
      b.difficulties.length ? [el("div", { class: "words dif", role: "group", "aria-label": "Difficulty" },
        b.difficulties.map(d => word(d, d, d === b.difficulty, link(d, order)))), val] : null,
      el("div", { class: "words ord", role: "group", "aria-label": "Order" },
        BOARD_ORDERS.map(([v, label]) => word(v, label, v === order, link(b.difficulty, v))))), opts];
  }

  function row(r) {
    const theirs = r.source === "speedrun.com", name = r.name || r.runner;
    const own = who.runner && r.runner === who.runner;
    return el("div", { class: "brow" + (r.rank === 1 ? " first" : "") + (own ? " own" : "") },
      cell("rk", r.rank),
      cell("nm",
        cell("l1", el("span", { class: "n", title: name },
          theirs ? el("a", { href: srcHref(r.srcUrl), target: "_blank", rel: "noopener" }, name)
            : el("a", { href: "/attempt/" + encodeURIComponent(r.id) }, name)),
          theirs ? el("span", { class: "tag", title: "Verified on speedrun.com" }, "SRC")
            : r.verdict === "approved" ? el("span", { class: "tag", title: "Approved by a moderator" }, "Approved") : null),
        r.tool ? cell("under", "Best with the tool ",
          el("a", { href: "/attempt/" + encodeURIComponent(r.tool.id) }, runTime(r.tool.timerMs / 1000))) : null),
      cell("tm", runTime(r.timerMs / 1000)), cell("dt", date(r.at)));
  }

  const empty = !b.runs.length;
  const key = view.contains(document.activeElement) ? document.activeElement.dataset.key : null;
  show(
    el("div", { class: "headrow" }, el("h1", null, b.name), el("div", { class: "acts" }, rulesAct, src("act src"))),
    rules,
    empty && !asked ? null : picks(),   // the board it opens on is empty: every one is
    empty ? el("div", { class: "empty" }, "No runs yet. A finished run in run mode sets the first time.")
      : [el("div", { class: "board" + (b.category.multiplayer === "yes" ? " teams" : "") },
          el("div", { class: "bhead" }, cell("rk", "#"), cell("", "RUNNER"), cell("tm", "TIME"), cell("dt", "DATE")),
          b.runs.map(row))],
    el("div", { class: "srcfoot" }, src("act")));
  view.dataset.board = id;
  if (key) [...view.querySelectorAll("[data-key]")].find(e => e.dataset.key === key)?.focus({ preventScroll: true });
}

/// A line of written rules without its dash and last full stop.
function ruleWords(line) { return String(line || "").replace(/^[\s*-]+/, "").replace(/[\s.]+$/, ""); }

/// What a written rule is about, when a setting can say it: "start", "end", "difficulty",
/// "players"; "" for the rest.
function ruleKind(line) {
  const l = ruleWords(line);
  if (/^time starts\b/i.test(l)) return "start";
  if (/^time ends\b/i.test(l) || /^crashing the plane$/i.test(l)) return "end";
  if (/^runner (can )?chooses? (any )?difficulty$/i.test(l)) return "difficulty";
  if (/^(peaceful|normal|hard(mode)?|creative)((\s*,\s*|\s+or\s+|\s+and\s+)(peaceful|normal|hard(mode)?|creative))*$/i.test(l)) return "difficulty";
  if (/^no co-?op$/i.test(l)) return "players";
  return "";
}

/// True when a setting of the category already says what the written rule says: the band's row
/// is made from the setting and the line is not shown (author, 2026-12-30, T-2811: the rules a
/// runner reads come from the category's configuration). `c`: Categories.View.
function ruleCovered(line, c) {
  const kind = ruleKind(line);
  if (kind === "start") return c.start === "newgame";   // by hand, no setting says when
  if (kind === "end") return /^time ends\b/i.test(ruleWords(line)) || c.end === "end-button-crash";
  if (kind === "players") return c.multiplayer === "no";
  return kind === "difficulty";
}

/// A category's rules as a band that opens in place (.open), made from its settings: when the
/// time starts (a new-game start) and ends, the difficulty, the players, the plane spawn, what
/// is not allowed. The written lines no setting covers follow in the moderators' words ("-No
/// OOB" under Not allowed, the rest under Also); /admin's form shows the same band while editing.
/// `c`: Categories.View; spawn: its suggested plane spawn's name; end: its end event in words.
function rulesBand(title, c, { spawn = "", end = "" } = {}) {
  const lines = c.rules.filter(l => !ruleCovered(l, c)).map(ruleWords).filter(Boolean);
  const capital = s => s.charAt(0).toUpperCase() + s.slice(1);
  const take = re => {
    const found = lines.filter(l => re.test(l));
    for (const l of found) lines.splice(lines.indexOf(l), 1);
    return found.map(l => l.replace(re, ""));
  };
  const starts = take(/^time starts\b[\s:,]*/i), not = take(/^no\s+/i);
  const add = m => { if (!not.some(n => n.toLowerCase().includes(m.toLowerCase()))) not.push(m); };
  c.banned.forEach(add);
  for (const r of c.moveRules || []) add(r.replace(/^No /, ""));   // the moves answered as banned
  const list = items => items.map(t => el("div", null, capital(t)));
  const rows = [
    ["Time starts", c.start === "newgame" ? (c.clock === "control" ? "First control after the plane crash" : "First input after the plane crash") : starts.length ? list(starts) : null],
    ["Time ends", end || c.endWords],
    ["Difficulty", gameWords(c.difficulty, c.creative)],
    ["Players", c.multiplayer === "yes" ? "Multiplayer" : c.multiplayer === "no" ? "Single player" : null],
    ["Plane spawn", spawn ? spawn + " suggested" : null],
    ["Required", c.requires === "100-percent" ? "The 100% items held and the To Do List done" : null],
    ["Not allowed", capital(not.join(", "))],
    ["Also", lines.length ? list(lines) : null],
  ].filter(([, v]) => v);
  return el("div", { class: "rules" }, el("div", { class: "bhead" }, title),
    el("dl", null, rows.map(([k, v]) => [el("dt", null, k), el("dd", null, v)]).flat()));
}

/// What a category is played on. Creative is one of the difficulties (author, 2026-12-30, T-2810),
/// stored as two values: `difficulty` (any / peaceful / normal / hard / "normal, hard") and
/// `creative` (any / yes / no). A Creative game reads Peaceful, so "Creative as well" can only be
/// said where Peaceful is allowed. Each choice: [difficulty|creative, its words]; /admin's form offers these.
const GAME_CHOICES = [["any|any", "Any"], ["peaceful|no", "Peaceful"], ["normal|no", "Normal"], ["hard|no", "Hard"], ["any|yes", "Creative"],
  ["normal, hard|no", "Normal or Hard"], ["peaceful|any", "Peaceful or Creative"], ["any|no", "Peaceful, Normal or Hard"]];

/// The choice a stored pair means; "" for one no game can match (Creative on Normal or Hard).
function gameChoice(difficulty, creative) {
  const d = difficulty || "any";
  if (creative === "yes") return d === "any" || d === "peaceful" ? "any|yes" : "";
  return d + "|" + (creative === "no" || (d !== "any" && d !== "peaceful") ? "no" : "any");
}

function gameWords(difficulty, creative) {
  const found = GAME_CHOICES.find(g => g[0] === gameChoice(difficulty, creative));
  return found ? found[1] : "Creative";
}

/// Only speedrun.com's own pages are linked (the stored link is speedrun.com's API data).
function srcHref(url) {
  return /^https:\/\/(www\.)?speedrun\.com\//.test(url || "") ? url : "#";
}
