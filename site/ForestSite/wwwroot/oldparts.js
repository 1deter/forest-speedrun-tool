// Parts only the pages not redesigned yet use (T-0961 stage 2): the lists'
// folded groups (home.js, practice.js) and the map's controls (spot.js,
// attempt.js). A redesigned page uses none of it, so this file goes with the
// last of them.
"use strict";

// --- folded groups -------------------------------------------------------------------

/// The spot list's folded groups, kept in this browser only.
const FOLDED_KEY = "forest.folded";
function readFolded() {
  try {
    const v = JSON.parse(localStorage.getItem(FOLDED_KEY) || "{}");
    return v && typeof v === "object" && !Array.isArray(v) ? v : {};
  } catch (e) { return {}; }
}
function writeFolded(v) { try { localStorage.setItem(FOLDED_KEY, JSON.stringify(v)); } catch (e) { /* not kept: fine */ } }

function foldHeading(tag, title, count, open, foldable, toggle) {
  return el(tag, { class: "fold" }, el("button", {
    type: "button", "aria-expanded": String(open), disabled: !foldable,
    title: foldable ? (open ? "Hide" : "Show") + " " + title : null, onclick: toggle,
  }, el("span", { class: "caret", "aria-hidden": "true" }, open ? "▾" : "▸"), title, el("span", { class: "count" }, String(count))));
}

// --- the map's controls ----------------------------------------------------------------

/// The map's background: Photo (the aerial capture), Ground (the same with
/// the trees removed) or Relief, and Water: the sea on or off (the photo
/// layers' "-dry" twins, captured with the game's ocean hidden). Shown only
/// when aerial tiles are uploaded; the choice is remembered in this
/// browser. onChange: the 3D view follows.
function mapLayers(map, onChange) {
  const KEY = "forest.mapLayer", WATER = "forest.mapWater";
  let saved = null, water = true, meta = null;
  try { saved = localStorage.getItem(KEY); water = localStorage.getItem(WATER) !== "off"; } catch (e) { /* private window: the default */ }
  let base = saved || "canopy";
  map.layer = base;
  const buttons = [["canopy", "Photo"], ["ground", "Ground"], ["relief", "Relief"]].map(([layer, label]) =>
    el("button", { type: "button", "data-layer": layer, onclick: () => pick(layer, true) }, label));
  const waterButton = el("button", { type: "button", hidden: true, title: "Show or hide the sea", onclick: () => {
    water = !water;
    try { localStorage.setItem(WATER, water ? "on" : "off"); } catch (e) { /* not kept: fine */ }
    pick(base, false);
  } }, "Water");
  const box = el("div", { class: "maplayers", role: "group", "aria-label": "Map background", hidden: true }, [...buttons, waterButton]);
  function pick(layer, remember) {
    base = layer;
    const dry = layer + "-dry";
    const shown = !water && meta && meta.layers.includes(dry) ? dry : layer;
    map.setLayer(shown);
    if (onChange) onChange(shown);
    for (const b of buttons) { const on = b.dataset.layer === layer; b.classList.toggle("on", on); b.setAttribute("aria-pressed", on); }
    waterButton.hidden = !meta || !meta.layers.includes(dry);
    waterButton.classList.toggle("on", water); waterButton.setAttribute("aria-pressed", water);
    if (remember) try { localStorage.setItem(KEY, layer); } catch (e) { /* not kept: fine */ }
  }
  RunMap.aerialReady.then(m => {
    if (!m) return;
    meta = m;
    for (const b of buttons) b.hidden = b.dataset.layer !== "relief" && !meta.layers.includes(b.dataset.layer);
    const usable = buttons.some(b => !b.hidden && b.dataset.layer === base);
    pick(usable ? base : meta.layers[0], false);
    box.hidden = false;
  });
  return box;
}

/// The Buildings / Markers switches: the focused run's structures and
/// interaction markers on both maps (plugin replays). Each is shown only
/// when that run has some; the choice is remembered in this browser.
/// onChange(buildings, markers).
function markSwitches(onChange) {
  const KEYS = { buildings: "forest.mapBuildings", markers: "forest.mapMarkers" };
  const on = { buildings: true, markers: true };
  for (const k in KEYS) try { on[k] = localStorage.getItem(KEYS[k]) !== "off"; } catch (e) { /* private window: on */ }
  const make = (k, label, title) => el("button", { type: "button", hidden: true, title, onclick: () => {
    on[k] = !on[k];
    try { localStorage.setItem(KEYS[k], on[k] ? "on" : "off"); } catch (e) { /* not kept: fine */ }
    mark(); onChange(on.buildings, on.markers);
  } }, label);
  const buttons = {
    buildings: make("buildings", "Buildings", "Show or hide the focused run's blueprints and structures"),
    markers: make("markers", "Markers", "Show or hide what the focused run did along its line (crafting, caves, pause menu...)"),
  };
  const box = el("div", { class: "maplayers", role: "group", "aria-label": "Run details on the map", hidden: true }, buttons.buildings, buttons.markers);
  function mark() { for (const k in buttons) { buttons[k].classList.toggle("on", on[k]); buttons[k].setAttribute("aria-pressed", on[k]); } }
  mark();
  return {
    box, get buildings() { return on.buildings; }, get markers() { return on.markers; },
    /// Which switches the focused run needs (it has buildings / events).
    show(hasBuildings, hasMarkers) {
      buttons.buildings.hidden = !hasBuildings; buttons.markers.hidden = !hasMarkers;
      box.hidden = !hasBuildings && !hasMarkers;
    },
  };
}

/// The map's 2D / 3D switch and, in 3D, Follow (a camera behind the focused
/// run's ghost). 2D is the default and not remembered. map3d.js (three.js) is
/// loaded the first time 3D opens; its URL carries a version like the other
/// scripts (index.html's data-map3d-src, stamped by the server).
function mapViews(canvas, map, hint, empty, hooks) {
  const canvas3d = el("canvas", { class: "map3d", hidden: true, "aria-label": "3D view of the spot's zones and the runs shown" });
  const HINT2 = hint.textContent;
  const HINT3 = "click a line · drag to turn · right-drag to move · scroll to zoom · double-click to fit";
  let view = null, loading = null, on = false, gone = false;
  const b2 = el("button", { type: "button", onclick: () => show(false) }, "2D");
  const b3 = el("button", { type: "button", onclick: () => show(true) }, "3D");
  const follow = el("button", { type: "button", hidden: true, title: "Ride behind the focused run's ghost", onclick: () => setFollow(!follow.classList.contains("on")) }, "Follow");
  const box = el("div", { class: "maplayers", role: "group", "aria-label": "Map view" }, b2, b3, follow);
  function mark() {
    for (const [b, v] of [[b2, !on], [b3, on]]) { b.classList.toggle("on", v); b.setAttribute("aria-pressed", v); }
    follow.hidden = !on;
    hint.textContent = on ? HINT3 : HINT2;
  }
  function setFollow(v) {
    follow.classList.toggle("on", v); follow.setAttribute("aria-pressed", v);
    if (view) view.setMode(v ? "follow" : "orbit");
  }
  async function show(want) {
    if (want === on) return;
    if (want && !view) {
      if (!loading) {
        const src = (document.querySelector("[data-map3d-src]") || { dataset: {} }).dataset.map3dSrc || "/map3d.js";
        empty.dataset.busy = "Loading 3D…"; empty.textContent = empty.dataset.busy;
        loading = import(src).then(mod => mod.create(canvas3d, hooks)).finally(() => { delete empty.dataset.busy; });
      }
      try { view = await loading; } catch (e) {
        loading = null;
        empty.textContent = "3D could not start: " + (e && e.message || e);
        return;
      }
      if (gone) { view.dispose(); return; }
      canvas.hidden = true; canvas3d.hidden = false;   // shown first: the first fit needs its size
      hooks.sync(view);
    }
    on = want;
    canvas.hidden = on; canvas3d.hidden = !on;
    if (view) view.setVisible(on);
    if (!on) map.draw();
    hooks.empty();
    mark();
  }
  mark();
  return {
    box, canvas: canvas3d,
    get view() { return view; },
    dispose() { gone = true; if (view) view.dispose(); },
  };
}
