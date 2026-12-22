// Parts only the pages not redesigned yet use (T-0961 stage 2): the lists'
// folded groups (home.js, practice.js) and the map's background (attempt.js). A redesigned page uses none of it, so this file goes with the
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

// --- the map's background ----------------------------------------------------------------

/// The map's background: Photo (the aerial capture), Ground (the same with
/// the trees removed) or Relief, and Water: the sea on or off (the photo
/// layers' "-dry" twins, captured with the game's ocean hidden). Shown only
/// when aerial tiles are uploaded; the choice is remembered in this
/// browser.
function mapLayers(map) {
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
