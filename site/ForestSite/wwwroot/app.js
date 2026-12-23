// forest.deter.cloud: the parts every page uses - helpers, the router, the
// header, not found. Each page is its own file and registers itself:
//   pages.<first path part> = { tab, wide, old, deep, open(parts) }
//     tab   the header tab that is lit: "runs" / "practice" / "compare" / "install"
//     wide  the page holds a map or videos (1560 px wide in place of 1080)
//     old   not redesigned yet (T-0961): drawn with old.css, not style.css
//     open  draws it; parts = the path's parts, parts[0] the page's own name
// Paths: / (home.js), /practice, /spot/<id>[/<route>], /category/<id>,
// /attempt/<id>, /compare, /install, /signin (account.js: signed in, it is the
// account page), /admin[/<tab>]; the server answers each with index.html, and
// links move by history.pushState. The replay bar is replay.js.
// Old hash links (#/spot/<id>, plugins before v0.24.158) are rewritten.
"use strict";

const view = document.getElementById("view");
const pages = Object.create(null);

// --- helpers --------------------------------------------------------------------

function el(tag, attrs, ...kids) {
  const e = document.createElement(tag);
  for (const k in attrs || {}) {
    if (k === "class") e.className = attrs[k];
    // Through the CSSOM: a style="" attribute is blocked by the CSP.
    else if (k === "style") { if (attrs[k]) e.style.cssText = attrs[k]; }
    else if (k.startsWith("on")) e.addEventListener(k.slice(2), attrs[k]);
    else if (attrs[k] !== null && attrs[k] !== undefined && attrs[k] !== false) e.setAttribute(k, attrs[k]);
  }
  for (const k of kids.flat()) if (k !== null && k !== undefined) e.append(k.nodeType ? k : String(k));
  return e;
}

/// A refused answer as an Error: the site's own words, and .status. Without words (the rate
/// limiter; HTTP/2 sends no status text) the number, so a refusal is never an empty message.
async function apiError(r) {
  return Object.assign(new Error((await r.json().catch(() => ({}))).error || r.statusText || "error " + r.status), { status: r.status });
}
/// GET /api<path> for the page being drawn. The reader left for another page
/// meanwhile: it never answers, so the old page does not draw over the new one.
async function api(path, init) {
  const asked = visit, left = () => asked !== visit, never = () => new Promise(() => {});
  try {
    const r = await fetch("/api" + path, init);
    if (!r.ok) throw await apiError(r);
    const j = await r.json();
    return left() ? never() : j;
  } catch (e) { if (left()) return never(); throw e; }
}
/// A write; the answer's JSON, or throws the site's own words.
async function send(method, path, body) {
  const r = await fetch("/api" + path, body === undefined ? { method }
    : { method, headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
  if (!r.ok) throw await apiError(r);
  return r.json();
}

/// Data/SplitTable.Time: "12.345", "1:02.345", "1:02:03.456"; "-" unknown.
/// Three decimals everywhere on the site (author, 2026-09-27).
function time(t, decimals = 3) {
  if (t === null || t === undefined || !isFinite(t)) return "-";
  const neg = t < 0; t = Math.abs(t);
  const scale = 10 ** decimals, u = Math.round(t * scale);
  const whole = Math.floor(u / scale), frac = u % scale;
  const h = Math.floor(whole / 3600), m = Math.floor(whole / 60) % 60, s = whole % 60;
  let text = h > 0 ? h + ":" + String(m).padStart(2, "0") + ":" + String(s).padStart(2, "0")
           : m > 0 ? m + ":" + String(s).padStart(2, "0") : String(s);
  if (decimals > 0) text += "." + String(frac).padStart(decimals, "0");
  return (neg ? "-" : "") + text;
}
function delta(d) { return d === null || !isFinite(d) ? "" : (d < 0 ? "-" : "+") + time(Math.abs(d)); }
/// A run's or a split's time as the redesigned pages write it, minutes always
/// there so a column's times line up: "0:41.208"; "" unknown.
function runTime(t) {
  if (t === null || t === undefined || !isFinite(t)) return "";
  const text = time(Math.max(0, t));
  return text.includes(":") ? text : "0:" + text.padStart(6, "0");
}

function num(x) { return x === null || x === undefined ? NaN : x; }
function segAt(cum, i) { return num(cum[i]) - (i === 0 ? 0 : num(cum[i - 1])); }
/// "27 Sep" this year, "27 Sep 2025" before. A day with no time
/// (speedrun.com's) is that day wherever the reader is.
function date(iso) {
  const d = new Date(/^\d{4}-\d\d-\d\d$/.test(iso) ? iso + "T00:00" : iso);
  if (isNaN(d)) return "";
  const opts = { month: "short", day: "numeric" };
  if (d.getFullYear() !== new Date().getFullYear()) opts.year = "numeric";
  return d.toLocaleDateString(undefined, opts);
}

/// The browser tab: "Any% · Forest Overlay".
function pageTitle(name) { document.title = (name ? name + " · " : "") + "Forest Overlay"; }

/// replaceChildren without the nulls (it would print them).
function show(...kids) { view.replaceChildren(...kids.flat().filter(k => k !== null && k !== undefined)); }
function loading() { view.replaceChildren(el("div", { class: "loading" }, "Loading")); }
/// name: what the page is called while it has nothing of its own to show.
function failed(e, name) {
  const y = backTo;
  pageTitle(name);
  show(el("div", { class: "headrow" }, el("h1", null, name)), el("p", { class: "error" }, "Could not load: " + e.message),
    el("div", { class: "acts big" }, el("button", { class: "act", type: "button", onclick: () => route(y) }, "Try again")));
}

/// A band with facts under it: rows of [name, value], each text, a node or a list of them.
function band(name, rows, cls) {
  return el("div", { class: "rules pg" + (cls ? " " + cls : "") }, el("div", { class: "bhead" }, name),
    el("dl", null, rows.map(([k, v]) => [el("dt", null, k), el("dd", null, v)]).flat()));
}
/// Where something is in the game, as it reads on screen: path("!F2", "Settings", "General"); "!" = a key.
function path(...parts) {
  return el("span", { class: "path" }, parts.map((p, i) => [i ? el("i", { "aria-hidden": "true" }) : null,
    p[0] === "!" ? el("kbd", null, p.slice(1)) : el("span", null, p)]).flat());
}

// --- router -------------------------------------------------------------------------

let visit = 0;   // one per page opened: api() drops the answers of a page the reader left
let cleanup = null;
/// A page with unsaved changes (the admin Bot and Categories tabs) sets this to { dirty(), blocked() }: while
/// dirty() is true, leaving by a link or Back is refused and blocked() shows the page's own
/// warning (Discord's unsaved-changes bar); closing or reloading the tab asks the browser.
let unsaved = null;
let shownPath = location.pathname;
/// y: how far down the page was when the reader left it (Back, Forward, reload).
function route(y) {
  visit++;
  clearTimeout(keepAt); backTo = y || 0;
  if (cleanup) { cleanup(); cleanup = null; }
  unsaved = null;
  if (location.hash.startsWith("#/")) history.replaceState(null, "", location.hash.slice(1));
  if (/^\/about\/?$/.test(location.pathname)) history.replaceState(null, "", "/install");   // its old name
  shownPath = location.pathname;
  window.scrollTo(0, 0);
  let parts;
  try { parts = location.pathname.replace(/^\/+|\/+$/g, "").split("/").map(decodeURIComponent); }
  catch (e) { return notFound(); }   // a broken %-escape
  const page = pages[parts[0]];
  if (!page || parts.length > (page.deep || 1)) return notFound();   // deep: how many path parts it takes (the server's MapPage)
  frame(page);
  return page.open(parts);
}
/// The frame round a page: the lit tab, its width, the old or the new look.
function frame({ tab = "", wide = false, old = false }) {
  document.querySelectorAll(".tabs a").forEach(a => {
    const on = a.dataset.tab === tab;
    a.classList.toggle("sel", on);
    if (on) a.setAttribute("aria-current", "page"); else a.removeAttribute("aria-current");
  });
  document.body.classList.toggle("wide", wide);
  view.className = old ? "page old" : "page";
}
function leaveRefused() {
  if (!unsaved || !unsaved.dirty()) return false;
  unsaved.blocked();
  return true;
}
window.addEventListener("beforeunload", e => { if (unsaved && unsaved.dirty()) { e.preventDefault(); e.returnValue = ""; } });

// Back returns to the place in a list the reader left. The browser cannot do it by
// itself: the rows arrive after the page is opened, so the place is kept with the
// address and gone to as soon as the page is long enough.
history.scrollRestoration = "manual";
let backTo = 0, keepAt = 0;
function keepPlace() { if (!document.body.classList.contains("fs")) history.replaceState({ ...history.state, y: Math.round(scrollY) }, ""); }
window.addEventListener("scroll", () => {
  if (backTo) return;
  clearTimeout(keepAt);
  keepAt = setTimeout(keepPlace, 150);
}, { passive: true });
function toPlace() {
  if (!backTo || view.querySelector(".loading")) return;
  window.scrollTo(0, backTo);   // a page shorter than it was: its end, until more rows come
  if (document.documentElement.scrollHeight - innerHeight >= backTo - 1) backTo = 0;
}
new ResizeObserver(toPlace).observe(view);
new MutationObserver(toPlace).observe(view, { childList: true });   // a page as high as the one before it
for (const own of ["wheel", "touchstart", "keydown", "pointerdown"]) window.addEventListener(own, () => { backTo = 0; }, { passive: true });

function onHistory() {
  if (leaveRefused()) { history.pushState(null, "", shownPath); return; }
  route(history.state && history.state.y);
}
window.addEventListener("popstate", onHistory);   // a typed #... fires it too: with hashchange beside it the page would open twice

// Same-site page links stay in the page: no reload, the address changes.
document.addEventListener("click", e => {
  if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
  const a = e.target.closest("a[href^='/']");
  if (!a || a.hasAttribute("download") || a.target || a.getAttribute("href").startsWith("/api/")) return;
  e.preventDefault();
  if (leaveRefused()) return;
  if (a.dataset.tab === "compare" && location.pathname === "/compare") return window.scrollTo(0, 0);   // it is open, whatever its address holds
  if (a.getAttribute("href") !== location.pathname + location.search) { if (!backTo) keepPlace(); history.pushState(null, "", a.getAttribute("href")); }
  route();
});

/// Nothing at this address. The site answers the same for a missing and a
/// private run, so one page says both; signed out, the next step is to sign in.
async function notFound() {
  const asked = visit;
  frame({});
  pageTitle("Not found");
  const who = me || await loadMe();
  if (asked !== visit) return;
  show(el("div", { class: "headrow" }, el("h1", null, "Not found")),
    el("p", { class: "lead" }, "Nothing at this address."),
    who.runner ? null : [el("p", { class: "lead l2" }, "To view a private run, sign in."),
      el("div", { class: "acts big" }, el("a", { class: "act", href: "/signin" }, "Sign in"))]);
}

// --- who is signed in (the page itself: account.js) --------------------------------------

let me = null;   // /api/me's answer: { runner, name, canLink, src, keyPage }; runner null = not signed in
let meAsked = null;   // the newest ask: an older one waits for its answer (a sign-in must not be undone by a slower /api/me)
function loadMe() {
  const ask = (async () => {
    let got = null;
    try { const r = await fetch("/api/me"); if (r.ok) got = await r.json(); } catch (e) { /* as signed out */ }
    if (ask !== meAsked) return meAsked;
    me = got || { runner: null };
    showMe();
    return me;
  })();
  return meAsked = ask;
}
/// The runner's name on the site: speedrun.com's once linked, else the game's (their Steam name).
function myName() { return (me.src && me.src.name) || me.name || "Signed in"; }
function showMe() {
  const a = document.querySelector(".acct");
  a.hidden = false;
  a.classList.toggle("name", !!me.runner);
  a.textContent = me.runner ? myName() : "Sign in";
  a.title = me.runner ? "Account" : "";
}

// Every page's script has run by now, whatever its place in index.html.
document.addEventListener("DOMContentLoaded", () => { route(history.state && history.state.y); if (!meAsked) loadMe(); });
