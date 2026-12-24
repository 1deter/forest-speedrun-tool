// forest.deter.cloud: /signin - sign in, and signed in the account page.
// The game's Settings > General > Runs on the website opens /signin#<code>:
// after "Sign in as X?" the code becomes this browser's session (a cookie the
// page never reads), so the runner's own private runs (resets, unfinished)
// open here (T-0652).
// Without the game: the runner's speedrun.com key. speedrun.com has no "sign in
// with" for other sites; its key page shows a key to paste once, the site asks
// speedrun.com whose it is and keeps only the account (T-0653).
// Uses el / api / send / band / path / runTime / show / loadMe from app.js.
"use strict";

pages.signin = { open: () => signinPage() };

async function signinPage() {
  const asked = visit;
  pageTitle("Sign in");
  const code = location.hash.length > 1 ? location.hash.slice(1) : "";
  if (code) history.replaceState(null, "", "/signin");   // the code is spent once; keep it out of the address bar
  loading();
  let error = "";
  if (code) try {
    const [who] = await Promise.all([send("POST", "/signin/who", { code }), loadMe()]);
    if (asked !== visit) return;
    if (who.runner !== me.runner) return askSignIn(code, who.name);
    await send("POST", "/signin", { code });   // already them: nothing to ask
  } catch (e) { error = e.message; }
  await drawSignin(asked, error);
}

/// A sign-in link somebody sent would sign its reader in as the sender: ask first.
function askSignIn(code, name) {
  const asked = visit;
  const go = el("button", { class: "act", type: "button", onclick: async () => {
    go.disabled = no.disabled = true;
    let error = "";
    try { await send("POST", "/signin", { code }); } catch (e) { error = e.message; }
    if (asked === visit) drawSignin(asked, error); else loadMe();
  } }, "Sign in");
  const no = el("button", { class: "act lite", type: "button", onclick: () => drawSignin(asked, "") }, "Cancel");
  show(el("div", { class: "headrow" }, el("h1", null, "Sign in as " + (name || "this runner") + "?")),
    el("div", { class: "narrow" },
      el("p", { class: "quiet" }, me.runner ? "You are signed in as " + myName() + " now. " : "", "Cancel if the link did not come from your own game."),
      el("div", { class: "inrow" }, go, no)));
}

/// The account page when signed in, else the ways to sign in.
async function drawSignin(asked, error) {
  await loadMe();
  if (asked !== visit) return;
  if (me.runner) return accountPage(error);
  show(el("div", { class: "headrow" }, el("h1", null, "Sign in")),
    el("div", { class: "narrow" },
      error ? el("p", { class: "quiet error" }, error) : null,
      keySteps("WITH SPEEDRUN.COM", "Sign in", "/src/signin"),
      band("FROM THE GAME", [["In game", path("!F2", "Settings", "General", "Runs on the website", "Open")]])));
}

/// The three steps with a speedrun.com key; `action` posts it to `to`, then the page is drawn again.
function keySteps(name, action, to) {
  const said = el("p", { class: "quiet error", role: "alert", hidden: "" });
  const input = el("input", { type: "password", autocomplete: "off", spellcheck: "false", placeholder: "Paste the key", "aria-label": "speedrun.com key" });
  const go = el("button", { class: "act", type: "button", onclick: () => post() }, action);
  async function post() {
    if (go.disabled) return;
    const say = text => { said.textContent = text; said.hidden = !text; };
    if (!input.value.trim()) { say("Paste the key first."); input.focus(); return; }
    go.disabled = true; say("");
    const asked = visit;
    try { await send("POST", to, { key: input.value }); }
    catch (e) { say(e.message); go.disabled = false; return; }
    if (asked === visit) signinPage(); else loadMe();
  }
  input.addEventListener("keydown", e => { if (e.key === "Enter") post(); });
  const steps = el("div", { class: "rules pg" }, el("div", { class: "bhead" }, name), el("dl", null,
    el("dt", null, "1"), el("dd", null, el("a", { class: "act", href: me.keyPage || "https://www.speedrun.com/settings/api", target: "_blank", rel: "noopener" }, "Open the key page ↗")),
    el("dt", null, "2"), el("dd", null, "Copy the key shown there"),
    el("dt", { class: "mid" }, "3"), el("dd", { class: "mid" }, el("span", { class: "inrow" }, el("label", { class: "find code" }, input), go))));
  return [steps, said, el("p", { class: "quiet" }, "Checked once, never kept. Share the key with nobody.")];
}

/// `refused`: why a sign-in link did nothing, when one was followed.
async function accountPage(refused) {
  pageTitle("Account");
  let best = null, error = "";
  try { best = await api("/me/best"); } catch (e) { error = e.message; }

  const said = el("p", { class: "quiet error", role: "alert", hidden: refused ? null : "" }, refused);
  /// A button that does one call, then draws the page again; a refusal is said.
  const act = (cls, label, method, to, sure) => {
    let armed = !sure;
    const b = el("button", { class: cls, type: "button", onclick: async () => {
      if (!armed) { armed = true; b.textContent = sure; setTimeout(() => { armed = false; b.textContent = label; }, 4000); return; }
      b.disabled = true;
      const asked = visit;
      try { await send(method, to); } catch (e) { said.textContent = e.message; said.hidden = false; b.disabled = false; return; }
      if (asked === visit) signinPage(); else loadMe();   // the reader may have gone on to another page
    } }, label);
    return b;
  };

  const account = me.src
    ? band("ACCOUNT", [["speedrun.com", el("span", { class: "inrow sp" }, el("span", null, "Linked"), act("act lite", "Unlink", "DELETE", "/src/link",
      me.canLink ? "Unlink?" : "Unlink all games and sign out?"))]])
    : me.canLink ? keySteps("LINK SPEEDRUN.COM", "Link", "/src/link") : null;

  const cell = (cls, ...kids) => el("span", { class: cls }, ...kids);
  const rows = (best || []).map(b => el("div", { class: "crow" },
    cell("cn" + (b.kind === "spot" ? " sn" : ""), el("a", { class: "e", href: b.href }, b.name),
      b.difficulty ? cell("tag", b.difficulty) : null, b.flagged ? el("span", { class: "tag", title: "Much faster than the best so far: a moderator looks at it before it counts" }, "Under review") : null),
    cell("rec", runTime(b.ms / 1000)), cell("pl", b.place)));
  show(el("div", { class: "headrow" }, el("h1", null, myName()), el("div", { class: "acts" }, act("act", "Sign out", "POST", "/signout"))),
    el("div", { class: "narrow" }, account, said,
      el("div", { class: "cats lst pb3" },
        el("div", { class: "bhead" }, cell("", "BEST RUNS"), cell("rec", "TIME"), cell("pl", "PLACE")),
        rows.length ? rows : el("div", { class: "crow" }, error ? cell("error", "Could not load: " + error) : cell("norun", "No runs yet")))));
}
