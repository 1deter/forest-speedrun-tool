// forest.deter.cloud: /install (was /about) - the one command, the two tools,
// how runs reach the site and how a run is checked. Directions are paths and
// lists, not sentences (docs/decisions.md *Answers 2026-12-19 / 22*).
// Uses el / band / path / show / pageTitle from app.js.
"use strict";

pages.install = { tab: "install", open: () => installPage() };

const INSTALL_COMMAND = "irm https://forest.deter.cloud/install.ps1 | iex";

function installPage() {
  pageTitle("Install");
  const copy = el("button", { class: "act", type: "button", onclick: async () => {
    try { await navigator.clipboard.writeText(INSTALL_COMMAND); } catch (e) { getSelection().selectAllChildren(code); return; }   // refused: marked, ready to copy
    copy.textContent = "Copied"; copy.classList.add("on");
    setTimeout(() => { copy.textContent = "Copy"; copy.classList.remove("on"); }, 1400);
  } }, "Copy");
  const code = el("code", null, INSTALL_COMMAND);
  const tool = (name, items) => el("div", { class: "rules pg" }, el("div", { class: "bhead" }, name),
    el("ul", { class: "feat" }, items.map(x => el("li", null, x))));
  const check = (mark, word, says) => [el("dt", { class: "ck " + mark }, el("i", { "aria-hidden": "true" }), word), el("dd", null, says)];

  show(
    el("h1", { class: "vh" }, "Install"),
    el("div", { class: "narrow top" },
      band("INSTALL", [
        ["1", "Close the game"],
        ["2", ["Open PowerShell and paste", el("span", { class: "cmd" }, code, copy)]],
        ["3", ["Start the game and press ", el("kbd", null, "F2")]],
      ]),
      el("p", { class: "quiet" }, "Finds the game in the Steam library, adds the BepInEx mod loader if missing, asks about the practice tool. ",
        el("a", { class: "lnk", href: "/install.ps1", target: "_blank", rel: "noopener" }, "View the script ↗")),
      el("div", { class: "two" },
        tool("RUN TOOL", ["Timer and splits", "Boards and official runs", "Ghost deltas", "Performance patches"]),
        tool("PRACTICE TOOL", ["Everything in the run tool", "Spots and savestates", "Teleports", "Map, freecam, collider views", "No official runs while loaded"])),
      band("SWITCH TOOLS", [["In game", path("!F2", "Updates", "Switch to the practice tool")]]),
      band("RUNS ON THE SITE", [["Upload", "Automatic after opting in"], ["Name", "Steam name, or the speedrun.com name once linked"]]),
      el("div", { class: "rules pg cks" }, el("div", { class: "bhead" }, "RUN CHECKS"), el("dl", null,
        check("ok", "Checked", "The log matches what the site received, and nothing else ran"),
        check("warn", "Partly checked", "Nothing contradicts it; the rest needs the video's codes"),
        check("warn", "Needs a look", "The log disagrees with itself"),
        check("bad", "Problems found", "Something contradicts the run, or ran that a run does not allow"),
        check("", "In progress", "Still running, or the log has not arrived"))),
      el("p", { class: "quiet" }, "A moderator rules on a record, from the video.")));
}
