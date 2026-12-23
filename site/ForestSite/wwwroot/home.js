// forest.deter.cloud: / = RUNS, the published run categories, each a row with
// its record that opens its board (category.js). The search over it and the
// spots is practice.js's (listSearch), which reads the rows with runRows.
"use strict";

pages[""] = { tab: "runs", open: () => homePage() };

/// A row per category, its values as the table writes them ("" = none).
async function runRows() {
  return (await api("/categories")).map(c => ({
    name: c.name, href: "/category/" + encodeURIComponent(c.id),
    record: c.record ? runTime(c.record.ms / 1000) : "", by: c.record ? c.record.by : "",
    runners: c.record ? String(c.runners) : "", latest: date(c.latest),
    pb: c.pb ? runTime(c.pb.ms / 1000) + " · #" + c.pb.rank : "",
  }));
}

async function homePage() {
  pageTitle("");
  loading();
  const visitor = visit, who = me || await loadMe();
  if (visitor !== visit) return;
  let rows;
  try { rows = await runRows(); } catch (e) { return failed(e, "Runs"); }
  const cell = (cls, ...kids) => el("span", { class: cls || null }, ...kids);
  const out = !who.runner;   // signed out: no PB column
  const list = !rows.length ? el("div", { class: "empty" }, "No categories yet.")
    : el("div", { class: "cats lst" + (out ? " out" : "") },
      el("div", { class: "bhead" }, cell("", "CATEGORY"), cell("rec", "RECORD"), cell("by", "BY"),
        cell("g", "RUNNERS"), cell("g lt", "LATEST RUN"), out ? null : cell("pb", "PB")),
      rows.map(r => el("div", { class: "crow" },
        cell("cn", el("a", { href: r.href }, r.name)),
        cell("rec", r.record || cell("norun", "No runs yet")), el("span", { class: "by", title: r.by }, r.by),
        cell("g", r.runners), cell("g lt", r.latest), out ? null : cell("pb", r.pb))));
  show(el("h1", { class: "vh" }, "Runs"), listSearch(list));
}
