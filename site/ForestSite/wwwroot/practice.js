// forest.deter.cloud: /practice, the spots runners made.
// Not redesigned yet (T-0961 stage 2 B, with the one search over runs and
// spots): drawn with old.css, the spot list as the home page had it.
// Uses el / api / time / show from app.js.
"use strict";

pages.practice = { tab: "practice", old: true, open: () => practicePage() };

/// A spot's category as the list groups it: the plugin's defaults ("My
/// spots", "Segments", "Spots") say nothing and group as "Other".
const PLAIN_CATEGORIES = new Set(["", "my spots", "spots", "segments"]);
function categoryOf(s) {
  const c = (s.category || "").trim();
  return PLAIN_CATEGORIES.has(c.toLowerCase()) ? "" : c;
}

async function practicePage() {
  pageTitle("Practice");
  loading();
  let spots;
  try { spots = await api("/spots"); } catch (e) { return failed(e); }
  const list = el("div");
  const search = el("input", { class: "search", type: "search", placeholder: "Search spots", "aria-label": "Search spots" });
  // Folded groups, per viewer (this browser): { key: true / false }; a key
  // missing = the group's default. Searching opens everything it finds.
  const folded = readFolded();
  const isOpen = (key, def) => key in folded ? !folded[key] : def;
  function render() {
    const q = search.value.trim().toLowerCase();
    const shown = spots.filter(s => !q || (s.name + " " + s.category + " " + (s.by || "")).toLowerCase().includes(q));
    // Runners' spots are the timed ones with runs - the site's point - and
    // come first; community spots are mostly teleports (author, 2026-09-27),
    // folded by default while none of them has a run.
    const runners = shown.filter(s => !s.community), community = shown.filter(s => s.community);
    const sections = [
      { key: "runners", title: "Runners' spots", spots: runners, open: true,
        empty: "No runs uploaded yet. Runs appear here once runners upload them from the game." },
      { key: "community", title: "Community spots", spots: community, open: spots.some(s => s.community && s.runs > 0),
        empty: "None published yet." },
    ];
    list.replaceChildren(...sections.filter(x => x.spots.length || !q).map(x => {
      const open = q ? true : isOpen(x.key, x.open);
      const body = !open ? null : x.spots.length ? spotGroups(x.key, x.spots, q) : el("p", { class: "empty" }, x.empty);
      return el("section", { class: "group" + (open ? "" : " folded") },
        foldHeading("h2", x.title, x.spots.length, open, !q, () => { folded[x.key] = open; writeFolded(folded); render(); }), body);
    }));
    if (q && !shown.length) list.append(el("p", { class: "empty" }, "Nothing matches “" + search.value + "”."));
  }
  /// A section's spots by category (the runner's own, set in the game's
  /// editor); one list when they all share one.
  function spotGroups(section, list, q) {
    const byCat = new Map();
    for (const s of list) {
      const c = categoryOf(s);
      if (!byCat.has(c)) byCat.set(c, []);
      byCat.get(c).push(s);
    }
    if (byCat.size < 2) return spotList(list, true);
    const cats = [...byCat.keys()].sort((a, b) => (a === "") - (b === "") || a.localeCompare(b, undefined, { sensitivity: "base" }));
    return cats.map(c => {
      const key = section + "/" + c, open = q ? true : isOpen(key, true);
      return el("div", { class: "subgroup" + (open ? "" : " folded") },
        foldHeading("h3", c || "Other", byCat.get(c).length, open, !q, () => { folded[key] = open; writeFolded(folded); render(); }), open ? spotList(byCat.get(c), false) : null);
    });
  }
  function spotList(list, withCategory) {
    return el("ul", { class: "spots" }, list.map(s => el("li", null,
      el("a", { href: "/spot/" + encodeURIComponent(s.id) },
        el("span", { class: "name" }, s.name, el("span", { class: "sub" },
          "  " + [withCategory ? s.category : "", s.by ? "by " + s.by : ""].filter(Boolean).join(" · "))),
        el("span", { class: "meta" }, s.runners ? s.runners + (s.runners === 1 ? " runner" : " runners") : s.timed === false ? "teleport" : "no runs yet"),
        el("span", { class: "best" }, time(s.best))))));
  }
  search.addEventListener("input", render);
  render();
  show(
    el("h1", null, "Spots"),
    el("p", { class: "note" }, "Practice segments and everyone's runs of them: lines, ghosts and splits, recorded by ForestOverlay in game."),
    search, list);
  search.focus({ preventScroll: true });
}
