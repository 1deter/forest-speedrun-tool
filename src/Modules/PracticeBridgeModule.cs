using System;
using System.Collections.Generic;
using System.Globalization;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The bridge with the practice tools' commands (T-0693). The test
    // bridge itself is Modules/BridgeModule, built into the run file's Dev
    // build; with the practice file loaded this subclass is the one bridge
    // that runs (Practice/Pack registers it, Plugin registers the plain
    // one only when no pack is loaded - Data/BridgeChoice). Savestates,
    // spots, teleport, markers and the live session's steps panel need the
    // practice file's types, so they live here.
    // ------------------------------------------------------------------
    public sealed class PracticeBridgeModule : BridgeModule
    {
        protected override bool PracticeBusy()
        {
            SavestateModule s = Host.Find<SavestateModule>();
            return s != null && s.Busy;
        }

        protected override void StatusMore(List<string> o)
        {
            SavestateModule s = Host.Find<SavestateModule>();
            PracticeModule p = Host.Find<PracticeModule>();
            o.Add("savestates " + (s == null ? "missing" : s.Busy ? "busy" : "idle") +
                  ", current spot " + (p != null && p.CurrentSegment != null ? "'" + p.CurrentSegment.Id + "'" : "none"));
        }

        private readonly AnimProbe _anim = new AnimProbe();
        private float _animUntil;          // anim watch: sampling the player's animator until (realtime), 0 = off
        private bool _animRemote;          // the anim watch was started by the live session

        // anim watch records in the background: the commands after it
        // (a wait, a reset) run while it samples.
        protected override void TickMore()
        {
            if (_animUntil <= 0f) return;
            List<string> lines = new List<string>();
            try { _anim.Sample(lines); }
            catch (Exception ex) { lines.Add("sample threw " + ex.GetType().Name + ": " + ex.Message); }
            if (Time.realtimeSinceStartup >= _animUntil) { _animUntil = 0f; lines.Add("anim watch: done"); }
            if (lines.Count > 0) Append(string.Join("\n", lines.ToArray()) + "\n", _animRemote);
        }

        private static readonly string[] PracticeHelp =
        {
            "anim | anim watch <seconds> | anim reset   - the player's animator: layers, states (tags), clips, parameters; watch: every change, in the background; reset: what a restart does to an action",
            "savestates | capture <name> | restore <name> [load]   (capture / restore wait until done)",
            "spots [filter] | go <id> | select <id> (as a row click) | restart [id] (waits until idle) | tp x y z [yaw]",
            "mark <target> | mark x y z | mark clear   - a magenta beacon on it for the player to find (max 16)",
            "steps <a> | <b> ~ Yes,No  - live session: a numbered steps panel under the banner (buttons default Done,Can't,Help); step <n> = current, stepsoff = close; the runner's answers come back as 'reply ...' lines",
            "newspot [name]   - a timed test spot where the player stands (start and end zones at the feet), selected and current; answers its id (practice, refused in run mode)",
            "addcp | setend   - on the selected spot: a checkpoint / the end zone where the player stands (a running attempt of it is aborted first)",
            "delspot <id>   - delete a spot this bridge made in this game session (file and saved runs too); any other spot is refused",
            "golds   - the selected spot's PB, sum of best, attempts and the gold of every split as text",
        };

        protected override void HelpMore(List<string> o)
        {
            o.AddRange(PracticeHelp);
        }

        private static readonly string[] Mine =
        {
            "savestates", "capture", "restore", "spots", "go", "select", "restart", "tp", "mark",
            "anim", "steps", "step", "stepsoff", "newspot", "addcp", "setend", "delspot", "golds",
        };

        protected override bool DispatchMore(string cmd, List<string> a, List<string> o, out bool waits, out string error)
        {
            waits = false;
            error = null;
            if (Array.IndexOf(Mine, cmd) < 0) return false;
            error = Handle(cmd, a, o, out waits);
            return true;
        }

        private string Handle(string cmd, List<string> a, List<string> o, out bool waits)
        {
            waits = false;
            switch (cmd)
            {
                case "anim":
                {
                    if (a.Count == 0) { o.Add(AnimReset.Describe()); return AnimProbe.Snapshot(o); }
                    if (a[0] == "reset")
                    {
                        string why = AnimReset.Cancel();
                        Mark("animation reset");
                        o.Add(why.Length == 0 ? "reset (" + AnimReset.Describe() + ")" : why);
                        return null;
                    }
                    float s;
                    if (a[0] != "watch" || a.Count < 2 || !BridgeCommand.TryParseFloat(a[1], out s))
                        return "anim | anim watch <seconds> | anim reset";
                    if (AnimProbe.PlayerAnimator() == null) return "no player animator";
                    _anim.BeginWatch();
                    _animUntil = Time.realtimeSinceStartup + s;
                    _animRemote = _running;
                    o.Add("watching the player's animator for " + s + " s in the background - every change to a layer's " +
                          "state / clips or a bool / int parameter; the next commands run meanwhile");
                    return null;
                }
                case "savestates":
                {
                    SavestateModule s = Host.Find<SavestateModule>();
                    if (s == null) return "no savestate module";
                    s.ListFiles(o);
                    o.Add(o.Count + " savestate(s)");
                    return null;
                }
                case "capture":
                {
                    SavestateModule s = Host.Find<SavestateModule>();
                    if (s == null) return "no savestate module";
                    if (a.Count < 1) return "capture <name>";
                    waits = true;
                    s.CaptureNamed(string.Join(" ", a.ToArray()), WaitCallback(DefaultWaitTimeout));
                    return null;
                }
                case "restore":
                {
                    SavestateModule s = Host.Find<SavestateModule>();
                    if (s == null) return "no savestate module";
                    bool load = BridgeCommand.TakeFlag(a, "load");
                    BridgeCommand.TakeFlag(a, "inplace");
                    if (a.Count < 1) return "restore <name> [load]";
                    waits = true;
                    s.RestoreNamed(string.Join(" ", a.ToArray()), load, WaitCallback(DefaultWaitTimeout));
                    return null;
                }

                case "spots": return Spots(a.Count > 0 ? a[0] : null, o);
                case "go":
                {
                    PracticeModule p = Host.Find<PracticeModule>();
                    if (p == null) return "no practice module";
                    if (a.Count < 1) return "go <spot id>";
                    return p.BridgeGo(a[0]);
                }
                case "select":
                {
                    PracticeModule p = Host.Find<PracticeModule>();
                    if (p == null) return "no practice module";
                    if (a.Count < 1) return "select <spot id>";
                    return p.BridgeSelect(a[0]);
                }
                case "restart":
                {
                    PracticeModule p = Host.Find<PracticeModule>();
                    if (p == null) return "no practice module";
                    string err = p.BridgeRestart(a.Count > 0 ? a[0] : null);
                    if (err != null) return err;
                    WaitIdle(DefaultWaitTimeout);
                    waits = true;
                    return null;
                }
                case "tp": return Teleport(a, o);
                case "mark": return MarkCommand(a, o);
                case "steps": case "step": case "stepsoff": return StepsCommand(cmd, a, o);
                case "newspot": case "addcp": case "setend": case "delspot": case "golds":
                    return SpotSetup(cmd, a, o);
            }
            return null;
        }

        // --- practice setup (T-0500) -------------------------------------------
        // Commands of the bridge's own: a live session may use them while the
        // guard still refuses every path into the overlay's object. Each
        // changing one is refused in run mode and marks practice.

        private AreaKeeper _areas;

        private MarkerBehaviour _markers;

        private string Spots(string filter, List<string> o)
        {
            PracticeModule p = Host.Find<PracticeModule>();
            SavestateModule s = Host.Find<SavestateModule>();
            if (p == null) return "no practice module";
            IList<Segment> all = p.Library.All;
            int n = 0;
            for (int i = 0; i < all.Count; i++)
            {
                Segment seg = all[i];
                if (filter != null && seg.Id.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 &&
                    seg.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                n++;
                o.Add(seg.Id + "  '" + seg.Name + "'  " + (seg.HasSpawn ? ObjectProbe.Vec(seg.SpawnPosition) : "no spawn") +
                      (seg.IsTimed ? "  timed" : "") +
                      (s != null && s.HasStartState(seg) ? "  start state" + (seg.StartRestoreWithLoad ? " (load)" : "") : "") +
                      (p.CurrentSegment == seg ? "  [current]" : ""));
            }
            o.Add(n + " entr" + (n == 1 ? "y" : "ies"));
            return null;
        }

        // The live session's steps panel (T-0499): `steps a | b ~ Yes,No`,
        // `step <n>`, `stepsoff`. Only meaningful in a live session.
        private string StepsCommand(string cmd, List<string> a, List<string> o)
        {
            LiveLinkModule live = Host.Find<LiveLinkModule>();
            if (live == null || !live.IsOpen) return "the steps panel needs a live session";
            string text = string.Join(" ", a.ToArray());
            if (cmd == "stepsoff") { live.Steps.Clear(); o.Add("steps panel closed"); return null; }
            if (cmd == "step")
            {
                int n;
                if (a.Count != 1 || !int.TryParse(a[0], out n) || !live.Steps.SetCurrent(n))
                    return "step <n>  (1-" + live.Steps.Count + ")";
                o.Add("step " + n + " is current");
                return null;
            }
            string why;
            if (!live.Steps.Set(text, out why)) return why;
            live.StepsChanged();
            o.Add("steps panel: " + live.Steps.Count + " step(s)");
            return null;
        }

        private string SpotSetup(string cmd, List<string> a, List<string> o)
        {
            PracticeModule p = Host.Find<PracticeModule>();
            if (p == null) return "no practice module";
            PracticeRunModule runs = Host.Find<PracticeRunModule>();
            string why;

            if (cmd == "golds")
            {
                Segment sel = p.SelectedSegment;
                if (sel == null) return "no spot selected (select <id> or newspot)";
                if (runs == null) return "no runs module";
                o.AddRange(runs.BridgeGolds(sel));
                return null;
            }

            if (SetupRefused("the bridge's " + cmd, out why)) return why;

            if (cmd == "newspot")
            {
                string id;
                string err = p.BridgeNewSpot(BridgeSetup.SpotName(a), out id);
                if (id == null) return err;
                Mark("new spot");
                o.Add(id);
                if (err != null) o.Add(err);
                return null;
            }

            if (cmd == "delspot")
            {
                if (a.Count < 1) return "delspot <spot id>";
                Segment gone;
                string err = p.BridgeDelete(a[0], out gone);
                if (err != null) return err;
                Mark("delete spot");
                int files = runs != null ? runs.BridgeDeleteSaved(gone.Id) : 0;
                Ctx.Log.LogInfo("Bridge setup: removed " + files + " saved run file(s) of '" + gone.Id + "'.");
                o.Add("deleted '" + gone.Id + "' (spot file rewritten, " +
                      (files < 0 ? "saved runs could not be removed - see the log" : files + " saved-run file(s) removed") + ")");
                return null;
            }

            // addcp / setend: the selected spot's triggers change.
            Segment s = p.BridgeEditable(out why);
            if (s == null) return why;
            if (runs != null && runs.BridgeAbortRunning(s)) o.Add("a running attempt of '" + s.Id + "' was aborted first");
            Mark(cmd == "addcp" ? "checkpoint here" : "end here");
            o.Add(cmd == "addcp" ? p.BridgeAddCheckpoint(s) : p.BridgeSetEnd(s));
            return null;
        }

        private string MarkCommand(List<string> a, List<string> o)
        {
            if (a.Count < 1) return "mark <target> | mark x y z | mark clear";
            if (_markers == null)
            {
                GameObject host = new GameObject("ForestOverlay_BridgeMarkers");
                host.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(host);
                _markers = host.AddComponent<MarkerBehaviour>();
            }
            if (a[0] == "clear")
            {
                o.Add("cleared " + _markers.Count + " marker(s)");
                _markers.Count = 0;
                return null;
            }

            Vector3 p;
            float x, y, z;
            if (a.Count >= 3 && BridgeCommand.TryParseFloat(a[0], out x) && BridgeCommand.TryParseFloat(a[1], out y) &&
                BridgeCommand.TryParseFloat(a[2], out z))
                p = new Vector3(x, y, z);
            else
            {
                object target; Type st;
                string err = _probe.ResolveTarget(a[0], out target, out st);
                if (err != null) return err;
                GameObject go = target as GameObject;
                if (go == null && target is Component) go = ((Component)target).gameObject;
                if (go == null) return "'" + a[0] + "' is not a GameObject or component";
                p = go.transform.position;
            }
            if (!_markers.Add(p)) return "already " + MarkerBehaviour.Max + " markers - mark clear first";
            string dist = Ctx.Player.Found ? ", " + Vector3.Distance(Ctx.Player.Transform.position, p).ToString("0.0") + " m away" : "";
            o.Add("marked " + ObjectProbe.Vec(p) + dist + " (" + _markers.Count + " marker(s))");
            return null;
        }

        private string Teleport(List<string> a, List<string> o)
        {
            if (!Ctx.Player.Found || PlayerRef.AtTitleScreen) return "no player (load a game first)";
            // Locked in a run like Go (author, 2026-10-21, T-0414 D5).
            if (Ctx.Run.Refuse("go", "the bridge's tp (teleport)")) return Ctx.Run.RefusedText("tp");
            float x, y, z, yaw = Ctx.Player.Transform.eulerAngles.y;
            if (a.Count < 3 || !BridgeCommand.TryParseFloat(a[0], out x) || !BridgeCommand.TryParseFloat(a[1], out y) ||
                !BridgeCommand.TryParseFloat(a[2], out z)) return "tp <x> <y> <z> [yaw]";
            if (a.Count > 3 && !BridgeCommand.TryParseFloat(a[3], out yaw)) return "yaw must be a number";

            Vector3 to = new Vector3(x, y, z);
            string door = CaveDoorWalk.End(Ctx.Bridge);
            string cave = Ctx.Bridge.SyncCaveState(to);
            if (door.Length > 0) cave = door + (cave.Length > 0 ? ", " + cave : "");
            // As Go: the endgame's area and flags outlive leaving it.
            if (_areas == null) _areas = new AreaKeeper(Ctx.Log);
            string area = _areas.ForTeleport(to);
            if (area.Length > 0) cave += (cave.Length > 0 ? ", " : "") + area;
            string rope = RopeTools.Leave();
            if (rope.Length > 0) cave += (cave.Length > 0 ? ", " : "") + rope;
            string ride = RideTools.Leave();
            if (ride.Length > 0) cave += (cave.Length > 0 ? ", " : "") + ride;
            if (!Ctx.Player.MoveTo(to, Quaternion.Euler(0f, yaw, 0f))) return "could not move the player";
            // As Go: the mouse rotator recomposes the view from its own
            // base every frame, so the body's new rotation alone snapped
            // back (the yaw never turned the camera). ApplyLook rebases it;
            // the pitch stays as it is.
            Ctx.Bridge.ApplyLook(Ctx.Player.Transform, yaw, Ctx.Bridge.GetLookPitch());
            string fall = Ctx.Bridge.EndFall();
            Mark("teleport");
            o.Add("at " + ObjectProbe.Vec(to) + (cave.Length > 0 ? ", " + cave : "") + (fall.Length > 0 ? ", " + fall : ""));
            return null;
        }
    }
}
