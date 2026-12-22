// forest.deter.cloud: / = RUNS, the published run categories and their runs.
// Not redesigned yet (T-0961 stage 2 A: the list of categories, each board its
// own page): drawn with old.css, the official runs as the home page had them.
// Uses el / api / time / date / show from app.js.
"use strict";

pages[""] = { tab: "runs", old: true, open: () => homePage() };

/// The folds key for "Show recent runs" (true = on).
const RECENT_KEY = "official-recent";

async function homePage() {
  pageTitle("");
  loading();
  let official;
  try { official = await api("/official"); } catch (e) { return failed(e); }
  const box = el("div", { class: "official" });
  const folded = readFolded();
  const isOpen = (key, def) => key in folded ? !folded[key] : def;

  /// Finished run mode attempts per published category, apart from the
  /// spots (author, 2026-10-08); not shown at all while none is published.
  function render() {
    if (!official.length) { box.replaceChildren(el("p", { class: "empty" }, "No categories published yet.")); return; }
    const open = isOpen("official", true);
    const runs = official.reduce((n, c) => n + c.count, 0);
    const recent = !!folded[RECENT_KEY];   // per viewer, kept with the folds
    box.replaceChildren(el("section", { class: "group" + (open ? "" : " folded") },
      foldHeading("h2", "Official runs", runs, open, true, () => { folded["official"] = open; writeFolded(folded); render(); }),
      !open ? null : [
        el("p", { class: "note" }, "Each runner's best finished run mode run in the published categories, fastest first."),
        el("button", { class: "chip" + (recent ? " on" : ""), type: "button", "aria-pressed": String(recent),
          onclick: () => { folded[RECENT_KEY] = !recent; writeFolded(folded); render(); } }, "Show recent runs"),
        ...official.map(c => {
          const key = "official/" + c.id, catOpen = isOpen(key, true);
          return el("div", { class: "subgroup" + (catOpen ? "" : " folded") },
            foldHeading("h3", c.name, c.count, catOpen, true, () => { folded[key] = catOpen; writeFolded(folded); render(); }),
            !catOpen ? null : !c.runs.length ? el("p", { class: "empty" }, "No finished runs yet.") : [
              officialList(c.runs, recent),
              c.count > c.runs.length ? el("p", { class: "note" }, "The " + c.runs.length + " fastest of " + c.count + " runners.") : null,
            ]);
        }),
      ]));
  }
  /// A runner's row: their best run (a link to its page). With recent runs
  /// on, under it their latest runs, each a link, and the average of them.
  function officialList(runs, recent) {
    return el("ul", { class: "spots" }, runs.map(r => el("li", null,
      el("a", { href: "/attempt/" + encodeURIComponent(r.id) },
        el("span", { class: "name" }, r.runnerName || r.runner),
        el("span", { class: "meta" }, date(r.at)),
        el("span", { class: "best" }, time(r.timerMs / 1000))),
      !recent ? null : el("div", { class: "recent" },
        el("span", { class: "sub" }, "Latest " + r.recent.length + (r.recent.length === 1 ? " run" : " runs") + ", average " + time(r.avgMs / 1000) + ": "),
        r.recent.map(x => el("a", { class: "chip small", href: "/attempt/" + encodeURIComponent(x.id), title: date(x.at) }, time(x.timerMs / 1000)))))));
  }
  render();
  show(el("h1", null, "Runs"), box);
}

/// The categories as the search's rows (practice.js): { name, href, record, by, pb }, as they read.
async function runRows() {
  const [official, best] = await Promise.all([api("/official"), (me || await loadMe()).runner ? api("/me/best") : []]);
  return official.map(c => {
    const top = c.runs[0], ids = new Set(c.runs.map(r => "/attempt/" + encodeURIComponent(r.id)));
    const pb = best.find(b => b.kind === "run" && ids.has(b.href));
    return { name: c.name, href: "/category/" + encodeURIComponent(c.id), record: top ? runTime(top.timerMs / 1000) : "", by: top ? top.runnerName || top.runner : "",
             pb: pb ? runTime(pb.ms / 1000) + " · #" + pb.place : "" };
  });
}
