using System;
using System.Collections;
using System.Collections.Generic;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // What WATCH needs of the world (T-0975): the spot's start restored as
    // RESTART restores it, without the teleport that arms a run; the cave
    // state switched as the run went; the runner put back after.
    // ------------------------------------------------------------------
    public sealed partial class PracticeModule
    {
        /// Where the runner stands: what a replay puts them back to.
        public struct Place
        {
            public Vector3 Position;
            public float Yaw, Pitch;
            public CaveState Cave;
            public bool Lab;   // the endgame lab was loaded
            public List<int> Hands;   // held items; null = leave the hands alone
        }

        public Segment SpotById(string id) { return _library.ById(id); }

        /// Why a replay of `s` plays in the world as it is, or null when the
        /// spot's start can be restored first. A run spot's start is the
        /// game's own save, loaded by the game's own load: not built yet,
        /// T-1099 (decisions.md *Replay world restore*: a fresh game under
        /// the cover).
        public string NoReplayStart(Segment s)
        {
            if (s == null) return "no spot";
            if (_savestates == null || !_savestates.HasStartState(s)) return "the spot has no start state";
            if (IsRunSpot(s)) return "a run spot's start loads the game's save";
            return null;
        }

        /// The end of a replay that loaded the game from the title screen
        /// (T-0974): at the spot as a RESTART leaves the runner, after its
        /// restore. `syncCave`: the restore failed, so the cave state is read
        /// off the spot, as RESTART does then.
        public void ArriveAsRestart(Segment s, bool syncCave)
        {
            PlaceCause.Set("start-state restore");
            PlaceAt(s, syncCave);
        }

        public bool ReplayStartBusy { get { return _savestates != null && _savestates.Busy; } }

        /// The overlay and the game's menu closed: a capture and a restore run over game time.
        public void CloseForReplay()
        {
            if (Host != null && Host.AnyPanelOpen()) Host.CloseAllToGame();
            string menu = MenuClose.IfOpen();
            if (menu.Length > 0) Ctx.Log.LogInfo("Replay camera: " + menu + ".");
        }

        /// Restores `s`'s start state as RESTART does; no teleport, so nothing
        /// is armed (the replay arms again at its end). Refused by the caller
        /// while a run is going. `done` as SavestateModule.RestoreStartState's.
        public void RestoreForReplay(Segment s, Action<string> done)
        {
            CloseForReplay();
            if (OnRestartStarting != null) OnRestartStarting();
            _labHold++;
            _keep.Drop("a replay restored a start state");
            Ctx.Practice.Mark("replay camera: start restore");
            _savestates.RestoreStartState(s, done);
        }

        public CaveState CaveNow() { return new CaveState(Ctx.Bridge.IsInCaves(), Ctx.Bridge.CurrentCaveId()); }

        /// CaveNow, or in a cave door's walk the side it began on: where BackToDoor puts the runner.
        public CaveState CaveSide() { return CaveDoorWalk.On ? new CaveState(MoveWatch.CaveWasIn, MoveWatch.CaveWasId) : CaveNow(); }

        /// The cave's number first, then the message a cave door sends: the
        /// other order loads all 15 cave scenes (bridge, 2026-12-22).
        public string SwitchCave(CaveState to)
        {
            string which = Ctx.Bridge.SetCurrentCave(to.Cave);
            string state = Ctx.Bridge.ForceCaveState(to.InCave);
            return which.Length > 0 ? which + ", " + state : state;
        }

        /// A WATCH pressed while a cave door walks the runner through: the walk is ended and they
        /// stand where it began, on that side's cave state (I-1170). Nothing when none is on. Only
        /// once nothing can refuse the WATCH: it moves them.
        public void BackToDoor()
        {
            Vector3 at;
            Quaternion rot;
            if (!CaveDoorWalk.From(out at, out rot)) return;
            CaveState side = CaveSide();
            Ctx.Practice.Mark("replay camera: back at a cave door");
            string note = CaveDoorWalk.End(Ctx.Bridge);
            string state = Ctx.Bridge.SetCurrentCave(side.Cave);   // the number first, as SwitchCave
            if (Ctx.Bridge.IsInCaves() != side.InCave) state += (state.Length > 0 ? ", " : "") + Ctx.Bridge.ForceCaveState(side.InCave);
            string area = _areas.ForTeleport(at);
            if (area.Length > 0) state += (state.Length > 0 ? ", " : "") + area;
            Ctx.Player.MoveTo(at, Quaternion.Euler(0f, rot.eulerAngles.y, 0f));
            Ctx.Bridge.EndFall();
            Ctx.Bridge.ApplyLook(Ctx.Player.Transform, rot.eulerAngles.y, 0f);
            Ctx.Log.LogInfo("Replay camera: " + note + ", the runner back at the door, " + side.Describe() + (state.Length > 0 ? " - " + state : "") + ".");
        }

        private int _labHold;   // raised when something else moves the runner: HoldForLab lets go

        /// A WATCH with no start state to restore, whose run began in another cave state than the
        /// runner's (tester-1, 2026-12-22: a cave run watched from the surface played under the
        /// open sky): the held runner goes to the run's first place in its cave state, as a Go
        /// moves them (cave, area, fall), so the cave's walls come in around the replay. Nothing
        /// is armed; the replay puts the runner back after. Says what was done, for the log line.
        public string PlaceForReplay(Vector3 at, float yaw, CaveState cave)
        {
            string did, fall;
            if (!MovePlayer(at, yaw, Ctx.Bridge.GetLookPitch(), cave.Cave, true, out did, out fall, true)) return "no player ref";
            // The move reads the cave state off the terrain's height; the run's own state wins.
            if (!CaveNow().Same(cave)) did += (did.Length > 0 ? ", " : "") + SwitchCave(cave);
            if (fall.Length > 0) did += (did.Length > 0 ? ", " : "") + fall;
            return "at (" + at.x.ToString("0.0") + ", " + at.y.ToString("0.0") + ", " + at.z.ToString("0.0") + "), " +
                   CaveNow().Describe() + (did.Length > 0 ? " - " + did : "");
        }

        /// The held items, read before a replay closes a view or restores (I-0353).
        public List<int> HandsNow() { return _savestates == null ? null : _savestates.HandsNow(); }
        public List<string> RememberedHands() { return _savestates == null ? null : _savestates.RememberedHands(); }
        public int RememberHands(List<string> entries) { return _savestates == null ? 0 : _savestates.RememberHands(entries); }

        /// Where the runner stands. In noclip they are landed first: a restore drops noclip
        /// where it is, and the place kept would be in the air or inside a rock. High up, the
        /// place is where noclip began. In a cave door's walk they step back to the door first.
        public Place HerePlace(string why)
        {
            if (OnKeepingPlace != null) OnKeepingPlace(why);
            BackToDoor();
            Place p = new Place();
            p.Position = Ctx.Player.Transform.position;
            p.Yaw = Ctx.Player.Transform.eulerAngles.y;
            p.Pitch = Ctx.Bridge.GetLookPitch();
            p.Cave = CaveNow();
            p.Lab = EndgameLoader.LabLoaded();
            return p;
        }

        /// `hands` (HandsNow) back in the hands where the runner stands, with PutBack's two steps;
        /// the steps' note when they ran at once (no hands to put back), else "" (the put-back logs its own).
        public string HandsBack(List<int> hands, Func<bool, string> beforeEquip, Func<string> afterEquip)
        {
            if (_savestates != null && hands != null) { _savestates.PutHandsBack(hands, beforeEquip, afterEquip); return ""; }
            string now = beforeEquip != null ? beforeEquip(false) : "";
            string after = afterEquip != null ? afterEquip() : "";
            if (after.Length > 0) now += (now.Length > 0 ? ", " : "") + after;
            return now;
        }

        /// The runner back at `p`: cave state first (as a teleport does),
        /// then position and look. Says what was done, for the log line.
        /// `beforeEquip`: run between emptying the hands and filling them (the watcher's item counts,
        /// T-1350); at once when there are no hands to put back. `afterEquip`: once they are filled
        /// (the carried logs, T-1351); right after `beforeEquip` when there are no hands.
        public string PutBack(Place p, Func<bool, string> beforeEquip = null, Func<string> afterEquip = null)
        {
            _labHold++;
            string door = CaveDoorWalk.End(Ctx.Bridge);
            string note = CaveNow().Same(p.Cave) ? "" : SwitchCave(p.Cave);
            if (door.Length > 0) note = door + (note.Length > 0 ? ", " + note : "");
            string area = _areas.ForTeleport(p.Position);
            if (area.Length > 0) note += (note.Length > 0 ? ", " : "") + area;
            if (p.Lab && !EndgameLoader.LabLoaded())
            {
                string lab = EndgameLoader.EnsureLoaded(ReplayWorld.LabAreas);
                if (lab.Length > 0)
                {
                    note += (note.Length > 0 ? ", " : "") + lab;
                    Ctx.Runner.StartCoroutine(HoldForLab(p.Position));
                }
            }
            if (!Ctx.Player.MoveTo(p.Position, Quaternion.Euler(0f, p.Yaw, 0f))) return "no player ref";
            Ctx.Bridge.EndFall();
            Ctx.Bridge.ApplyLook(Ctx.Player.Transform, p.Yaw, p.Pitch);
            string bag = HandsBack(p.Hands, beforeEquip, afterEquip);
            if (bag.Length > 0) note += (note.Length > 0 ? ", " : "") + bag;
            return "at (" + p.Position.x.ToString("0.0") + ", " + p.Position.y.ToString("0.0") + ", " + p.Position.z.ToString("0.0") +
                   "), " + p.Cave.Describe() + (note.Length > 0 ? " - " + note : "");
        }

        /// The lab's floor is not there until its scene is in: held where
        /// they stood till then (as a restore's EndgameFirst does), or till a
        /// teleport, noclip, a restore or a run start has them.
        private IEnumerator HoldForLab(Vector3 at)
        {
            float start = Time.realtimeSinceStartup;
            int hold = _labHold;
            // The trigger starts its load 0.5 s after ForceLoad.
            while (Time.realtimeSinceStartup - start < 30f &&
                   (Time.realtimeSinceStartup - start < 1f || !EndgameLoader.Settled()))
            {
                // A save or a capture only reads him: he is held through it, or he falls.
                if (hold != _labHold || Ctx.Run.Active || (ReplayStartBusy && !_savestates.Capturing)) yield break;
                if (Ctx.Player.Found) Ctx.Player.MoveTo(at, Ctx.Player.Transform.rotation);
                yield return null;
            }
            if (hold == _labHold) Ctx.Bridge.EndFall();
        }
    }
}
