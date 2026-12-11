// forest.deter.cloud: /category/<id> - a published run category's full
// board (T-0545). The game's Runs tab loads the top 50 of the same board
// (/api/categories/<id>/board.txt) and links here for the rest.
// Query: ?difficulty=<d> (one of the category's, when it has several),
// ?view=top|recent|mine, ?runner=<id> (mine: that runner's finished runs).
// Uses el / time / date / api / show / loading from app.js.
"use strict";

const BOARD_VIEWS = [["top", "Top times"], ["recent", "Recent"]];
/// The game's difficulty names (Data/PlaneSites.Difficulties) as runners say them.
const DIFFICULTY_NAMES = { Peaceful: "Peaceful", Normal: "Normal", Hard: "Hard", HardSurvival: "Hard Survival" };
const VERDICT_NAMES = { green: "", approved: "approved by a moderator", amber: "not verified", red: "not valid" };

async function categoryPage(id) {
  document.title = "Run category · Forest Practice Runs";
  loading();
  const q = new URLSearchParams(location.search);
  const want = { difficulty: q.get("difficulty") || "", view: q.get("view") || "top", runner: q.get("runner") || "" };
  let b;
  try {
    const qs = new URLSearchParams();
    for (const k in want) if (want[k]) qs.set(k, want[k]);
    b = await api("/categories/" + encodeURIComponent(id) + "/board?" + qs);
  } catch (e) {
    show(el("h1", null, "Run category"), el("p", { class: "empty" }, "No such board: the category is not published, or the link is wrong."));
    return;
  }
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
        return el("tr", { class: r.rank >= 1 && r.rank <= 3 && !mine ? "p" + r.rank : "" },
          el("td", { class: "r" }, r.rank ? String(r.rank) : ""),
          el("td", { class: "name" }, el("a", { href: "/attempt/" + encodeURIComponent(r.id) }, r.name || r.runner),
            verdict ? el("div", { class: "sub" }, verdict) : null),
          el("td", { class: "r" }, time(r.timerMs / 1000)),
          el("td", { class: "r wide", title: r.at }, date(r.at)),
          el("td", { class: "r wide" }, r.rankWhenSet ? "#" + r.rankWhenSet : ""));
      }))));

  show(
    el("h1", null, b.name),
    el("p", { class: "note" }, mine ? "One runner's finished runs in this category, newest first, with each run's check."
      : "Every verified run mode run in this category: each runner's best."),
    diffs, views,
    el("p", { class: "sub" }, facts),
    table);
}
