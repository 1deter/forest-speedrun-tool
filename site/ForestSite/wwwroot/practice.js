// forest.deter.cloud: /practice, the spots runners made, and the one search
// box of the RUNS and PRACTICE lists (author, 2026-12-19: two tabs, one search
// for both). listSearch(own) gives a list page its box; while letters are
// typed, the results stand in the list's place, a band per kind. The text is
// kept in the address (?q=), so Back from a result returns to the results.
// Uses el / api / runTime / show / frame / loadMe from app.js, runRows from home.js.
"use strict";

pages.practice = { tab: "practice", open: () => practicePage() };

/// The plugin's own default categories say nothing: those spots group as "Other", last.
const PLAIN_CATEGORIES = new Set(["", "my spots", "spots", "segments", "other"]);
function spotGroup(s) {
  const c = (s.category || "").trim();
  return PLAIN_CATEGORIES.has(c.toLowerCase()) ? "" : c;
}

/// Every spot as a row, in the list's order (by group, then name):
/// { name, href, group, record, by, pb, tag }, the values as they read.
async function spotRows() {
  const [spots, pbs] = await Promise.all([api("/spots"), spotPbs()]);
  const byText = (a, b) => a.localeCompare(b, undefined, { sensitivity: "base", numeric: true });
  return spots.map(s => {
    const href = "/spot/" + encodeURIComponent(s.id), teleport = s.timed === false;
    return { name: s.name, href, group: spotGroup(s) || "Other", record: runTime(s.best), by: s.bestBy, pb: pbs.get(href) || "",
             tag: teleport ? "Teleport" : "", empty: !s.runs && !teleport, last: !spotGroup(s) };
  }).sort((a, b) => a.last - b.last || byText(a.group, b.group) || byText(a.name, b.name));
}
/// The signed-in runner's PB per spot, "0:44.015 · #3"; none signed out.
async function spotPbs() {
  return new Map((await myBest()).filter(b => b.kind === "spot").map(b => [b.href, runTime(b.ms / 1000) + " · #" + b.place]));
}

/// /api/me/best, [] signed out. A list never fails for want of its PBs; a
/// sign-in that ended meanwhile (401) is asked again, so the page reads signed out.
async function myBest() {
  if (!(me || await loadMe()).runner) return [];
  try { return await api("/me/best"); }
  catch (e) { if (e.status === 401) await loadMe(); return []; }
}

async function practicePage() {
  pageTitle("Practice");
  loading();
  const asked = visit;
  let rows;
  try { rows = await spotRows(); } catch (e) { return asked === visit ? failed(e, "Practice") : undefined; }
  if (asked !== visit) return;
  if (!rows.length) return show(listSearch(el("div", { class: "empty" }, "No spots yet. A run uploaded from the game brings its spot here.")));
  // The column names stand once, on the first band.
  const groups = new Map();
  for (const r of rows) {
    const key = r.group.toLowerCase();
    if (!groups.has(key)) groups.set(key, []);
    groups.get(key).push(r);
  }
  show(listSearch(spotTable([...groups.values()].map((g, i) =>
    [spotBand(g[0].group.toUpperCase(), ...(i ? [] : ["BEST", "BY", "PB"])),
     g.map(r => spotRow(r, r.name, r.tag ? el("span", { class: "tag" }, r.tag) : null))]))));
}

// The table of both, PRACTICE and the results: name, best, by, PB (signed in).
function spotTable(kids) { return el("div", { class: "cats spots" + (me.runner ? "" : " out") }, kids.flat(2)); }
function spotCells(rec, by, pb) {
  return [el("span", { class: "rec" }, rec), el("span", { class: "by" }, by), me.runner ? el("span", { class: "pb" }, pb) : null];
}
function spotBand(name, rec = "", by = "", pb = "") { return el("div", { class: "bhead" }, el("span", null, name), spotCells(rec, by, pb)); }
function spotRow(r, name, tag) {
  return el("div", { class: "crow" }, el("span", { class: "cn sn" }, el("a", { class: "e", href: r.href, title: r.tag ? "No timer: a place to teleport to" : null }, name), tag),
    spotCells(r.empty ? el("span", { class: "norun" }, "No runs yet") : r.record, r.by, r.pb));
}

// --- the search ------------------------------------------------------------------------

/// A list page's search box, over `own` (the page's own list).
function listSearch(own) {
  const lit = document.querySelector(".tabs a.sel"), tab = lit ? lit.dataset.tab : "";
  const input = el("input", { type: "search", placeholder: "Search", "aria-label": "Search categories and spots", autocomplete: "off", spellcheck: "false" });
  input.value = new URLSearchParams(location.search).get("q") || "";
  const box = el("div");
  const asked = visit;
  let rows = null, have = false;   // both kinds' rows, asked for with the first letter typed; have = they are here
  async function draw() {
    const q = input.value.trim();
    frame({ tab: q ? "" : tab });   // the results are neither tab's
    if (!q) return box.replaceChildren(own);
    if (!have) box.replaceChildren(el("div", { class: "loading" }, "Loading"));
    let found;
    try { found = await (rows = rows || Promise.all([runRows(), spotRows()])); have = true; }
    catch (e) {
      rows = null;   // the next letter asks again
      if (asked === visit && input.value.trim() === q) box.replaceChildren(el("p", { class: "error" }, "Could not load: " + e.message));
      return;
    }
    if (asked === visit && input.value.trim() === q) box.replaceChildren(searchResults(q, ...found));
  }
  input.addEventListener("input", () => {
    const q = input.value.trim();
    history.replaceState(null, "", location.pathname + (q ? "?" + new URLSearchParams({ q }) : ""));
    draw();
  });
  draw();
  return [el("div", { class: "headrow" }, el("label", { class: "find" }, input)), box];
}

/// The results: the categories, then the spots. A spot can be found by its
/// group's name too; those come last.
function searchResults(q, runs, spots) {
  const ranked = hits => hits.filter(Boolean).sort((a, b) => a.rank - b.rank || a.score - b.score);   // equal ones keep the list's order
  const cats = ranked(runs.map(r => {
    const m = findLetters(q, r.name);
    return m && { rank: m.rank, score: m.score, row: el("div", { class: "crow" },
      el("span", { class: "cn" }, el("a", { href: r.href }, marked(r.name, m.at))), spotCells(r.record || el("span", { class: "norun" }, "No runs yet"), r.by, r.pb)) };
  }));
  const found = ranked(spots.map(s => {
    const m = findLetters(q, s.name), g = m ? null : findLetters(q, s.group);
    return (m || g) && { rank: m ? m.rank : 2, score: (m || g).score,
      row: spotRow(s, m ? marked(s.name, m.at) : s.name, el("span", { class: "tag" }, g ? marked(s.group, g.at) : s.group)) };
  }));
  if (!cats.length && !found.length) return el("div", { class: "empty" }, "Nothing found.");
  return spotTable([
    cats.length ? [spotBand("RUNS", "RECORD", "BY", "PB"), cats.map(h => h.row)] : [],
    found.length ? [cats.length ? spotBand("PRACTICE", "BEST") : spotBand("PRACTICE", "BEST", "BY", "PB"), found.map(h => h.row)] : [],
  ]);
}

/// Where the typed letters are in `text`: { at: [index], rank, score } or null.
/// Letters together (rank 0) come before letters in order with some skipped
/// (rank 1), which is the tool's own search: src/Data/FuzzyFind.cs, the same
/// rules and score (lower = better), so both find the same things.
const MAX_GAP = 3;   // letters skipped inside a word, at most
function findLetters(q, text) {
  const low = Array.from({ length: text.length }, (_, i) => { const c = text[i].toLowerCase(); return c.length === 1 ? c : text[i]; });
  const typed = q.toLowerCase(), wordStart = i => i === 0 || !/[\p{L}\p{N}]/u.test(text[i - 1]);
  const line = low.join("");
  let best = null;
  for (let i = line.indexOf(typed); i >= 0; i = line.indexOf(typed, i + 1)) {
    const score = i === 0 ? 0 : wordStart(i) ? 1 : 4;
    if (!best || score < best.score) best = { rank: 0, score, at: Array.from({ length: typed.length }, (_, k) => i + k) };
  }
  if (best) return best;
  const letters = typed.replace(/ /g, "");
  for (let start = 0; start < low.length; start++) {
    if (low[start] !== letters[0]) continue;
    const at = [start];
    let score = start === 0 ? 0 : wordStart(start) ? 1 : 4;
    for (let k = 1; k < letters.length; k++) {
      const last = at[at.length - 1], i = low.indexOf(letters[k], last + 1);
      if (i < 0 || (!wordStart(i) && i - last - 1 > MAX_GAP)) { score = -1; break; }
      if (i !== last + 1) score += wordStart(i) ? 2 : 5;
      at.push(i);
    }
    if (score >= 0 && (!best || score < best.score)) best = { rank: 1, score, at };
  }
  return best;
}
/// `text` with the letters at `at` marked; letters side by side are one mark.
function marked(text, at) {
  const hit = new Set(at), out = [];
  for (let i = 0; i < text.length;) {
    let j = i;
    while (j < text.length && hit.has(j) === hit.has(i)) j++;
    out.push(hit.has(i) ? el("mark", null, text.slice(i, j)) : text.slice(i, j));
    i = j;
  }
  return out;
}
