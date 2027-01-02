# A test copy beside the author's own game, without focus, pointer or keys

2027-01-02, from the code and Microsoft's pages. **Nothing tried, nothing built.** Asked while denis played on the PC.

**What takes them today.** `game launch` starts the exe as a normal program (tools/BridgeMcp/Tools.cs `Launch`): the launcher's
window first, then the game's, both may come to the front. In the game `VirtualCursor.LateUpdate` locks and hides the pointer
every frame (docs/game-notes.md *Cursor*), and was seen holding it in sitting 20. `sendinput.py` uses the real mouse and keys.

**A switch in the Dev build is not enough.** It could skip that `LateUpdate` while the window is behind, but the plugin loads
only after the launcher and the window have come up, so it can't stop the start from taking the focus.

**The likely way: a second Windows desktop.** Windows has several desktops in one session (`CreateDesktop`, the start's
`lpDesktop`); only the visible one receives the user's input
(https://learn.microsoft.com/windows/win32/winstation/desktops). A copy started on another should never be in front. It needs
no change to the plugin, only a start script. The game runs on without focus (T-0641; `runInBackground` True, T-2808).

**Not known, each can sink it:**
1. Does this Unity draw there at all, and are the bridge's screenshots right?
2. Does Steam count the copy as running (the Claude app's shell may have no Steam, hence `explorer.exe` in coop-pair.py)?
3. Can the pointer's lock still reach the visible desktop?
4. The launcher's Play and `game close` go by window messages, which pass only within one desktop: both need their own way.

**What stays even if it works:** the copy's sound is heard (the volume is shared with the install), it takes its share of the
graphics card (97 % with two), and while it runs Steam won't start the author's own The Forest. Real clicks and keys
(`sendinput.py`, the rounds' `r.real`) and timed checks are out: only steps over the bridge.

**To find out (about 15 minutes, nobody playing):** a small script: `CreateDesktop`, start the copy there, press Play from a
thread on that desktop, wait for the bridge. Notepad stays in front and is typed into; the pointer is moved in circles.
Load a save, `tp`, a screenshot, open and close the inventory. Pass: `front.py` (sitting 20's tools) names Notepad all along with
no clip, no key lost, the picture is right. Then the bridge's `UnityEngine.Application.Quit`. Any miss: drop the idea.
