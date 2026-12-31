// forest.deter.cloud: the author's page, /admin (not in the nav).
// Spot submissions (approve / reject), runs flagged as much faster than the
// route's best, amber official attempts (approve / take back), spots (delete an accidental upload), runners (ban, reset a
// lost token), the activity log, and - the owner only - the knowledge bot, the
// Discord PB posts and other admins' tokens.
// Every call carries this admin's token, kept in this browser only.
// Uses el / time / date / show / loading from app.js.
"use strict";

pages.admin = { old: true, deep: Infinity, open: parts => adminPage(parts[1]) };

const ADMIN_KEY = "forest-admin-token";
function adminToken() { try { return localStorage.getItem(ADMIN_KEY) || ""; } catch { return ""; } }
function setAdminToken(t) { try { if (t) localStorage.setItem(ADMIN_KEY, t); else localStorage.removeItem(ADMIN_KEY); } catch { } }

/// A GET whose reader left for another page meanwhile never answers, as api() does.
async function adminCall(method, path, body) {
  if (method !== "GET") return adminFetch(method, path, body);
  const asked = visit, left = () => asked !== visit, never = () => new Promise(() => {});
  try { const got = await adminFetch(method, path); return left() ? never() : got; }
  catch (e) { if (left()) return never(); throw e; }
}
async function adminFetch(method, path, body) {
  const r = await fetch("/api/admin" + path, { method, headers: { "X-Admin-Token": adminToken() }, body });
  if (r.status === 403) { const e = new Error("the admin token was refused"); e.denied = true; throw e; }
  if (!r.ok) throw await apiError(r);
  const type = r.headers.get("content-type") || "";
  return type.includes("json") ? r.json() : type.startsWith("text/") ? r.text() : null;
}

/// Draws a tab again once a change is through, unless its reader left it meanwhile.
function again(tab) {
  const asked = visit;
  return () => { if (asked === visit) { unsaved = null; adminPage(tab); } };
}

/// "Plane crash dash" -> "plane-crash-dash" (a download file name).
function slug(name) {
  const s = (name || "").toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-+|-+$/g, "");
  return s || "spot";
}

/// A button whose first click only arms it ("Click again to delete").
function confirmButton(label, armedLabel, action) {
  let armed = false, timer = 0;
  const b = el("button", { class: "chip" }, label);
  b.addEventListener("click", () => {
    if (!armed) {
      armed = true; b.textContent = armedLabel; b.classList.add("danger");
      timer = setTimeout(() => { armed = false; b.textContent = label; b.classList.remove("danger"); }, 4000);
      return;
    }
    clearTimeout(timer); armed = false; b.textContent = label; b.classList.remove("danger");
    action();
  });
  return b;
}

async function adminPage(tab) {
  pageTitle("Admin");
  if (!adminToken()) return adminSignIn("");
  loading();
  let me;
  try { me = await adminCall("GET", "/check"); }
  catch (e) { return adminSignIn(e.denied ? "That token was refused." : "Could not reach the site: " + e.message); }

  let subs, flagged, runners, spots;
  try {
    [subs, flagged, runners, spots] = await Promise.all([adminCall("GET", "/submissions"), adminCall("GET", "/flagged"),
      adminCall("GET", "/runners"), adminCall("GET", "/spots")]);
  } catch (e) { return failed(e, "Admin"); }

  const tabs = [
    ["submissions", "Submissions", subs.filter(s => s.status === "open").length],
    ["flagged", "Under review", flagged.filter(f => !f.hidden).length],
    ["approvals", "Amber runs", 0],   // judging each attempt can replay its log: read on its own tab only
    ["spots", "Spots", spots.length],
    ["runners", "Runners", runners.length],
    ["categories", "Categories", 0],
    ["perf", "Performance", 0],
    ["allowed", "Allowed mods", 0],
    ["activity", "Activity", 0],
  ];
  if (me.owner) tabs.push(["bot", "Bot", 0], ["pbposts", "PB posts", 0], ["problems", "Problem reports", 0], ["admins", "Admins", 0]);
  tab = tabs.some(t => t[0] === tab) ? tab : "submissions";
  let body;
  try {
    body = tab === "flagged" ? flaggedView(flagged) : tab === "approvals" ? approvalsView(await adminCall("GET", "/attempts/approvals"), me.name) : tab === "runners" ? runnersView(runners)
      : tab === "spots" ? spotsView(spots) : tab === "activity" ? activityView(await adminCall("GET", "/log"))
      : tab === "bot" ? botView(await adminCall("GET", "/bot"))
      : tab === "pbposts" ? pbPostsView(await adminCall("GET", "/pbposts"))
      : tab === "problems" ? problemsView(await adminCall("GET", "/problems"))
      : tab === "admins" ? adminsView(await adminCall("GET", "/admins"))
      : tab === "perf" ? perfView(await adminCall("GET", "/perf" + perfQuery()))
      : tab === "allowed" ? allowedView(await adminCall("GET", "/allowed"))
      : tab === "categories" ? categoriesView(await adminCall("GET", "/categories"), spots) : submissionsView(subs);
  } catch (e) { return failed(e, "Admin"); }

  show(
    el("div", { class: "adminbar" },
      el("h1", null, "Admin"),
      el("div", { class: "btnrow" }, el("span", { class: "sub" }, "Signed in as " + me.name),
        el("button", { class: "chip", onclick: () => { if (leaveRefused()) return; unsaved = null; setAdminToken(""); adminSignIn("Signed out."); } }, "Sign out"))),
    el("div", { class: "routes" }, tabs.map(([id, label, n]) =>
      el("a", { class: "chip" + (id === tab ? " on" : ""), href: "/admin/" + id }, label + (n ? " · " + n : "")))),
    body);
}

function adminSignIn(message) {
  const input = el("input", { class: "search", type: "password", placeholder: "Admin token", "aria-label": "Admin token", autocomplete: "current-password" });
  const go = () => { if (input.value.trim()) { setAdminToken(input.value.trim()); adminPage(); } };
  input.addEventListener("keydown", e => { if (e.key === "Enter") go(); });
  show(
    el("h1", null, "Admin"),
    el("p", { class: "note" }, "The site's admin token (FOREST_ADMIN_TOKEN on the server). It stays in this browser."),
    el("div", { class: "signin" }, input, el("button", { class: "chip", onclick: go }, "Sign in")),
    message ? el("p", { class: "sub" }, message) : null);
  input.focus();
}

/// A row's action buttons with its own message line under them.
function actions(...buttons) {
  const msg = el("div", { class: "rowmsg" });
  return { box: el("div", { class: "actions" }, el("div", { class: "btnrow" }, buttons), msg), say: t => { msg.textContent = t; } };
}

async function act(say, method, path, done) {
  say("…");
  try { await adminCall(method, path); say(""); done(); }
  catch (e) { say("Failed: " + e.message); }
}

/// Discord's unsaved-changes bar for a form saved by hand (author, 2026-10-08, T-0231): pinned to
/// the bottom while show(true); blocked() turns it red and shakes it when leaving is refused (the
/// page sets app.js's `unsaved`); busy(true) while saving holds both buttons.
function unsavedBar(saveLabel, onSave, onReset) {
  const text = el("span", { class: "unsavedmsg" });
  const reset = el("button", { class: "chip", onclick: onReset }, "Reset");
  const save = el("button", { class: "chip on", onclick: onSave }, saveLabel);
  const box = el("div", { class: "unsaved", role: "status", hidden: "" }, text, el("div", { class: "btnrow" }, reset, save));
  let saving = false;
  return {
    box,
    saving: () => saving,
    show(dirty) {
      if (saving) return;
      box.hidden = !dirty;
      if (!dirty) box.classList.remove("warn");
      else if (!box.classList.contains("warn")) text.textContent = "Careful - you have unsaved changes!";
    },
    blocked() {
      box.hidden = false;
      text.textContent = "Save or reset your changes before leaving.";
      box.classList.remove("warn"); void box.offsetWidth; box.classList.add("warn");   // replay the shake
    },
    say(s) { text.textContent = s; },
    busy(on) { saving = on; save.disabled = reset.disabled = on; if (on) box.classList.remove("warn"); },
  };
}

// --- spot submissions -------------------------------------------------------------

function submissionsView(subs) {
  if (!subs.length) return el("p", { class: "empty" },
    "No submissions yet. Runners send spots from the game: Practice → select a spot → Share → Submit to community.");
  const open = new Set();
  const list = el("div");
  function render() {
    list.replaceChildren(el("div", { class: "tablewrap" }, el("table", null,
      el("thead", null, el("tr", null, el("th", null, "Spot"), el("th", null, "Runner"), el("th", { class: "col-date" }, "Sent"), el("th", { class: "r" }, "Status"))),
      el("tbody", null, subs.flatMap(s => {
        const row = el("tr", { class: open.has(s.id) ? "focus" : "", onclick: () => { open.has(s.id) ? open.delete(s.id) : open.add(s.id); render(); } },
          el("td", { class: "name" }, s.name, s.community ? el("span", { class: "tag" }, "update of a community spot") : null,
            s.startState ? null : el("span", { class: "tag" }, "no start state")),
          el("td", null, s.runnerName || s.runner),
          el("td", { class: "date col-date" }, date(s.uploaded)),
          el("td", { class: "r status-" + s.status }, s.status));
        return open.has(s.id) ? [row, el("tr", { class: "detail" }, el("td", { colspan: 4 }, submissionDetail(s, render)))] : [row];
      })))));
  }
  render();
  return el("section", null,
    el("p", { class: "note" }, "Spots runners want everyone to get. Approving only marks it here: the repo no longer publishes community packs."),
    list);
}

function submissionDetail(s, rerender) {
  const box = el("div", { class: "subdetail" }, el("div", { class: "sub" }, "Loading the file…"));
  let text = null;
  const file = slug(s.name) + ".foseg";
  const a = actions(
    el("button", { class: "chip", onclick: () => {
      if (text === null) return;
      const url = URL.createObjectURL(new Blob([text], { type: "text/plain" }));
      el("a", { href: url, download: file }).click();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
    } }, "Download " + file),
    s.status !== "approved" ? el("button", { class: "chip", onclick: () => act(a.say, "POST", "/submissions/" + s.id + "/approved", () => { s.status = "approved"; rerender(); }) }, "Approve") : null,
    s.status !== "rejected" ? el("button", { class: "chip", onclick: () => act(a.say, "POST", "/submissions/" + s.id + "/rejected", () => { s.status = "rejected"; rerender(); }) }, "Reject") : null,
    s.status !== "open" ? el("button", { class: "chip", onclick: () => act(a.say, "POST", "/submissions/" + s.id + "/open", () => { s.status = "open"; rerender(); }) }, "Back to open") : null);

  adminCall("GET", "/submissions/" + s.id).then(t => {
    text = t;
    const cut = t.indexOf("\n[startstate]");
    const segment = (cut >= 0 ? t.slice(0, cut) : t).split("\n").filter(l => !l.startsWith("#")).join("\n").trim();
    const kb = cut >= 0 ? Math.round((t.length - cut) / 1024) : 0;
    box.replaceChildren(...[
      el("div", { class: "sub" }, "Segment " + s.segment + " · from " + (s.runnerName || s.runner) + " (" + s.runner + ") · " +
        (cut >= 0 ? "start state " + kb + " KB" : "no start state")),
      el("pre", { class: "foseg" }, segment),
      a.box].filter(Boolean));
  }).catch(e => box.replaceChildren(el("p", { class: "error" }, "Could not load the file: " + e.message), a.box));
  return box;
}

// --- runs under review --------------------------------------------------------------

function flaggedView(list) {
  if (!list.length) return el("p", { class: "empty" }, "Nothing under review. A run is flagged when it is under 0.8 × the route's best (3+ runs).");
  const rows = el("tbody");
  function render() {
    rows.replaceChildren(...list.map(f => {
      const a = actions(
        el("button", { class: "chip", title: "Clear the flag: it counts on the board again", onclick: () => act(a.say, "POST", "/runs/" + f.id + "/unflag", () => { list.splice(list.indexOf(f), 1); render(); }) }, "Looks fine"),
        el("button", { class: "chip", onclick: () => act(a.say, "POST", "/runs/" + f.id + (f.hidden ? "/show" : "/hide"), () => { f.hidden = !f.hidden; render(); }) }, f.hidden ? "Show" : "Hide"),
        confirmButton("Delete", "Click again to delete", () => act(a.say, "DELETE", "/runs/" + f.id, () => { list.splice(list.indexOf(f), 1); render(); })));
      return el("tr", null,
        el("td", { class: "name" }, el("a", { href: "/spot/" + encodeURIComponent(f.segment) + "/" + f.route }, f.spot || f.segment),
          f.hidden ? el("span", { class: "tag" }, "hidden") : null,
          f.held ? el("span", { class: "tag", title: "The runner has not shown this run yet: it is not in the lists." }, "held back") : null, a.box),
        el("td", null, f.name || f.runner),
        el("td", { class: "r" }, time(f.duration)),
        el("td", { class: "r date col-date" }, date(f.uploaded)));
    }));
  }
  render();
  return el("section", null, el("div", { class: "tablewrap" }, el("table", { class: "admin" },
    el("thead", null, el("tr", null, el("th", null, "Spot"), el("th", null, "Runner"), el("th", { class: "r" }, "Time"), el("th", { class: "r col-date" }, "Sent"))),
    rows)));
}

// --- amber official attempts (T-0484) ---------------------------------------------------

/// Finished attempts checked by the video's codes only (amber): off the
/// official boards until a moderator approves one; approved ones can be
/// taken back. Attempts the boards refuse outright are not listed.
function approvalsView(list, me) {
  if (!list.length) return el("p", { class: "empty" }, "No amber runs to approve. A finished run whose checks are amber shows here.");
  const rows = el("tbody");
  function render() {
    rows.replaceChildren(...list.map(x => {
      const a = actions(x.approved
        ? confirmButton("Take back", "Click again: it leaves the official board", () => act(a.say, "DELETE", "/attempts/" + encodeURIComponent(x.id) + "/approve",
            // Its verdict moved since (no longer amber): it cannot be approved again, so it leaves the list.
            () => { x.approved = false; x.approvedBy = null; if (x.verdict !== "amber") list.splice(list.indexOf(x), 1); render(); }))
        : el("button", { class: "chip", title: "Count it on the official board", onclick: () => act(a.say, "POST", "/attempts/" + encodeURIComponent(x.id) + "/approve",
            () => { x.approved = true; x.approvedBy = me; render(); }) }, "Approve"));
      return el("tr", null,
        el("td", { class: "name" }, el("a", { href: "/attempt/" + encodeURIComponent(x.id) }, x.categoryName || x.category || x.spot || x.id),
          x.approved ? el("span", { class: "tag" }, "approved" + (x.approvedBy ? " by " + x.approvedBy : ""))
                     : el("span", { class: "tag" }, "waiting"),
          x.verdict !== "amber" ? el("span", { class: "tag" }, "now " + x.verdict) : null,
          x.held ? el("span", { class: "tag", title: "The runner has not shown this run yet: it is not in the lists." }, "held back") : null,
          el("div", { class: "sub" }, x.runnerName || x.runner), a.box),
        el("td", { class: "r" }, time(x.finalTimerMs / 1000)),
        el("td", { class: "r date col-date" }, date(x.received)));
    }));
  }
  render();
  return el("section", null,
    el("p", { class: "note" }, "Finished runs checked by the video's codes only. They count on the official boards once approved. " +
      "Open a run to see its checks before approving it."),
    el("div", { class: "tablewrap" }, el("table", { class: "admin" },
      el("thead", null, el("tr", null, el("th", null, "Run"), el("th", { class: "r" }, "Time"), el("th", { class: "r col-date" }, "Ended"))),
      rows)));
}

// --- spots ---------------------------------------------------------------------------

function spotsView(list) {
  if (!list.length) return el("p", { class: "empty" }, "No spots on the site yet.");
  const rows = el("tbody");
  function render() {
    rows.replaceChildren(...list.map(s => {
      const a = actions(s.community
        ? el("span", { class: "sub" }, "A community spot: it cannot be deleted here.")
        : confirmButton("Delete spot", "Click again: the spot and all " + s.runs + " run(s) go",
            () => act(a.say, "DELETE", "/spots/" + encodeURIComponent(s.id), () => { list.splice(list.indexOf(s), 1); render(); })));
      return el("tr", null,
        el("td", { class: "name" }, el("a", { href: "/spot/" + encodeURIComponent(s.id) }, s.name),
          el("span", { class: "tag" }, s.community ? "community" : "by " + (s.by || "?")), a.box),
        el("td", { class: "r" }, s.runs),
        el("td", { class: "r date col-date" }, s.lastRun ? date(s.lastRun) : "-"));
    }));
  }
  render();
  return el("section", null,
    el("p", { class: "note" }, "Deleting a runner's spot removes it and every run on it. It comes back if its owner uploads a run on it again - ban the runner if it keeps happening."),
    el("div", { class: "tablewrap" }, el("table", { class: "admin" },
      el("thead", null, el("tr", null, el("th", null, "Spot"), el("th", { class: "r" }, "Runs"), el("th", { class: "r col-date" }, "Last run"))),
      rows)));
}

// --- allowed mods (run mode phase 3) ---------------------------------------------------

const ALLOW_KINDS = { mod: "Mod", patcher: "Patcher", code: "Code", patches: "Patches by" };

/// Every mod, patcher, outside code and patch owner a run report named:
/// allowing one turns its "NOT OK" into "allowed by the moderators" on
/// every attempt's page (the exact entry: a new version is a new entry).
function allowedView(list) {
  if (!list.length) return el("p", { class: "empty" }, "No run report has named another mod yet.");
  const rows = el("tbody");
  function render() {
    rows.replaceChildren(...list.map(x => {
      const q = "/allowed?kind=" + encodeURIComponent(x.kind) + "&text=" + encodeURIComponent(x.text);
      const a = actions(x.allowed
        ? confirmButton("Stop allowing", "Click again: attempts with it go red", () => act(a.say, "DELETE", q, () => { x.allowed = false; render(); }))
        : el("button", { class: "chip", onclick: () => act(a.say, "POST", q, () => { x.allowed = true; render(); }) }, "Allow"));
      return el("tr", null,
        el("td", { class: "name" }, el("span", { class: "tag" }, ALLOW_KINDS[x.kind] || x.kind), " ", x.text,
          x.allowed ? el("span", { class: "tag" }, "allowed" + (x.by ? " by " + x.by : "")) : null, a.box),
        el("td", { class: "r" }, x.attempts));
    }));
  }
  render();
  return el("section", null,
    el("p", { class: "note" }, "Everything run reports named besides ForestOverlay. Allow only what is known to be harmless: allowed entries show as " +
      "allowed on every attempt's page instead of making it red. The entry is exact, so a new version of a mod needs allowing again."),
    el("div", { class: "tablewrap" }, el("table", { class: "admin" },
      el("thead", null, el("tr", null, el("th", null, "Named in reports"), el("th", { class: "r" }, "Attempts"))),
      rows)));
}

// --- run categories (run mode phase 4) ---------------------------------------------------

const POLICY_LABEL = { locked: "Locked", allowed: "Runner's choice", forced: "Forced on" };

/// A category as src/Data/RunCategory's text (the server parses it back;
/// the version is the server's).
function categoryText(c) {
  const one = s => String(s ?? "").replace(/[\u0000-\u001f\u007f]/g, " ");
  const lines = ["[category]", "id = " + c.id, "name = " + one(c.name), "version = 0", "status = " + c.status,
    "difficulty = " + c.difficulty, "creative = " + c.creative, "multiplayer = " + c.multiplayer];
  if (c.start === "newgame") lines.push("start = newgame");
  if (c.clock === "control") lines.push("clock = control");
  const end = endTrigger(c.end);
  if (end) lines.push("end = " + one(end));
  if (c.defaultDifficulty) lines.push("difficulty default = " + one(c.defaultDifficulty));
  if (c.requires) lines.push("requires = " + one(c.requires));
  if (c.spot) lines.push("spot = " + one(c.spot));
  if (c.startHash) lines.push("starthash = " + one(c.startHash));
  if (c.spawn) lines.push("spawn = " + one(c.spawn));
  lines.push("antisplice = " + (c.antisplice ? "on" : "off"), "amber = " + (c.amber ? "accepted" : "not accepted"));
  for (const f of c.features) lines.push("feature " + f.key + " = " + f.policy);
  if (c.logcap > 0) lines.push("logcap = " + c.logcap);
  for (const k of c.caps || []) lines.push("cap " + one(k.name).replace(/=/g, "").trim() + " = " + k.cap);
  for (const m of c.moves || []) if (m.policy) lines.push("move " + m.key + " = " + m.policy);
  for (const b of c.banned) if (b.trim()) lines.push("banned = " + one(b.trim()));
  for (const r of c.rules) lines.push("rule = " + one(r));
  if (c.src) lines.push("src = " + c.src);
  return lines.join("\n") + "\n";
}

/// An end event's name as the category's `end` value: "event <name>". Empty = the default (the end button).
function endTrigger(typed) {
  const v = String(typed ?? "").trim();
  if (!v) return "";
  return /^(event|zone|box|poly|item|manual)(\s|$)/i.test(v) ? v : "event " + v;
}

/// The moves of a category nobody has answered: neither speedrun.com's rules nor a moderator. A hidden one needs none.
function toDecide(x) {
  return x.status === "hidden" ? 0 : x.category.moves.filter(m => !m.policy).length;
}

/// Every category: speedrun.com's (drafts until published), the presets
/// and the moderators' own. Each opens into an editor; edits wait for Save
/// on the unsaved-changes bar, which saves every changed editor - each save
/// a new version (attempts keep the version they ran under).
function categoriesView(data, spots) {
  const list = data.list.slice().sort((a, b) =>
    (a.status === "published" ? 0 : a.status === "draft" ? 1 : 2) - (b.status === "published" ? 0 : b.status === "draft" ? 1 : 2) ||
    a.name.localeCompare(b.name));
  // The open editors, kept across redraws so opening another row keeps what was typed.
  const editors = new Map();
  const anyDirty = () => [...editors.values()].some(e => e.dirty());
  const bar = unsavedBar("Save (new version)", saveAll, () => { unsaved = null; adminPage("categories"); });
  const refresh = () => bar.show(anyDirty());
  unsaved = { dirty: () => !bar.saving() && anyDirty(), blocked: bar.blocked };

  const rows = el("tbody");
  function toggle(x) {
    const ed = editors.get(x.id);
    if (ed && ed.dirty()) { bar.blocked(); return; }   // closing would drop its changes
    if (ed) editors.delete(x.id); else editors.set(x.id, categoryEditor(x, data, spots, refresh, {
      others: list.filter(o => o.id !== x.id),
      // What another category allows: its open form's answers, saved or not, else the saved ones.
      settings: id => { const o = editors.get(id); return o ? o.settings() : list.find(c => c.id === id).category; },
    }));
    render();
  }
  function render() {
    rows.replaceChildren(...list.flatMap(x => {
      const ed = editors.get(x.id);
      const row = el("tr", { class: ed ? "focus" : "", onclick: () => toggle(x) },
        el("td", { class: "name" }, x.name, x.changed ? el("span", { class: "tag bad" }, "speedrun.com changed this") : null,
          toDecide(x) ? el("span", { class: "tag" }, toDecide(x) + " to decide") : null,
          toDecide(x) && x.category.moves.some(m => m.clash && !m.policy) ? el("span", { class: "tag bad" }, "rules contradict name") : null),
        el("td", { class: "r status-" + (x.status === "published" ? "approved" : x.status === "draft" ? "open" : "rejected") }, x.status));
      return ed ? [row, el("tr", { class: "detail" }, el("td", { colspan: 2 }, ed.node))] : [row];
    }));
  }
  render();

  async function saveAll() {
    const redraw = again("categories");
    const changed = [...editors.values()].filter(e => e.dirty());
    const outs = [];
    for (const e of changed) {
      const out = e.collect();   // null = its own message says what is wrong
      if (!out) { bar.say("Not saved - see the message in " + e.name() + "."); return; }
      outs.push([e, out]);
    }
    bar.busy(true);
    bar.say("Saving…");
    const done = [];
    for (const [e, out] of outs) {
      try { const r = await adminCall("PUT", "/categories/" + out.id + "?from=" + e.version(), categoryText(out)); done.push(out.name + " v" + r.version); e.saved(r.version); e.say("Saved as version " + r.version + "."); }
      catch (err) {
        e.say("Failed: " + err.message);
        bar.busy(false);
        bar.say("Not saved: " + out.name + (done.length ? " (saved: " + done.join(", ") + ")" : "") + " - " + err.message);
        return;
      }
    }
    bar.say("Saved: " + done.join(", ") + ".");
    setTimeout(redraw, 900);
  }

  const sync = actions(el("button", { class: "chip", onclick: async () => {
    if (leaveRefused()) return;   // it reloads the list
    const redraw = again("categories");
    sync.say("Reading speedrun.com…");
    try {
      const r = await adminCall("POST", "/categories/sync");
      sync.say(r.done.length ? r.done.length + " change(s) - reloading" : "No changes on speedrun.com.");
      if (r.done.length) setTimeout(redraw, 800);
    } catch (e) { sync.say("Failed: " + e.message); }
  } }, "Check speedrun.com now"), el("button", { class: "chip", onclick: () => newCategory() }, "New category"),
    el("span", { class: "sub lastcheck" }, lastCheck(data.lastSync)));

  function newCategory() {
    if (leaveRefused()) return;   // it reloads the list
    const name = prompt("The new category's name (e.g. Manhunt - Hard):");
    if (!name || !name.trim()) return;
    const id = slug(name.trim()).slice(0, 60);   // an id is 60 at most, a name 80
    if (list.some(x => x.id === id)) { sync.say("A category with that id exists: " + id); return; }
    const c = { id, name: name.trim(), status: "draft", difficulty: "any", creative: "any", multiplayer: "any", start: "byhand", clock: "first-input", end: "", spot: "", spawn: "", antisplice: true,
      amber: true, moves: [], banned: [], rules: [], src: "", logcap: 0, caps: [], features: data.features.map(f => ({ key: f.key, label: f.label, policy: f.def })) };
    adminCall("PUT", "/categories/" + id + "?from=0", categoryText(c)).then(again("categories"), e => sync.say("Failed: " + e.message));
  }

  return el("section", { class: "hasbar" },
    sync.box,
    el("div", { class: "tablewrap" }, el("table", { class: "admin" },
      el("thead", null, el("tr", null, el("th", null, "Category"), el("th", { class: "r" }, "Status"))),
      rows)),
    bar.box);
}

/// "2026-12-30T19:43:04Z (13 change(s))" (the server's last-sync line) as "Checked Dec 30, 19:43".
function lastCheck(line) {
  const d = new Date(String(line || "").split(" ")[0]);
  return isNaN(d) ? "Not checked yet" : "Checked " + d.toLocaleString(undefined, { month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" });
}

/// The written rules a moderator ticks instead of typing: the lines speedrun.com's categories
/// share that no setting says. [the line a tick adds, what marks a rule line or a banned move as it].
const RULE_TICKS = [
  ["No developer mode", /^no developer mode/i],
  ["No third-party software", /^no third[- ]party/i],
  ["No out-of-bounds", /^(no (oob|out[- ]of[- ]bounds)\b|player must stay inbounds)/i],
];
/// True when a written rule line, or a banned move (kept without its "No"), is that tick's rule.
const tickSays = (re, text, banned) => re.test(banned ? "No " + text : ruleWords(text));

/// One category's form. It does not save itself: the page's unsaved-changes bar calls collect()
/// (the category to PUT, or null with the reason under the form); onChange runs on every edit.
/// `copy`: the other categories and what each allows, for Copy from.
/// A row per setting, and only the rows that apply (T-2168): a new-game setting shows for a
/// new-game start, an overlay feature when it is not locked. A row whose setting holds a saved
/// value always shows, and a setting with no row (the difficulty picked first, a locked feature)
/// is written back as it was saved.
/// The rules are not typed (T-2811): the band under RULES is what runners read, made from the
/// settings by category.js rulesBand; the written lines no setting covers are ticks or a list.
function categoryEditor(x, data, spots, onChange, copy) {
  const c = x.category, features = data.features, spawns = data.spawns || [], ends = data.ends || [];
  const stop = e => e.stopPropagation();
  const field = (label, input, hint) => el("label", { class: "field" }, el("span", null, label), el("div", null, input, hint ? el("span", { class: "sub" }, hint) : null));
  const select = (value, options) => {
    const s = el("select", null, options.map(([v, l]) => el("option", { value: v, selected: v === value ? "" : null }, l)));
    s.value = value;
    return s;
  };
  const name = el("input", { class: "search", value: c.name, maxlength: 80 });
  const status = select(c.status, [["draft", "Draft"], ["published", "Published (offered in game)"], ["hidden", "Hidden"]]);
  // One control for the stored difficulty + creative pair (T-2810; category.js GAME_CHOICES). Left alone, the saved pair is
  // written back as it was; a pair no game can match is its own choice until another is picked.
  const game0 = gameChoice(c.difficulty, c.creative);
  const difficulty = select(game0, [...GAME_CHOICES, ...(game0 ? [] : [["", "Creative on " + c.difficultyText + " (no game matches)"]])]);
  const game = () => { const [d, cr] = (difficulty.value || "|").split("|"); return difficulty.value === game0 ? { difficulty: c.difficulty, creative: c.creative } : { difficulty: d, creative: cr }; };
  const multiplayer = select(c.multiplayer, [["any", "Either"], ["no", "Single player"], ["yes", "Multiplayer"]]);
  const start0 = c.start === "newgame" ? "newgame" : "byhand", clock0 = c.clock === "control" ? "control" : "first-input";
  const start = select(start0, [["byhand", "By hand"], ["newgame", "New game"]]);
  const clock = select(clock0, [["first-input", "On the first input"], ["control", "When the player gets control"]]);
  const requires = select(c.requires === "100-percent" ? "100-percent" : "", [["", "Nothing more"], ["100-percent", "The 100% items and the To Do List"]]);
  // What ends the run, in words (Categories.Ends); an event saved from outside this list stays, named as a split is.
  const end0 = c.end || "end-button";
  const end = select(end0, [...ends.map(e => [e.event, e.words]), ...(ends.some(e => e.event === end0) ? [] : [[end0, c.endWords || end0]])]);
  const runSpots = spots.filter(s => s.community);
  const spot = select(c.spot || "", [["", "None"], ...runSpots.map(s => [s.id, s.name])]);
  if (c.spot && !runSpots.some(s => s.id === c.spot)) spot.append(el("option", { value: c.spot, selected: "" }, c.spot + " (not a community spot now)"));
  spot.value = c.spot || "";
  const startHash = el("input", { class: "search", value: c.startHash || "", placeholder: "64 hex digits", maxlength: 64 });
  const spawn = select(c.spawn || "", [["", "None"], ...spawns.map(s => [s.marker, s.name])]);
  const anti = el("input", { type: "checkbox", checked: c.antisplice ? "" : null });
  const amber = el("input", { type: "checkbox", checked: c.amber ? "" : null });
  // The numbers a forced feature applies (a manhunt host sets them).
  const logcap = el("input", { class: "search", type: "number", min: 1, max: 99, value: c.logcap > 0 ? c.logcap : "", placeholder: "5" });
  const caps = itemCapsPicker(c.caps || []);

  // The overlay features: every one is locked in a run, and the run tool holds none of them (official runs start with the
  // run tool alone), so a locked one has no row. One a category unlocked or forced (the Manhunt draft) shows, to be seen and changed.
  const policies = {};
  const featureRows = features.map(f => {
    const now = (c.features.find(y => y.key === f.key) || {}).policy || f.def;
    const s = select(now, [["locked", POLICY_LABEL.locked], ["allowed", POLICY_LABEL.allowed], ...(f.toggle ? [["forced", POLICY_LABEL.forced]] : [])]);
    policies[f.key] = s;
    const row = field(f.label, s);
    row.hidden = now === "locked";
    return row;
  });
  const featureHead = el("h3", null, "Overlay features");

  // The written rules as they were saved; ticks, Remove and Add change these two lists.
  const ruleList = c.rules.slice(), bannedList = c.banned.slice();
  const drop = (list, test) => { for (let i = list.length - 1; i >= 0; i--) if (test(list[i])) list.splice(i, 1); };
  const noWords = l => ruleWords(l).replace(/^no\s+/i, "").toLowerCase();

  // The moves the tool detects: one answer is the rule in words and the detection.
  const moves = {}, marks = [], settles = [], saved = {};
  const moveRows = data.moves.map(m => {
    const now = saved[m.key] = c.moves.find(y => y.key === m.key) || {};
    const s = select(now.policy || "", [["", "To decide"], ["allowed", "Allowed"], ["banned", "Banned"]]);
    const name = capital(m.rule.replace(/^No /, ""));   // the rule's own words: "Bomb boosts"
    s.setAttribute("aria-label", name);
    moves[m.key] = s;
    // Allowed: a written line that bans the move goes, the answer is the rule now (Copy from settles it too).
    const settle = () => {
      if (s.value !== "allowed") return;
      drop(ruleList, l => l === now.rule);
      drop(bannedList, b => b === now.written);
    };
    s.addEventListener("change", settle);
    settles.push(settle);
    // Marked while nobody has answered; a written line that bans it is quoted until it is answered.
    const hint = el("div", { class: "why" });
    const mark = () => {
      s.classList.toggle("open", !s.value);
      const line = ruleList.includes(now.rule) ? now.rule : bannedList.includes(now.written) ? now.written : "";
      hint.textContent = s.value || !line ? "" : "The rules say \"" + ruleWords(line) + "\"" + (now.clash ? " on " + x.name.split(" - ").pop() : "") + ".";
      hint.hidden = !hint.textContent;
    };
    marks.push(mark);
    mark();
    return el("label", { class: "field", title: "Detected as: " + m.detects }, el("span", null, name), el("div", null, s, hint));
  });
  /// What a run may use, as Copy from takes it: the checks, the overlay features with their caps, the moves.
  const settings = () => ({ antisplice: anti.checked, amber: amber.checked, logcap: logcap.value.trim() ? parseInt(logcap.value, 10) : 0,
    caps: caps.list.map(k => ({ name: k.name, cap: k.cap })), features: features.map(f => ({ key: f.key, policy: policies[f.key].value })),
    moves: data.moves.map(m => ({ key: m.key, policy: moves[m.key].value })) });
  const from = select("", [["", "Pick a category"], ...copy.others.map(o => [o.id, o.name])]);
  from.addEventListener("change", () => {
    if (!from.value) return;
    const s = copy.settings(from.value);
    anti.checked = s.antisplice; amber.checked = s.amber;
    logcap.value = s.logcap > 0 ? s.logcap : "";
    caps.set(s.caps);
    for (const f of s.features) if (policies[f.key]) policies[f.key].value = f.policy;
    for (const m of s.moves) if (moves[m.key]) moves[m.key].value = m.policy;
    for (const settle of settles) settle();
    apply();
  });

  /// The category as the form says it now (Categories.View's shape, for the band and for Save).
  function current() {
    const out = {
      id: x.id, name: name.value.trim(), status: status.value, ...game(), multiplayer: multiplayer.value,
      start: start.value === "newgame" ? "newgame" : "hand", clock: clock.value, end: end.value, endWords: end.selectedOptions[0]?.textContent || "", requires: requires.value,
      defaultDifficulty: c.defaultDifficulty || "", spot: spot.value, startHash: startHash.value.trim().toLowerCase(), spawn: spawn.value, antisplice: anti.checked, amber: amber.checked, src: c.src,
      features: features.map(f => ({ key: f.key, policy: policies[f.key].value })),
      moves: data.moves.map(m => ({ key: m.key, policy: moves[m.key].value })),
    };
    // A written line about a setting that was changed here goes with the old value: the setting says it now.
    // ("Time starts ..." stays for a by-hand start, where no setting says when.)
    const moved = { start: (start.value !== start0 || clock.value !== clock0) && start.value === "newgame", end: end.value !== end0,
      difficulty: difficulty.value !== game0, players: multiplayer.value !== c.multiplayer };
    // Its place takes the setting in words, so the game's category list (it shows the saved lines) still says it.
    const said = { start: "Time starts: " + (clock.value === "control" ? "first control" : "first input") + " after the plane crash", end: "Time ends: " + out.endWords,
      difficulty: difficulty.value === "any|any" ? "Runner can choose any difficulty" : difficulty.selectedOptions[0]?.textContent || "", players: multiplayer.value === "no" ? "No Coop" : "" };
    const done = {};
    out.rules = ruleList.flatMap(l => {
      const kind = ruleKind(l);
      if (!moved[kind]) return [l];
      if (done[kind] || !said[kind]) return [];
      done[kind] = true;
      return [said[kind]];
    });
    out.banned = bannedList.slice();
    out.moveRules = data.moves.filter(m => moves[m.key].value === "banned" && !out.rules.includes(saved[m.key].rule) && !out.banned.some(b => m.stems.some(s => ("no " + b).toLowerCase().includes("no " + s.toLowerCase())))).map(m => m.rule);
    return out;
  }

  const msg = el("div", { class: "rowmsg" });
  const say = t => { msg.textContent = t; };
  function collect() {
    if (!addRule()) return null;   // a rule typed and not yet added
    const out = current();
    out.start = start.value;
    if (out.end === "end-button") out.end = "";   // the default writes no line
    if (!out.name) { say("A name, please."); return null; }
    const lc = logcap.value.trim() ? parseInt(logcap.value, 10) : 0;
    if (logcap.value.trim() && !(lc >= 1 && lc <= 99)) { say("The log cap is 1-99 (empty: 5)."); return null; }
    out.logcap = lc;
    const bad = caps.list.find(k => !(k.cap >= 1 && k.cap <= 9999));
    if (bad) { say("Item caps are 1-9999 - " + bad.name + " is not."); return null; }
    out.caps = caps.list.map(k => ({ name: k.name, cap: k.cap }));
    say("");
    return out;
  }
  // What the form says now, compared with what it opened with.
  const state = () => JSON.stringify([name.value, status.value, difficulty.value, multiplayer.value, start.value, clock.value, end.value, requires.value, spot.value, startHash.value, spawn.value,
    anti.checked, amber.checked, bannedList, more.value.trim(), logcap.value, caps.list, ruleList, features.map(f => policies[f.key].value), data.moves.map(m => moves[m.key].value)]);

  let changed = null;
  if (x.changed) {
    const a = actions(
      el("button", { class: "chip", onclick: () => { if (!leaveRefused()) act(a.say, "POST", "/categories/" + x.id + "/accept", again("categories")); } },
        x.changed.name === "(removed from speedrun.com)" ? "Hide this category" : "Accept speedrun.com's version"),
      el("button", { class: "chip", onclick: () => { if (!leaveRefused()) act(a.say, "POST", "/categories/" + x.id + "/dismiss", again("categories")); } }, "Keep ours"));
    changed = el("div", { class: "srcdiff" },
      el("h3", null, "Speedrun.com changed this category"),
      x.changed.name === "(removed from speedrun.com)" ? el("p", null, "It is no longer on speedrun.com.")
        : el("div", { class: "cols" },
          el("div", null, el("div", { class: "sub" }, "Before"), el("strong", null, x.srcName), el("pre", null, x.srcRules)),
          el("div", null, el("div", { class: "sub" }, "Now"), el("strong", null, x.changed.name), el("pre", null, x.changed.rules))),
      el("p", { class: "sub" }, "Accept takes the name and rules; a setting changed here stays."),
      a.box);
  }

  // Delete (T-0250): a second click within 4 s; the server refuses a category with runs.
  const del = actions(confirmButton("Delete category", "Click again: delete it and its versions",
    () => { if (!leaveRefused()) act(del.say, "DELETE", "/categories/" + x.id, again("categories")); }));

  // The rules: the band runners read, then what no setting says - three ticks and the other written lines.
  const band = el("div", { class: "ruleview" });
  const ticks = RULE_TICKS.map(([line, re]) => {
    const box = el("input", { type: "checkbox" });
    // On click, not change: the form's own click listener draws the ticks from the lists right after.
    box.addEventListener("click", () => {
      if (box.checked) ruleList.push(line);
      else { drop(ruleList, l => tickSays(re, l)); drop(bannedList, b => tickSays(re, b, true)); }
    });
    return { box, re, node: el("label", { class: "check" }, box, " " + line) };
  });
  const others = el("div", { class: "rulelist" });
  const more = el("input", { class: "search", placeholder: "Add a rule", "aria-label": "Add a rule", maxlength: 200 });
  /// Adds what is typed in the box. False, with why under the form, when a setting says that rule.
  function addRule() {
    const text = more.value.replace(/[\u0000-\u001f\u007f]/g, " ").trim();
    if (!text) return true;
    const kind = ruleKind(text);
    const setting = { start: start.value === "newgame" ? "Clock starts" : "", end: "Run ends when", difficulty: "Difficulty", players: "Players" }[kind];
    if (setting) { say("\"" + text + "\" is a setting: " + setting + "."); return false; }
    if (!ruleList.some(l => ruleWords(l).toLowerCase() === ruleWords(text).toLowerCase())) ruleList.push(text);
    more.value = "";
    say("");
    return true;
  }
  more.addEventListener("keydown", e => { if (e.key === "Enter") { e.preventDefault(); addRule(); } });
  const addBox = el("div", { class: "addrule" }, more, el("button", { class: "chip", type: "button", onclick: addRule }, "Add"));
  let othersKey = null;
  /// The written lines with no setting, tick or banned move of their own, each with Remove.
  function renderOthers(now) {
    const ticked = (t, banned) => RULE_TICKS.some(([, re]) => tickSays(re, t, banned));
    const byMove = (t, which) => data.moves.some(m => moves[m.key].value === "banned" && saved[m.key][which] === t);
    const row = (text, remove) => el("div", { class: "caprow" }, el("span", { class: "name" }, text),
      el("button", { class: "chip", type: "button", "aria-label": "Remove " + text, onclick: remove }, "Remove"));
    const lines = now.rules.filter(l => ruleWords(l) && !ruleCovered(l, now) && !ticked(l) && !byMove(l, "rule"));
    // A banned move is listed by its "No ..." line when it has one.
    const loose = bannedList.filter(b => !ticked(b, true) && !byMove(b, "written") && !now.rules.some(l => /^no\s+/i.test(ruleWords(l)) && noWords(l) === b.toLowerCase()));
    // Drawn again only when the list changed: a Remove button keeps its focus and its click while other fields are edited.
    const key = JSON.stringify([lines, loose]);
    if (key === othersKey) return;
    othersKey = key;
    others.replaceChildren(
      ...lines.map(l => row(ruleWords(l), () => { drop(ruleList, r => r === l); if (/^no\s+/i.test(ruleWords(l))) drop(bannedList, b => b.toLowerCase() === noWords(l)); })),
      ...loose.map(b => row("No " + b, () => drop(bannedList, y => y === b))));
  }

  const rows = {
    clock: field("Clock starts", clock),
    spawn: field("Suggested plane spawn", spawn),
    spot: field("Run spot", spot),
    hash: field("Start hash", startHash, "The spot's start state. No hash: no attempt counts."),
    requires: field("Run must also show", requires),
    logcap: field("Log cap", logcap),
    caps: field("Capped items", caps.box),
  };
  /// Shows the rows that apply to what the form says now, and draws the rules again.
  function apply() {
    const newgame = start.value === "newgame";
    rows.clock.hidden = !newgame && clock.value !== "control";
    rows.spawn.hidden = !newgame && !spawn.value;
    rows.spot.hidden = newgame && !spot.value;
    rows.hash.hidden = !spot.value && !startHash.value.trim() && !c.startHash;
    rows.requires.hidden = end.value !== "end-button-crash" && !requires.value && !c.requires;
    // A saved value keeps its row while it is retyped.
    rows.logcap.hidden = policies.logs?.value !== "forced" && !logcap.value.trim() && !(c.logcap > 0);
    rows.caps.hidden = policies.itemcaps?.value !== "forced" && !caps.list.length && !(c.caps || []).length;
    features.forEach((f, i) => { if (policies[f.key].value !== "locked") featureRows[i].hidden = false; });
    featureHead.hidden = featureRows.every(r => r.hidden) && rows.logcap.hidden && rows.caps.hidden;
    for (const m of marks) m();
    const now = current();
    for (const t of ticks) t.box.checked = now.rules.some(l => tickSays(t.re, l)) || bannedList.some(b => tickSays(t.re, b, true));
    renderOthers(now);
    band.replaceChildren(rulesBand("", now, { spawn: spawn.value ? spawn.selectedOptions[0].textContent : "", end: now.endWords }));
  }

  const node = el("div", { class: "catform cat", onclick: stop },
    changed,
    field("Name", name),
    field("Status", status),
    el("h3", null, "Game"),
    field("Difficulty", difficulty),
    field("Players", multiplayer),
    el("h3", null, "Run"),
    field("Start", start),
    rows.clock, rows.spawn, rows.spot, rows.hash,
    field("Run ends when", end),
    rows.requires,
    el("h3", null, "Checks"),
    field("Copy from", from, "Checks and moves. Not the rules."),
    el("label", { class: "check" }, anti, " On-screen codes and timing check"),
    el("label", { class: "check" }, amber, " Accept attempts checked by the video's codes alone"),
    featureHead, featureRows, rows.logcap, rows.caps,
    el("h3", null, "Moves"),
    el("p", { class: "sub" }, "Pointed out on a run's page. Never rejects a run."),
    moveRows,
    el("h3", null, "Rules, as runners read them"),
    band,
    el("div", { class: "field" }, el("span", null, "More rules"), el("div", null, ticks.map(t => t.node), others, addBox)),
    el("div", { class: "catfoot" },
      el("span", { class: "sub" }, "v" + x.version + " · saved by " + x.by + ", " + date(x.at)),
      del.box),
    msg);
  apply();
  let loaded = state();
  // The caps picker adds and removes by click / Enter, the rest by input / change.
  for (const ev of ["input", "change", "click", "keyup"]) node.addEventListener(ev, () => { apply(); onChange(); });
  // saved(): a save went through, so a retry after a later editor fails does not save it again.
  // version(): the one this form was read at; the server refuses a save over a newer one.
  return { node, dirty: () => state() !== loaded, saved: v => { loaded = state(); x.version = v; }, version: () => x.version, collect, settings, say, name: () => name.value.trim() || x.name };
}

// The game's item list (wwwroot/items.json, read from the game's database):
// loaded once, when an editor first needs it.
let itemsPromise = null;
function gameItems() {
  itemsPromise ??= fetch("/items.json").then(r => r.ok ? r.json() : Promise.reject(new Error(r.statusText))).then(j => j.items);
  return itemsPromise;
}

/// Item caps as rows (name, cap, remove) plus a search that only adds the
/// game's own item names - no free text, so a name cannot be mistyped.
/// `list` is what Save reads.
function itemCapsPicker(initial) {
  const list = initial.map(k => ({ name: k.name, cap: k.cap }));
  let items = null;
  const rows = el("div", { class: "caprows" });
  const query = el("input", { class: "search", placeholder: "Find an item to cap (e.g. rock)", "aria-label": "Find an item to cap",
    autocomplete: "off", role: "combobox", "aria-expanded": "false" });
  const hints = el("div", { class: "caphints", role: "listbox" });
  const msg = el("div", { class: "sub" });
  let shown = [], active = 0;

  const known = name => !items || items.some(i => i.name === name);
  function renderRows() {
    rows.replaceChildren(...(list.length ? list.map((k, n) => {
      const cap = el("input", { class: "search capnum", type: "number", min: 1, max: 9999, value: k.cap, "aria-label": "Cap for " + k.name,
        oninput: () => { k.cap = parseInt(cap.value, 10); } });
      return el("div", { class: "caprow" },
        el("span", { class: "name" }, k.name, known(k.name) ? null : el("span", { class: "tag bad" }, "not a game item")),
        cap,
        el("button", { class: "chip", type: "button", "aria-label": "Remove " + k.name, onclick: () => { list.splice(n, 1); renderRows(); } }, "Remove"));
    }) : [el("div", { class: "sub" }, "No item caps - the game's own apply.")]));
  }
  function add(item) {
    if (item.id === 78) { msg.textContent = "Logs have their own cap (Log cap, with Logs in the inventory forced on)."; return; }
    if (list.some(k => k.name === item.name)) { msg.textContent = item.name + " is in the list already."; return; }
    list.push({ name: item.name, cap: item.cap > 0 && item.cap < 9999 ? item.cap : 10 });
    msg.textContent = "Added " + item.name + " at " + (item.cap > 0 ? "the game's cap (" + item.cap + ")" : "10") + " - set the cap you want.";
    query.value = "";
    renderHints();
    renderRows();
    rows.lastChild?.querySelector("input")?.focus();
  }
  // Names starting with the query first, then containing it (the game's search).
  function renderHints() {
    const q = query.value.trim().toLowerCase();
    const free = items ? items.filter(i => i.id !== 78 && !list.some(k => k.name === i.name)) : [];   // not logs, not listed yet
    shown = !q ? [] : [...free.filter(i => i.name.toLowerCase().startsWith(q)),
      ...free.filter(i => !i.name.toLowerCase().startsWith(q) && i.name.toLowerCase().includes(q))].slice(0, 8);
    active = 0;
    hints.replaceChildren(...shown.map((i, n) => el("button", { type: "button", class: "caphint" + (n === active ? " on" : ""), role: "option",
      onmousedown: e => e.preventDefault(), onclick: () => add(i) }, i.name, i.cap > 0 ? el("span", { class: "sub" }, " game cap " + i.cap) : null)));
    if (q && items && !shown.length) hints.replaceChildren(el("div", { class: "sub" }, "No game item matches \"" + query.value.trim() + "\" (or it is listed already)."));
    query.setAttribute("aria-expanded", shown.length ? "true" : "false");
  }
  function move(step) {
    if (!shown.length) return;
    active = (active + step + shown.length) % shown.length;
    [...hints.children].forEach((b, n) => b.classList.toggle("on", n === active));
  }
  query.addEventListener("input", renderHints);
  query.addEventListener("keydown", e => {
    if (e.key === "ArrowDown") { e.preventDefault(); move(1); }
    else if (e.key === "ArrowUp") { e.preventDefault(); move(-1); }
    else if ((e.key === "Enter" || e.key === "Tab") && shown.length && query.value.trim()) { e.preventDefault(); add(shown[active]); }
    else if (e.key === "Escape") { query.value = ""; renderHints(); }
  });
  query.disabled = true;
  query.placeholder = "Loading the game's items…";
  gameItems().then(all => { items = all; query.disabled = false; query.placeholder = "Find an item to cap (e.g. rock)"; renderRows(); },
    e => { query.placeholder = "The item list did not load"; msg.textContent = "The game's item list did not load (" + e.message + ") - reload the page."; });
  renderRows();
  /// Another category's caps in place of these.
  function set(caps) { list.splice(0, list.length, ...caps.map(k => ({ name: k.name, cap: k.cap }))); renderRows(); }
  return { box: el("div", { class: "cappicker" }, rows, el("div", { class: "capsearch" }, query, hints), msg), list, set };
}

// --- the activity log ------------------------------------------------------------------

function activityView(log) {
  if (!log.length) return el("p", { class: "empty" }, "No admin changes yet.");
  return el("section", null,
    el("p", { class: "note" }, "Every change made on this page, newest first, by who made it."),
    el("div", { class: "tablewrap" }, el("table", { class: "admin" },
      el("thead", null, el("tr", null, el("th", null, "Admin"), el("th", null, "Change"), el("th", { class: "r" }, "Answer"), el("th", { class: "r" }, "When"))),
      el("tbody", null, log.map(l => el("tr", null,
        el("td", null, l.admin),
        el("td", { class: "name mono" }, l.action.replace(/^(\w+) \/api\/admin/, "$1 ")),
        el("td", { class: "r" + (l.status >= 400 ? " status-rejected" : "") }, l.status),
        el("td", { class: "r date" }, new Date(l.at).toLocaleString(undefined, { month: "short", day: "numeric", hour: "2-digit", minute: "2-digit" }))))))));
}

// --- admins (the owner only) ---------------------------------------------------------

function adminsView(list) {
  const name = el("input", { class: "search", placeholder: "New admin's name", "aria-label": "New admin's name", maxlength: 40 });
  const made = el("div");
  const rows = el("tbody");
  function render() {
    rows.replaceChildren(...list.map(x => {
      const a = actions(x.revoked ? null : confirmButton("Revoke", "Click again: their token stops working",
        () => act(a.say, "DELETE", "/admins/" + x.id, () => { x.revoked = true; render(); })));
      return el("tr", null,
        el("td", { class: "name" }, x.name, x.revoked ? el("span", { class: "tag bad" }, "revoked") : null, a.box),
        el("td", { class: "r date" }, date(x.created)));
    }));
    if (!list.length) rows.append(el("tr", null, el("td", { colspan: 2, class: "empty" }, "No other admins yet.")));
  }
  async function create() {
    const n = name.value.trim();
    if (!n) { made.replaceChildren(el("p", { class: "sub" }, "Type their name first.")); return; }
    made.replaceChildren(el("p", { class: "sub" }, "…"));
    try {
      const r = await fetch("/api/admin/admins", { method: "POST", headers: { "X-Admin-Token": adminToken() }, body: n });
      const j = await r.json();
      if (!r.ok) throw new Error(j.error || r.statusText);
      list.push({ id: j.id, name: j.name, created: new Date().toISOString(), revoked: false });
      name.value = "";
      render();
      const tok = el("code", { class: "token" }, j.token);
      const copy = el("button", { class: "chip", onclick: () => navigator.clipboard.writeText(j.token).then(() => { copy.textContent = "Copied"; }, () => { copy.textContent = "Select it and copy"; }) }, "Copy");
      made.replaceChildren(el("div", { class: "made" },
        el("p", null, "Token for " + j.name + " - shown this once. Send it to them privately; they sign in at /admin with it."),
        el("div", { class: "btnrow" }, tok, copy)));
    } catch (e) { made.replaceChildren(el("p", { class: "error" }, "Not made: " + e.message)); }
  }
  name.addEventListener("keydown", e => { if (e.key === "Enter") create(); });
  render();
  return el("section", null,
    el("p", { class: "note" }, "Each admin gets their own token: they can do everything on this page except manage admins, and their changes show under their name in Activity. Revoke a token to take access away."),
    el("div", { class: "signin" }, name, el("button", { class: "chip", onclick: create }, "Make a token")),
    made,
    el("div", { class: "tablewrap" }, el("table", { class: "admin" },
      el("thead", null, el("tr", null, el("th", null, "Admin"), el("th", { class: "r" }, "Added"))),
      rows)));
}

// --- the knowledge bot (the owner only) -------------------------------------------------

/// The bot reports about once a minute; silent this long = down (T-0155).
const BOT_SILENT_MS = 5 * 60 * 1000;

/// Channels the bot answers in (by name, from what it reports seeing, grouped server > category
/// in Discord's order), DMs, limits, models, thinking, the research-queue channel. A field left
/// empty = the bot's .env default. Edits are held until Save on Discord's unsaved-changes bar;
/// leaving with unsaved changes is refused (author, 2026-10-08, T-0231).
function botView(data) {
  const s = data.settings || {}, report = data.report;
  const seen = (report && report.channels) || [];
  // Stored channels, or - never saved - what the bot really answers in now (its .env ones).
  const stored = Array.isArray(s.channels);
  const answering = report && !report.allChannels ? (report.answersIn || []) : [];
  const chosen = new Set((stored ? s.channels : answering).map(String));
  const known = new Set(seen.map(c => c.id));

  const checks = [];
  const channelBox = (id, text) => {
    const box = el("input", { type: "checkbox", value: id });
    box.checked = chosen.has(id);
    checks.push(box);
    return el("label", { class: "check" }, box, " " + text);
  };
  // Server > category > channel, in the order the bot sent (Discord's sidebar order).
  const servers = new Map();
  for (const c of seen) {
    const g = c.guild || "(no server)";
    if (!servers.has(g)) servers.set(g, new Map());
    const cats = servers.get(g), cat = c.category || "";
    if (!cats.has(cat)) cats.set(cat, []);
    cats.get(cat).push(c);
  }
  const groups = [...servers].map(([guild, cats]) => el("details", { class: "chserver", open: "" },
    el("summary", null, guild),
    [...cats].map(([cat, list]) => {
      const rows = list.map(c => channelBox(c.id, "#" + c.name));
      return cat ? el("details", { class: "chcat", open: "" }, el("summary", null, cat), rows) : el("div", { class: "chcat" }, rows);
    })));
  // Saved ids the bot no longer lists stay visible, so saving does not drop them silently.
  const unknown = [...chosen].filter(id => !known.has(id));
  if (unknown.length) groups.push(el("details", { class: "chserver", open: "" }, el("summary", null, "Not listed by the bot"),
    el("div", { class: "chcat" }, unknown.map(id => channelBox(id, "(unknown channel " + id + ")")))));

  const dms = el("input", { type: "checkbox" });
  dms.checked = s.dms !== false;
  const perHour = el("input", { class: "search", type: "number", min: 1, max: 1000, placeholder: "default 15", "aria-label": "Questions per user per hour" });
  perHour.value = s.perHour || "";
  const perDay = el("input", { class: "search", type: "number", min: 1, max: 10000, placeholder: "default 60", "aria-label": "Questions per user per day" });
  perDay.value = s.perDay || "";
  const models = el("input", { class: "search", maxlength: 300, placeholder: "provider:model,provider:model (empty = .env)", "aria-label": "Model order" });
  models.value = s.models || "";
  const thinking = el("select", { "aria-label": "Thinking level" },
    ["", "low", "high"].map(v => el("option", { value: v }, v || "model default")));
  thinking.value = s.thinking || "";
  const queue = el("select", { "aria-label": "Research queue channel" },
    el("option", { value: "" }, "none (or the .env one)"),
    seen.map(c => el("option", { value: c.id }, (c.guild ? c.guild + " / " : "") + (c.category ? c.category + " / " : "") + "#" + c.name)));
  if (s.queueChannel && !known.has(s.queueChannel)) queue.append(el("option", { value: s.queueChannel }, "(unknown channel " + s.queueChannel + ")"));
  queue.value = s.queueChannel || "";

  // What the form says now; the bar shows while it differs from what was loaded.
  const ticked = () => checks.filter(b => b.checked).map(b => b.value);
  const state = () => JSON.stringify([ticked(), dms.checked, perHour.value, perDay.value, models.value.trim(), thinking.value, queue.value]);
  const loadedChannels = JSON.stringify(ticked());
  const loaded = state();

  const bar = unsavedBar("Save changes", save, () => { unsaved = null; adminPage("bot"); });
  const dirty = () => !bar.saving() && state() !== loaded;
  const refresh = () => bar.show(state() !== loaded);
  unsaved = { dirty, blocked: bar.blocked };
  async function save() {
    // With no boxes (the bot has not listed its channels) the channels stay as stored, or absent:
    // sending [] would silence the bot.
    const body = {
      channels: !checks.length ? s.channels
        : !stored && JSON.stringify(ticked()) === loadedChannels && !answering.length ? undefined   // never saved, bot answers everywhere: stay that way
        : ticked(), dms: dms.checked,
      perHour: perHour.value ? Number(perHour.value) : null, perDay: perDay.value ? Number(perDay.value) : null,
      models: models.value.trim(), thinking: thinking.value, queueChannel: queue.value,
    };
    bar.busy(true);
    bar.say("Saving…");
    try {
      const r = await adminCall("PUT", "/bot", JSON.stringify(body));
      bar.say("Saved as revision " + r.rev + ". The bot applies it within a minute.");
      setTimeout(() => { if (unsaved && unsaved.dirty === dirty) { unsaved = null; adminPage("bot"); } }, 1500);
    } catch (e) {
      bar.busy(false);
      bar.say("Not saved: " + e.message);
    }
  }

  const field = (label, input, hint) => el("label", { class: "field" }, el("span", null, label), input, hint ? el("span", { class: "sub" }, hint) : null);

  // The bot reports every minute while it is up: a report older than BOT_SILENT_MS means it is not (T-0155).
  const stale = !!report && !(Date.now() - new Date(report.at).getTime() <= BOT_SILENT_MS);
  let status;
  if (!data.botToken) status = "The site has no FOREST_BOT_TOKEN, so the bot cannot read these settings (set it in /opt/forest-site/.env and the bot's .env, then restart both).";
  else if (!report) status = "The bot has not reported yet.";
  else {
    const hhmm = t => t ? new Date(t).toLocaleTimeString(undefined, { hour: "2-digit", minute: "2-digit" }) : null;
    const runs = "bot " + (report.version || "?");
    const today = new Date(report.at).toDateString() === new Date().toDateString();
    if (stale) status = "Bot silent since " + (today ? "" : date(report.at) + " ") + (hhmm(report.at) || "(time unknown)") +
      " - its last report: " + runs + ", rev " + report.rev + (report.rev === data.rev ? "" : " (saved rev " + data.rev + ")") + ". Saved changes apply once it is back.";
    else if (data.rev === 0 && report.rev === 0) status = "No settings saved yet - the bot runs its .env values (" + runs + ", last reported " + date(report.at) + ").";
    else if (report.rev === data.rev) status = "Applied " + (hhmm(report.appliedAt) || "(time unknown)") + ", " + runs + " - saved rev " + data.rev + " is running.";
    else status = "Saved rev " + data.rev + ", bot runs rev " + report.rev + " (" + (report.appliedAt ? "applied " + hhmm(report.appliedAt) + ", " : "") + runs + ", last reported " + date(report.at) + ") - not applied yet.";
  }

  const form = el("div", { class: "catform", oninput: refresh, onchange: refresh },
    el("h3", null, "Channels it answers in"),
    groups.length ? el("div", { class: "chgroups" }, groups) : el("p", { class: "sub" }, "The bot has not listed its channels yet."),
    el("p", { class: "sub" }, "Once saved, the ticked channels are the whole list: none ticked = the bot answers in no channel (direct messages follow the setting below). Before the first save the bot uses its .env channels (ticked here when it has reported them; with none, it answers in every channel until you tick some). The bot lists a new channel within a minute - reload this tab to see it."),
    el("label", { class: "check" }, dms, " Answer direct messages"),
    field("Questions per user per hour", perHour),
    field("Questions per user per day", perDay),
    field("Model order", models, "First is preferred; the next answers when it fails."),
    field("Thinking level", thinking),
    field("Research-queue channel", queue));

  return el("section", { class: "hasbar" },
    el("p", { class: "note" }, "The knowledge bot's settings. It reads them about once a minute, no restart. Secrets (the Discord token, model keys) stay in the bot's .env and never pass through here. " +
      "A field left empty uses the bot's .env value."),
    el("p", { class: report && report.rev === data.rev && !stale ? "sub" : "error" }, status),
    form,
    bar.box);
}

// --- Discord PB posts (the owner only) -------------------------------------------------

/// A webhook URL field: a password field with Show (the URL is a secret).
function webhookField(value, label) {
  const input = el("input", { class: "search", type: "password", maxlength: 300, autocomplete: "off", spellcheck: "false",
    placeholder: "https://discord.com/api/webhooks/...", "aria-label": label });
  input.value = value || "";
  const show = el("button", { class: "chip", type: "button" }, "Show");
  show.addEventListener("click", () => {
    const hidden = input.type === "password";
    input.type = hidden ? "text" : "password";
    show.textContent = hidden ? "Hide" : "Show";
  });
  return { input, box: el("div", { class: "signin" }, input, show) };
}

/// Where each kind of spot's PBs go (T-0294): community spots and run spots each their own
/// webhook, empty = the server's FOREST_DISCORD_WEBHOOK; runners' own spots (T-0232) on / off,
/// into the community spots' channel or their own. The URLs are secrets: password fields, sent
/// only to the owner. Held until Save on the unsaved-changes bar, like the Bot tab.
function pbPostsView(data) {
  const s = data.settings || {};
  const community = webhookField(s.communityWebhook, "Webhook URL for community spots");
  const runSpots = webhookField(s.runSpotsWebhook, "Webhook URL for run spots");
  const communityHint = el("p", { class: "sub" }), runSpotsHint = el("p", { class: "sub" });
  const on = el("input", { type: "checkbox" });
  on.checked = !!s.runnerSpots;
  const radio = (value, text) => {
    const r = el("input", { type: "radio", name: "pbchannel", value });
    r.checked = (s.channel || "same") === value;
    return { r, label: el("label", { class: "check" }, r, " " + text) };
  };
  const same = radio("same", "The same channel as community spot PBs");
  const own = radio("own", "Their own channel");
  const hook = webhookField(s.webhook, "Webhook URL for runners' spots");
  const hint = el("p", { class: "sub" });

  const channel = () => own.r.checked ? "own" : "same";
  const state = () => JSON.stringify([community.input.value.trim(), runSpots.input.value.trim(), on.checked, channel(), hook.input.value.trim()]);
  const loaded = state();

  const bar = unsavedBar("Save changes", save, () => { unsaved = null; adminPage("pbposts"); });
  const dirty = () => !bar.saving() && state() !== loaded;
  // A kind's line: its own webhook, the server's, or nothing.
  function kindHint(p, url) {
    p.className = url || data.official ? "sub" : "error";
    p.textContent = url ? "Posted to this webhook's channel."
      : data.official ? "Empty: posted to the channel of FOREST_DISCORD_WEBHOOK (set on the server)."
      : "Off: no webhook here and none on the server (FOREST_DISCORD_WEBHOOK).";
  }
  // What the choice does, under it; the channel fields only count while the posts are on.
  function refresh() {
    kindHint(communityHint, community.input.value.trim());
    kindHint(runSpotsHint, runSpots.input.value.trim());
    same.r.disabled = own.r.disabled = !on.checked;
    hook.input.disabled = !on.checked || channel() !== "own";
    hint.className = "sub";
    if (!on.checked) hint.textContent = "Off: a PB on a runner's own spot is not posted.";
    else if (channel() === "same") {
      const shared = community.input.value.trim() || data.official;
      hint.textContent = shared ? "Posted in the community spots' channel. They have their own limit (30 an hour), so they never crowd out community and run spot PBs."
        : "Nothing is posted: community spots have no channel to share (no webhook above, none on the server).";
      if (!shared) hint.className = "error";
    } else hint.textContent = hook.input.value.trim() ? "Posted to that webhook's channel."
      : "Paste the channel's webhook URL (Discord: Edit Channel > Integrations > Webhooks > Copy Webhook URL).";
    bar.show(state() !== loaded);
  }
  unsaved = { dirty, blocked: bar.blocked };
  async function save() {
    bar.busy(true);
    bar.say("Saving…");
    try {
      await adminCall("PUT", "/pbposts", JSON.stringify({ communityWebhook: community.input.value.trim(), runSpotsWebhook: runSpots.input.value.trim(),
        runnerSpots: on.checked, channel: channel(), webhook: hook.input.value.trim() }));
      bar.say("Saved. The next PB uses it.");
      setTimeout(() => { if (unsaved && unsaved.dirty === dirty) { unsaved = null; adminPage("pbposts"); } }, 1500);
    } catch (e) {
      bar.busy(false);
      bar.say("Not saved: " + e.message);
    }
  }

  const form = el("div", { class: "catform", oninput: refresh, onchange: refresh },
    el("h3", null, "Community spots"),
    el("label", { class: "field" }, el("span", null, "Webhook URL"), community.box),
    communityHint,
    el("h3", null, "Run spots"),
    el("p", { class: "sub" }, "Spots whose runs are a published run category."),
    el("label", { class: "field" }, el("span", null, "Webhook URL"), runSpots.box),
    runSpotsHint,
    el("h3", null, "Runners' spots"),
    el("label", { class: "check" }, on, " Post PBs on runners' spots"),
    same.label,
    own.label,
    el("label", { class: "field" }, el("span", null, "Webhook URL for their own channel"), hook.box),
    hint);
  refresh();

  return el("section", { class: "hasbar" },
    el("p", { class: "note" }, "Discord posts when an uploaded run is a runner's new PB. A runner's spot is any spot that is not a community or run spot - anyone can make one, so each runner still posts at most 5 an hour. " +
      "The webhook URLs stay on the server and in this page only."),
    form,
    bar.box);
}

/// The runners' automatic problem reports (T-0549): on / off and the webhook of the Discord channel
/// they go to. The URL never comes back to this page (only "set" and its last 4 characters), so an
/// empty box keeps the saved one. Held until Save on the unsaved-changes bar, like the PB posts tab.
function problemsView(data) {
  const st = data.status || {};
  const hook = webhookField("", "Webhook URL for problem reports");
  hook.input.placeholder = st.set ? "Set (" + st.hint + ") - paste a new URL to replace it" : "https://discord.com/api/webhooks/...";
  const on = el("input", { type: "checkbox" });
  on.checked = !!st.set;
  const hint = el("p", { class: "sub" });
  const state = () => JSON.stringify([on.checked, hook.input.value.trim()]);
  const loaded = state();
  const bar = unsavedBar("Save changes", save, () => { unsaved = null; adminPage("problems"); });
  const dirty = () => !bar.saving() && state() !== loaded;
  function refresh() {
    const url = hook.input.value.trim();
    hook.input.disabled = !on.checked;
    hint.className = on.checked && !st.set && !url ? "error" : "sub";
    hint.textContent = !on.checked ? "Off: reports stay on the runners' computers."
      : url ? "Reports go to this webhook's channel." : st.set ? "Reports go to the saved webhook's channel."
      : "Paste the channel's webhook URL.";
    bar.show(state() !== loaded);
  }
  unsaved = { dirty, blocked: bar.blocked };
  async function save() {
    const url = hook.input.value.trim();
    if (on.checked && !st.set && !url) { bar.say("Paste a webhook URL first."); return; }
    bar.busy(true);
    bar.say("Saving…");
    try {
      if (!on.checked) await adminCall("PUT", "/problems", JSON.stringify({ webhook: "" }));
      else if (url) await adminCall("PUT", "/problems", JSON.stringify({ webhook: url }));
      bar.say("Saved.");
      setTimeout(() => { if (unsaved && unsaved.dirty === dirty) { unsaved = null; adminPage("problems"); } }, 1000);
    } catch (e) {
      bar.busy(false);
      bar.say("Not saved: " + e.message);
    }
  }
  const rows = (data.installs || []).map(i => el("tr", null,
    el("td", { class: "name mono" }, i.install), el("td", { class: "r" }, i.reports), el("td", { class: "r" }, i.problems),
    el("td", { class: "r date col-date" }, date(i.last))));
  refresh();
  return el("section", { class: "hasbar" },
    el("p", { class: "note" }, "Problem reports from runners who agreed are posted to this Discord channel; the site keeps only the counts."),
    el("div", { class: "catform", oninput: refresh, onchange: refresh },
      el("label", { class: "check" }, on, " Post problem reports"),
      el("label", { class: "field" }, el("span", null, "Webhook URL"), hook.box),
      hint),
    rows.length ? el("div", { class: "tablewrap" }, el("table", { class: "admin" },
      el("thead", null, el("tr", null, el("th", null, "Install"), el("th", { class: "r" }, "Reports"), el("th", { class: "r" }, "Problems seen"), el("th", { class: "r col-date" }, "Last"))),
      el("tbody", null, rows))) : el("p", { class: "empty" }, "No report has come in yet."),
    bar.box);
}

// --- runners -------------------------------------------------------------------------

function runnersView(list) {
  if (!list.length) return el("p", { class: "empty" }, "No runners registered yet.");
  const rows = el("tbody");
  // Entries with the same name, the only ones offered for a join.
  const twins = r => !r.name || r.banned ? [] : list.filter(t => t !== r && !t.banned && t.name.toLowerCase() === r.name.toLowerCase());
  function render() {
    rows.replaceChildren(...list.map(r => {
      const a = actions(
        el("button", { class: "chip", onclick: () => act(a.say, "POST", "/runners/" + r.id + (r.banned ? "/unban" : "/ban"), () => { r.banned = !r.banned; render(); }) }, r.banned ? "Unban" : "Ban"),
        r.hasToken ? confirmButton("Reset token", "Click again: they re-register on their next upload",
          () => act(a.say, "POST", "/runners/" + r.id + "/reset-token", () => { r.hasToken = false; render(); })) : null,
        // The same person registered again after losing their token: this entry's runs go to the picked one (T-1059).
        ...twins(r).map(t => confirmButton("Join into " + t.id, "Click again: " + r.runs + " run(s) move, this entry goes for good",
          () => act(a.say, "POST", "/runners/" + r.id + "/merge/" + t.id, () => { t.runs += r.runs; list.splice(list.indexOf(r), 1); render(); }))));
      return el("tr", null,
        el("td", { class: "name" }, r.name || "(no name)", el("span", { class: "tag mono" }, r.id),
          r.banned ? el("span", { class: "tag bad" }, "banned") : null, r.hasToken ? null : el("span", { class: "tag" }, "token reset"), a.box),
        el("td", { class: "r" }, r.runs),
        el("td", { class: "r date col-date" }, r.lastUpload ? date(r.lastUpload) : "-"),
        el("td", { class: "r date col-date" }, date(r.created)));
    }));
  }
  render();
  return el("section", null, el("div", { class: "tablewrap" }, el("table", { class: "admin" },
    el("thead", null, el("tr", null, el("th", null, "Runner"), el("th", { class: "r" }, "Runs"), el("th", { class: "r col-date" }, "Last run"), el("th", { class: "r col-date" }, "Joined"))),
    rows)));
}

// --- performance (T-0953) ------------------------------------------------------------
// What runners' runs and attempts report about frame times, across runners and
// machines. Read-only; the plugin version filter reloads the tab.

function perfQuery() {
  const v = new URLSearchParams(location.search).get("plugin");
  return v ? "?plugin=" + encodeURIComponent(v) : "";
}

function perfTable(head, rows, empty) {
  if (!rows.length) return el("p", { class: "empty" }, empty);
  return el("div", { class: "tablewrap" }, el("table", { class: "admin perf" },
    el("thead", null, el("tr", null, head.map(([label, num]) => el("th", { class: num ? "r" : null }, label)))),
    el("tbody", null, rows.map(r => el("tr", null, r.map((v, i) => el("td", { class: head[i][1] ? "r" : i === 0 ? "name" : null }, String(v))))))));
}

function perfView(d) {
  // One decimal everywhere, so 28.3% sits beside 10.0%.
  const ms = v => v.toFixed(1) + " ms";
  const pick = el("select", { class: "search", "aria-label": "Plugin version" },
    el("option", { value: "" }, "All plugin versions"),
    d.versions.map(v => el("option", { value: v }, v || "(unknown)")));
  pick.value = d.plugin || "";
  pick.addEventListener("change", () => { history.pushState(null, "", "/admin/perf" + (pick.value ? "?plugin=" + encodeURIComponent(pick.value) : "")); adminPage("perf"); });
  const hitchHead = [["Count", 1], ["Runners", 1], ["Median", 1], ["Worst", 1]];
  // The answer (Mostly, Biggest share) comes right after the name, so a phone shows it.
  const burstHead = [["Mostly"], ["Span", 1], ["Hitch time", 1], ["Bursts", 1], ["Runners", 1], ["Hitches each", 1], ["Worst frame", 1]];
  const mostly = p => ({ wait: "GPU wait", physics: "physics", scripts: "scripts", render: "rendering" })[p] || "-";
  const burstRow = c => [mostly(c.mostly), c.medianSpanMs.toFixed(1) + " / " + ms(c.worstSpanMs), ms(c.totalMs), c.bursts, c.runners, c.medianCount, ms(c.worstMs)];
  // The report's tags (Data/PerfSummary) in words.
  const words = { "scene-load": "scene load", "scene-unload": "scene unload", gc: "GC", "forced-gc": "forced GC", "unload-assets": "unload assets",
    newgame: "new game", saveload: "save load", "(none seen)": "none seen" };
  const word = k => words[k] || k;
  const pct = v => v.toFixed(1) + "%";
  const phaseHead = what => [[what], ["Biggest share"], ["Runners", 1], ["Frames", 1], ["Scripts", 1], ["Physics", 1], ["Rendering", 1], ["GPU wait", 1], ["Physics-step frames", 1]];
  const phaseRow = a => [a.key, a.label || "-", a.runners, a.frames, pct(a.scriptsPct), pct(a.physicsPct), pct(a.renderPct), pct(a.waitPct), pct(a.stepPct)];
  const phases = d.phases || { byArea: [], byCpu: [], byGpu: [] };
  const crossing = k => k === "cave" || k === "endgame";
  const loadRow = c => [word(c.kind), c.count, c.runners, ms(c.medianMs), ms(c.worstMs)];
  return el("section", null,
    el("p", { class: "note" }, d.summaries + " summaries from " + d.runners + " runners. Hitch = a frame well over the runner's recent median; a burst = hitches under " + (d.burstGapMs / 1000) + " s apart."),
    el("div", { class: "btnrow" }, pick),
    d.overflow && d.overflow.hitches > 0 ? el("p", { class: "note" }, d.overflow.hitches + " hitches past the cap, not placed (" + d.overflow.summaries + " summaries, " + ms(d.overflow.totalMs) + " in all, worst " + ms(d.overflow.worstMs) + "). Not in the tables below.") : null,
    el("h2", null, "Where the frame time goes"),
    el("p", { class: "note" }, "Share of the main thread's frame time, from " + phases.summaries + " summaries that carry it (older plugins send none)." + (phases.capped ? " " + phases.capped + " more ran with vsync or an fps cap: most of their wait at present is idle time to the cap, so they are left out of the labels and shares here." : "") + " CPU side: scripts, physics (on a frame with a physics step: physics, FixedUpdates and the game scripts that run before ours). Graphics side: rendering (culling and draw calls) and GPU wait. Unity 5.6 cannot time the GPU directly, so GPU time is inferred from how long the main thread waits at present for the GPU or the render thread. Physics-step frames: the share of frames that ran a physics step."),
    phases.all ? el("p", { class: "note" }, "All together: " + phases.all.label + " (scripts " + pct(phases.all.scriptsPct) + ", physics " + pct(phases.all.physicsPct) + ", rendering " + pct(phases.all.renderPct) + ", GPU wait " + pct(phases.all.waitPct) + "; " + ms(phases.all.msPerFrame) + " a frame).") : null,
    el("h3", null, "By area"),
    perfTable(phaseHead("Area"), phases.byArea.map(phaseRow), "No phase data yet."),
    el("h3", null, "By CPU"),
    perfTable(phaseHead("CPU"), phases.byCpu.map(phaseRow), "No phase data yet."),
    el("h3", null, "By GPU"),
    perfTable(phaseHead("GPU"), phases.byGpu.map(phaseRow), "No phase data yet."),
    el("h2", null, "Stutter bursts by cause"),
    el("p", { class: "note" }, "Longest burst first. Span: median / longest. Mostly: the part of the frame most of the hitches spent their time in (physics includes early scripts)."),
    perfTable([["Cause"]].concat(burstHead), d.burstsByCause.map(c => [word(c.cause)].concat(burstRow(c))), "No hitches yet."),
    el("h2", null, "Stutter bursts by place"),
    el("p", { class: "note" }, "A place is a " + d.cellMetres + " m cell (its centre), where the burst starts."),
    perfTable([["Area · x, z"]].concat(burstHead), d.burstsByPlace.map(c => [c.place.area + " · " + c.place.x + ", " + c.place.z].concat(burstRow(c))), "No hitches yet."),
    el("h2", null, "Loads"),
    el("p", { class: "note" }, "New game, restart and save load: the time the game's load flag was up."),
    perfTable([["Kind"]].concat(hitchHead), d.loads.filter(c => !crossing(c.kind)).map(loadRow), "No loads yet."),
    el("h2", null, "Cave and endgame crossings"),
    el("p", { class: "note" }, "Not a load screen: from the area change until frames settle back near the runner's median (streaming disturbance)."),
    perfTable([["Kind"]].concat(hitchHead), d.loads.filter(c => crossing(c.kind)).map(loadRow), "No crossings yet."),
    el("h2", null, "Frame rate by area"),
    perfTable([["Area"], ["Runners", 1], ["Frames", 1], ["fps", 1], ["p50", 1], ["p99", 1], ["Worst", 1], ["Hitches", 1]],
      d.fpsByArea.map(a => [a.key, a.runners, a.frames, a.fps, ms(a.p50), ms(a.p99), ms(a.worstMs), a.hitches]), "No frame data yet."),
    el("h2", null, "Frame rate by CPU"),
    perfTable([["CPU"], ["Runners", 1], ["Frames", 1], ["fps", 1], ["p50", 1], ["p99", 1], ["Worst", 1], ["Hitches", 1]],
      d.fpsByCpu.map(a => [a.key, a.runners, a.frames, a.fps, ms(a.p50), ms(a.p99), ms(a.worstMs), a.hitches]), "No frame data yet."));
}
