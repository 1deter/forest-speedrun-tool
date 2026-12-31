"""Round 47 of the test plan (final-test-plan.md): the frame of Edit HUD, opened from everywhere, its profiles.
Played by scripts/play-round.py."""
import e2e

NAME = "Edit HUD: the frame"
FILES = "both"
START = "title"
SITE = {}
ESC, F2, ENTER = "01", "3c", "1c"
RIG = ("13", "17", "22")   # r i g
SCROLL = "Host.Hud.Widgets._frame.S"
# page: (its mock, words it must show)
PAGES = {"list": ("edithud", ["TIMER", "FINISH SCREEN", "VALUES", "INPUTS", "DONE", "PROFILE"]),
         "values": ("edithud-values", ["VALUES", "TEXT SIZE", "DONE"]), "ShowSpeed": ("edithud-value", ["PLACE", "TEXT BEFORE", "TEXT AFTER", "BACK"])}


def lib(r):
    return r.shared("edit_hud")


def pages(r):
    return r.shared("pages")


def in_game(r):
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)


def plain(r):
    """Nothing open over the game."""
    lib(r).close(r)
    r.g.run("tab close", "call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")


def at_title(r):
    """Over the title: its menu hidden behind Edit HUD, no item list, the refusal in plain words."""
    h, m = lib(r), pages(r)
    r.undo("tab close")
    r.window(*m.BIG)
    mark = r.mark()
    h.to(r, "list")
    r.read("over the title: the log says its menu is hidden", "one line", [l for l in r.said(mark).splitlines() if "TitleMenuHide: the title's menu is hidden" in l], lambda v: len(v) == 1)
    frame = m.take(r, "title-list")
    m.judge(r, "title-list", frame, "Edit HUD over the title")
    r.look("Edit HUD over the title: none of SINGLE PLAYER, the logo, the flag or the build line", "title-list")
    h.close(r)
    r.g.run("tab close", "wait 0.8")
    r.look("Edit HUD left: the title's menu is back", r.shot("title-after"))


def no_items(r):
    """+ Item at the title: the items, or one sentence while there is no list (an empty list put there when the game has one)."""
    h, m = lib(r), pages(r)
    r.undo("tab close")
    r.window(*m.BIG)
    h.to(r, "values")
    r.g.run("set %s true" % h.path(r, h.HUD + "._adding"), "wait 0.5")
    shown = m.texts_of([m.take(r, "title-add")])
    items = int(h.hud(r, "_catLabel.Count") or 0)
    r.read("+ Item at the title, %d items to pick from: what it says" % items, "CANCEL" if items else "Load a game first. and CANCEL",
           [t for t in shown if t.startswith("LOAD A GAME") or "ITEM LIST" in t or "CATALOG" in t or t == "CANCEL"], lambda v: sorted(v) == ["CANCEL"] + ([] if items else ["LOAD A GAME FIRST."]))
    if items:   # the title has the list in every start (23, 25 and 28 December): an empty one stands in, as before the game has filled its own.
        # `_rows` is only a list the bridge can reach; emptied last, as the page draws from it until then. The log warns each frame meanwhile.
        bag = h.path(r, "Ctx.Inventory")
        rows = h.path(r, h.HUD + "._rows")
        r.undo("set %s._itemDatabase null" % bag, "get %s.CatalogReady" % bag)
        r.g.run('set %s._itemDatabase "@%s"' % (bag, rows.replace(" ", "::", 1)), "call %s._catalog.Clear" % bag, "set %s._catalogBuilt false" % bag,
                "call %s.Clear" % rows, "wait 0.4")
        r.read("the empty list stands in for the game's", "database held 0 entries, none usable", r.g.get(*("%s.CatalogStatus" % bag).split(" ")).strip('"'),
               lambda v: v == "database held 0 entries, none usable")
        shown = m.texts_of([m.take(r, "title-add-no-list", 3)])
        r.look("+ Item with no item list: one sentence and CANCEL", "title-add-no-list")
    r.read("the sentence while there is no item list" + (" (an empty list put there by the script)" if items else ""), "Load a game first. and CANCEL",
           [t for t in shown if t.startswith("LOAD A GAME") or "ITEM LIST" in t or t == "CANCEL"], lambda v: sorted(v) == ["CANCEL", "LOAD A GAME FIRST."])
    r.look("+ Item at the title: %s" % ("the items, a field to type in, CANCEL" if items else "one sentence and CANCEL"), "title-add")
    r.g.run("call " + h.path(r, h.HUD + ".CloseAdd"))
    h.close(r)


def mocks(r):
    """Every page of the frame at two sizes, the full one beside its mock."""
    h, m = lib(r), pages(r)
    in_game(r)
    plain(r)
    h.without_inputs(r)
    for page, (name, words) in PAGES.items():
        got = m.beside(r, name, words, (m.BIG, m.WIDE), module="mainwindow", scroll=SCROLL, then=lambda page=page: h.to(r, page),
                       what=("Edit HUD, " + {"list": "its list", "values": "Values", "ShowSpeed": "Speed"}[page], "open edit hud"), fine=h.END)
        h.close(r)
        if page == "list":
            first = got[m.BIG][0]
            foot = [t[0] for t in first.texts() if t[0].text.strip().upper() in ("DRAG AN EDGE", "NO SNAPPING")]
            r.read("the keys of Edit HUD: how far up the screen their row stands, in hundredths", "in the bottom tenth", [round(100 * (1 - t.ink[1] / first.h)) for t in foot],
                   lambda v: len(v) == 2 and max(v) <= 10)
    r.by_hand("a page title's g, p and y are whole, the ESC cap has four lines (the pictures of step 1, zoomed)")


def from_pause(r):
    """Over the pause menu: sharp, not darkened, the menu back after it."""
    h, m = lib(r), pages(r)
    in_game(r)
    plain(r)
    r.window(*m.BIG)
    r.g.run("wait 0.5")
    r.shot("play")
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    r.g.run("call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu", "wait 1.5")
    r.shot("pause")
    mark = r.mark()
    h.to(r, "list")
    r.g.run("wait 0.5")
    r.read("over the pause menu: the log's word on its blur", "off", [l for l in r.said(mark).splitlines() if "PauseBlur" in l],
           lambda v: len(v) == 1 and "off while Edit HUD shows" in v[0] and "PauseBlur: 0 " not in v[0])
    r.look("the same place in play, then Edit HUD over the pause menu: as bright and as sharp, nothing of the menu through it", "play", r.shot("pause-edit"))
    h.close(r)
    r.g.run("tab close", "wait 1")
    r.look("the pause menu before and after Edit HUD: the same, its blur too", "pause", r.shot("pause-after"))


# --- real keys -------------------------------------------------------------------------------------------


def state(r):
    """(Edit HUD open, the overlay's window open)"""
    return [lib(r).hud(r, "Editing"), lib(r).get(r, "PanelOpen")]


def key(r, scan, wait=1.0):
    r.real("key", 0.3, scan, 0.08)
    r.g.run("wait %g" % wait)


def by_keys(r, where, name):
    """F2, EDIT HUD clicked, a page in, ESC by ESC back out."""
    h, m = lib(r), pages(r)
    key(r, F2)
    r.read("%s, F2: the overlay's window" % where, "open", state(r)[1], lambda v: v == "True")
    h.click(r, m.take(r, name + "-window"), "EDIT HUD")
    r.read("%s, EDIT HUD clicked" % where, "it is open", state(r)[0], lambda v: v == "True")
    h.to(r, "timer")
    key(r, ESC)
    r.read("%s, ESC on Timer's page: page, Edit HUD" % where, "the list, still open", [h.hud(r, "_page"), state(r)[0]], lambda v: v == ["List", "True"])
    key(r, ESC)
    r.read("%s, ESC on the list: Edit HUD, the overlay's window" % where, "closed, open", state(r), lambda v: v == ["False", "True"])
    frame = m.take(r, name + "-back")
    r.read("%s, after it: the overlay's menu with its tabs" % where, "whole", m.says(frame, "SETTINGS", "BACK", "EDIT HUD"), lambda v: v == [])


def title_keys(r):
    if e2e.in_game(r.g):
        return r.stop("this step is for the title screen: play it first")
    r.window(*pages(r).BIG)
    r.undo("tab close")
    by_keys(r, "the title", "k-title")
    key(r, ESC)
    r.read("the title, one more ESC: Edit HUD, the window", "both closed", state(r), lambda v: v == ["False", "False"])


def game_keys(r):
    h = lib(r)
    in_game(r)
    plain(r)
    r.window(*pages(r).BIG)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    key(r, ESC, 1.5)
    by_keys(r, "the pause menu", "k-pause")
    key(r, ESC)
    r.look("the pause menu after F2, Edit HUD and ESC each time: the menu, never a bare blur", r.shot("k-pause-after"))
    plain(r)
    bag = "call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory"
    view = lambda: r.g.get("static:TheForest.Utils.LocalPlayer", "Inventory.CurrentView")
    r.g.run(bag, "wait 1.5")
    if view() != "Inventory":
        return r.stop("the inventory did not open")
    r.g.run("wait 0.2")
    by_keys(r, "the inventory", "k-bag")
    key(r, ESC)
    r.look("the inventory after it: open as before, or the game in play, nothing half-way", r.shot("k-bag-after"))
    if view() == "Inventory":
        r.g.run(bag, "wait 1")
    h.close(r)
    return None


def off_page(r):
    """The page of a piece that is off, tuned by the mouse."""
    h, m = lib(r), pages(r)
    in_game(r)
    plain(r)
    r.window(*m.BIG)
    timer = h.path(r, "", "runtimer")
    was, look = h.get(r, "ElementOn", "runtimer"), h.get(r, "Look", "runtimer")
    r.undo("call %sSetElementOn %s" % (timer, was.lower() or "true"), "call %sSetLook %d" % (timer, ("Panel", "Compact", "ClockOnly").index(look) if look in ("Panel", "Compact", "ClockOnly") else 0))
    r.g.run("call %sSetElementOn false" % timer, "call %sSetLook 0" % timer)
    r.undo("call " + h.path(r, h.HUD + ".StopEditing"), "tab close")
    h.to(r, "timer")
    frame = m.take(r, "off-timer")
    r.read("Timer's page with the timer off: a Show row", "none", [t for t in m.texts_of([frame]) if t.startswith("SHOW")] if len(frame.texts()) > 10 else "", lambda v: v == [])
    h.click(r, frame, "COMPACT")
    r.read("COMPACT clicked there: the look, the timer", "Compact, still off", [h.get(r, "Look", "runtimer"), h.get(r, "ElementOn", "runtimer")], lambda v: v == ["Compact", "False"])


def profiles(r):
    """NEW, a name typed, DUPLICATE, RESET, DELETE by the mouse with the list open; + Item's CANCEL."""
    h, m = lib(r), pages(r)
    in_game(r)
    plain(r)
    r.window(*m.BIG)
    r.undo("call " + h.path(r, h.HUD + ".StopEditing"), "tab close")
    active = lambda: h.hud(r, "_activeCfg.Value")
    names = lambda: h.hud(r, "_names.Count")
    first, count = active(), int(names() or 0)
    if not first or not count:
        return r.stop("the profile in use could not be read")

    def act(word, tag, wait=0.6):
        """The list opened from the foot, one click on the word."""
        h.to(r, "list")
        if h.hud(r, "_profileDd.IsOpen") != "True":
            foot, name = m.take(r, tag + "-foot"), active()
            # a long name is cut on its row ("NEW PROFILERIG C..."): the row's text is then the name's start
            shown = [t[0].text.strip() for t in foot.texts()]
            cut = [s for s in shown if s[-1:] == "\u2026" or s.endswith("...")]
            h.click(r, foot, next((s for s in cut if name.upper().startswith(s.rstrip(".\u2026").strip().upper())), name))
        r.read("%s: the profiles' list, opened by one click on the name at the foot" % word, "open", h.hud(r, "_profileDd.IsOpen"), lambda v: v == "True")
        return h.click(r, m.take(r, tag), word, wait=wait)

    act("NEW", "p-new")
    made = active()
    r.read("NEW, one click: profiles, the name being typed", "%d, yes" % (count + 1), [names(), h.hud(r, "_renaming")], lambda v: v == [str(count + 1), "True"])
    if made == first:
        return r.stop("no new profile is in use: DELETE would take your own")
    r.look("NEW: the name on its row with a yellow caret, no box", r.shot("p-typing"))
    for scan in RIG:
        r.real("key", 0.1, scan, 0.05)
    key(r, ENTER)
    r.read("r i g typed, Enter: the profile's name", made + "rig", active(), lambda v: v == made + "rig")
    if active() != made + "rig":
        return r.stop("the new profile did not take its name: none is deleted")
    act("DUPLICATE", "p-copy")
    r.read("DUPLICATE, one click: profiles", str(count + 2), names(), lambda v: v == str(count + 2))
    key(r, ENTER)
    mine = [active(), made + "rig"]   # the step's own two: DELETE leaves another profile in use, which may be yours
    if first in mine or len(set(mine)) != 2:
        return r.stop("the two new profiles are not told from your own: none is deleted")
    for left, name in zip((count + 1, count), mine):
        if active() != name:
            r.g.run('call %s "%s"' % (h.path(r, h.HUD + ".SwitchTo"), name), "wait 0.5")
        if active() != name:
            return r.stop("%s is not in use: nothing more is deleted" % name)
        act("DELETE", "p-delete-%d" % left)
        frame = m.take(r, "p-sure-%d" % left)
        r.read("DELETE, one click: profiles, SURE? shows", "%d, yes" % (left + 1), [names(), len(h.spots(frame, "SURE?"))], lambda v, left=left: v == [str(left + 1), 1])
        if active() != name:
            return r.stop("another profile came into use: nothing more is deleted")
        # SURE? lapses after 3 s, the frame and its picture took longer: asked anew, then clicked at once
        r.g.run("wait 3.2")
        h.click(r, m.take(r, "p-again-%d" % left), "DELETE", wait=0.5)
        h.click(r, frame, "SURE?")
        r.read("SURE? clicked: profiles", str(left), names(), lambda v, left=left: v == str(left))
    if active() != first:
        r.g.run('call %s "%s"' % (h.path(r, h.HUD + ".SwitchTo"), first), "wait 0.5")
    r.read("the profile in use at the end", first, active(), lambda v: v == first)
    h.to(r, "values")
    h.click(r, m.take(r, "p-values"), "+  Item")
    r.read("+ Item clicked: the field", "open", h.hud(r, "_adding"), lambda v: v == "True")
    h.click(r, m.take(r, "p-item"), "CANCEL")
    r.read("CANCEL, one click", "closed", h.hud(r, "_adding"), lambda v: v == "False")
    return None


LEFT = {"T-0773": "Settings' pages (rounds 45, 53), Edit HUD's Timer, Finish screen and Inputs (round 48)", "T-0814": "a hover hint's box (rounds 1, 15)",
        "T-0957": "each control clicked and read back (round 48 has some)", "T-1138": "RENAME and RESET by the mouse"}

STEPS = [
    ("t", "at the title: the title's menu", ["T-0877"], at_title, False),
    ("i", "at the title: + Item", ["T-1404"], no_items, False),
    ("1", "beside its mocks", ["T-0743", "T-0773", "T-0813", "T-0814", "T-0920", "T-0895", "T-1618", "T-1653", "T-0969", "T-0957"], mocks, False),
    ("2", "over the pause menu", ["T-0805", "T-0818"], from_pause, False),
    ("2t", "real keys at the title", ["T-0877"], title_keys, True),
    ("2k", "real keys over the pause menu and the inventory", ["T-0805", "T-0818", "T-1000", "T-0877"], game_keys, True),
    ("3", "the page of a piece that is off", ["T-0837"], off_page, True),
    ("3p", "profiles and + Item by the mouse", ["T-1138", "T-1404"], profiles, True),
]
