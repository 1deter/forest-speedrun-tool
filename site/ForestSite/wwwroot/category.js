// forest.deter.cloud: /category/<id> - a published run category's full
// board (T-0545). The game's Runs tab loads the top 50 of the same board
// (/api/categories/<id>/board.txt) and links here for the rest.
// Query: ?difficulty=<d> (one of the category's, when it has several),
// ?view=top|recent|mine, ?runner=<id> (mine: that runner's finished runs).
// Top times also rank in speedrun.com's verified runs (T-0639, mock rev 3):
// each runner's fastest verified time; a speedrun.com time has a grey SRC
// tag and links to speedrun.com, with the runner's slower tool run under it.
// Uses el / time / date / api / show / loading from app.js.
"use strict";

const BOARD_VIEWS = [["top", "Top times"], ["recent", "Recent"]];
/// The game's difficulty names (Data/PlaneSites.Difficulties) as runners say them.
const DIFFICULTY_NAMES = { Peaceful: "Peaceful", Normal: "Normal", Hard: "Hard" };
const VERDICT_NAMES = { green: "", approved: "approved by a moderator", amber: "not verified", red: "not valid" };

async function categoryPage(id) {
  document.title = "Run category · Forest Practice Runs";
  loading();
  const mineVisit = visit;
  const q = new URLSearchParams(location.search);
  const want = { difficulty: q.get("difficulty") || "", view: q.get("view") || "top", runner: q.get("runner") || "" };
  let b;
  try {
    const qs = new URLSearchParams();
    for (const k in want) if (want[k]) qs.set(k, want[k]);
    qs.set("speedrun", "1");   // speedrun.com's rows (only the top view of the whole category has them)
    b = await api("/categories/" + encodeURIComponent(id) + "/board?" + qs);
  } catch (e) {
    if (mineVisit !== visit) return;
    show(el("h1", null, "Run category"), el("p", { class: "empty" }, "No such board: the category is not published, or the link is wrong."));
    return;
  }
  if (mineVisit !== visit) return;
  document.title = b.name + " · Forest Practice Runs";

  /// The page's own address for another pick (the board reloads with it).
  const link = change => {
    const next = Object.assign({}, want, change), qs = new URLSearchParams();
    for (const k in next) if (next[k] && !(k === "view" && next[k] === "top")) qs.set(k, next[k]);
    const s = qs.toString();
    return "/category/" + encodeURIComponent(id) + (s ? "?" + s : "");
  };
  const chip = (label, on, href) => el("a", { class: "chip" + (on ? " on" : ""), href, "aria-current": on ? "page" : null }, label);

  const mine = b.view === "mine";
  const diffs = b.difficulties.length ? el("div", { class: "chips", "aria-label": "Difficulty" },
    chip("All difficulties", !b.difficulty, link({ difficulty: "" })),
    b.difficulties.map(d => chip(DIFFICULTY_NAMES[d] || d, b.difficulty === d, link({ difficulty: d })))) : null;
  const views = el("div", { class: "chips", "aria-label": "Order" },
    BOARD_VIEWS.map(([v, label]) => chip(label, b.view === v, link({ view: v, runner: "" }))),
    mine ? chip("One runner's runs", true, link({})) : null);

  const facts = [
    b.runners + (b.runners === 1 ? " runner" : " runners"),
    b.spawnName ? "suggested plane spawn: " + b.spawnName : "",
  ].filter(Boolean).join(" · ");

  const table = !b.runs.length ? el("p", { class: "empty" }, mine ? "No finished runs." : "No runs yet.")
    : el("div", { class: "tablewrap" }, el("table", { class: "board" },
      el("thead", null, el("tr", null,
        el("th", { class: "r" }, "#"), el("th", null, "Runner"), el("th", { class: "r" }, "Time"),
        el("th", { class: "r wide" }, "Date"), el("th", { class: "r wide", title: "Its place on the board the day it was set" }, "When set"))),
      el("tbody", null, b.runs.map(r => {
        const verdict = VERDICT_NAMES[r.verdict] || "";
        const src = r.source === "speedrun.com";
        // a speedrun.com time: its page there, the SRC tag, and the runner's tool run under it
        const name = src
          ? [el("a", { href: srcHref(r.srcUrl), rel: "noopener", target: "_blank" }, r.name), el("span", { class: "tag" }, "SRC"),
             r.tool ? el("div", { class: "sub" }, "Best with the tool ",
               el("a", { href: "/attempt/" + encodeURIComponent(r.tool.id) }, time(r.tool.timerMs / 1000))) : null]
          : [el("a", { href: "/attempt/" + encodeURIComponent(r.id) }, r.name || r.runner),
             verdict ? el("div", { class: "sub" }, verdict) : null,
             r.srcUrl ? el("div", { class: "sub" }, el("a", { href: srcHref(r.srcUrl), rel: "noopener", target: "_blank" }, "speedrun.com ↗")) : null];
        return el("tr", { class: r.rank >= 1 && r.rank <= 3 && !mine ? "p" + r.rank : "" },
          el("td", { class: "r" }, r.rank ? String(r.rank) : ""),
          el("td", { class: "name" }, name),
          el("td", { class: "r" }, time(r.timerMs / 1000)),
          el("td", { class: "r wide", title: r.at }, date(r.at)),
          el("td", { class: "r wide" }, r.rankWhenSet ? "#" + r.rankWhenSet : ""));
      }))));

  show(
    el("h1", null, b.name),
    el("p", { class: "note" }, mine ? "One runner's finished runs in this category, newest first, with each run's check."
      : "Each runner's fastest verified time."),
    diffs, views,
    el("p", { class: "sub" }, facts),
    table);
}

/// Only speedrun.com's own pages are linked (the stored link is speedrun.com's API data).
function srcHref(url) {
  return /^https:\/\/(www\.)?speedrun\.com\//.test(url || "") ? url : "#";
}
