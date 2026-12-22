using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A replay's enemies on stage (T-1075): the copies (Game/ActorReplica)
    // of the run's recorded actors (Data/ActorTrack), each shown from its
    // first reading until it left, where and how it was.
    //
    // COPIES ARE SHARED: a run can hold 600 actors but the recorder
    // follows 17 at a time, so a kind gets as many copies as it ever had
    // on stage at once (Data/ActorPlay.Kinds), all made when the replay
    // starts (7-18 ms each: a hitch then, none while it plays). An actor
    // takes a free copy of its kind when it comes on, dressed as it
    // looked, and gives it back when it leaves.
    //
    // THE COST A FRAME: every shown copy is moved (cheap); posing is
    // 0.34 ms each, so only the PosedNear nearest the camera are posed
    // every frame and one of the others in turn.
    // ------------------------------------------------------------------
    public sealed class ActorCast
    {
        public const int PosedNear = 5;

        private Attempt _for;
        private List<ActorTrack> _tracks;
        private float[] _gone;
        private ActorReplica[] _on;            // per track: its copy while shown
        private string[] _lookKey;             // per track: the look string taken apart below
        private ActorLookParts[] _look;
        private float[] _dist;
        private bool[] _shown;
        private readonly int[] _near = new int[PosedNear];
        private int _turn;

        private readonly List<ActorReplica> _copies = new List<ActorReplica>();
        private readonly List<bool> _free = new List<bool>();

        // Per animator shape: the float hashes and the pose buffers.
        private int[][] _hashes = new int[0][];
        private AnimLayerState[][] _layers = new AnimLayerState[0][];
        private float[][] _floats = new float[0][];

        public int Copies { get { return _copies.Count; } }
        public int Missing;          // kinds with no prefab here
        public float BuildMs;

        public bool IsFor(Attempt a) { return a != null && ReferenceEquals(_for, a); }

        /// Builds the copies for this run. One log line says what was made.
        public void Set(Attempt src, ManualLogSource log)
        {
            Clear();
            _for = src;
            if (src == null || src.Actors == null || src.Actors.Actors.Count == 0) return;
            ActorSet set = src.Actors;
            _tracks = set.Actors;
            int n = _tracks.Count;
            _gone = new float[n];
            _on = new ActorReplica[n];
            _lookKey = new string[n];
            _look = new ActorLookParts[n];
            _dist = new float[n];
            _shown = new bool[n];
            for (int i = 0; i < n; i++) _gone[i] = _tracks[i].GoneAt;

            int shapes = set.Shapes.Count;
            _hashes = new int[shapes][];
            _layers = new AnimLayerState[shapes][];
            _floats = new float[shapes][];
            for (int s = 0; s < shapes; s++)
            {
                ActorShape sh = set.Shapes[s];
                _hashes[s] = new int[sh.Floats.Length];
                for (int k = 0; k < sh.Floats.Length; k++) _hashes[s][k] = Animator.StringToHash(sh.Floats[k]);
                _layers[s] = new AnimLayerState[Math.Max(0, sh.Layers)];
                _floats[s] = new float[sh.Floats.Length];
            }

            ActorReplica.ReadMaterials();
            List<string> kinds = new List<string>();
            List<int> most = new List<int>();
            ActorPlay.Kinds(_tracks, kinds, most);
            string missing = "";
            for (int k = 0; k < kinds.Count; k++)
            {
                int layers = 0;
                for (int i = 0; i < n; i++)
                    if (_tracks[i].Kind == kinds[k] && _tracks[i].Shape >= 0 && _tracks[i].Shape < shapes)
                        layers = Math.Max(layers, set.Shapes[_tracks[i].Shape].Layers);
                for (int c = 0; c < most[k]; c++)
                {
                    string why;
                    ActorReplica r = ActorReplica.Build(kinds[k], layers, out why);
                    // A copy the strip left a script or collider on could act: never shown.
                    if (r != null && r.Anim == null)
                    {
                        why = "its copy has no animator";
                        r.Destroy();
                        r = null;
                    }
                    else if (r != null && r.Left > 0)
                    {
                        why = r.Left + " component(s) could not be stripped";
                        r.Destroy();
                        r = null;
                    }
                    if (r == null)
                    {
                        Missing++;
                        missing += (missing.Length > 0 ? "; " : "") + kinds[k] + ": " + why;
                        break;
                    }
                    BuildMs += r.BuildMs;
                    _copies.Add(r);
                    _free.Add(true);
                }
            }
            if (log != null)
                log.LogInfo("Replay actors: " + _copies.Count + " copy(ies) for " + n + " recorded actor(s) of " + kinds.Count + " kind(s), " +
                            BuildMs.ToString("0") + " ms" +
                            (missing.Length > 0 ? ". Not shown - " + missing : "") + ".");
        }

        /// The stage at run time `t`, seen from `viewer`.
        public void Show(float t, Vector3 viewer)
        {
            if (_tracks == null || _copies.Count == 0) return;
            int n = _tracks.Count;
            for (int i = 0; i < n; i++)
            {
                ActorTrack a = _tracks[i];
                bool on = t >= a.From && t < _gone[i];
                Vector3 p = Vector3.zero;
                if (on) on = a.PositionAt(t, out p);
                ActorReplica r = _on[i];
                if (r != null && (!on || !r.Alive)) { Release(i); r = null; }
                if (on && r == null) r = Take(i);
                _shown[i] = on && r != null;
                if (!_shown[i]) continue;

                string look = a.Looks.Count == 0 ? a.Look : a.LookAt(t);
                if (!ReferenceEquals(look, _lookKey[i]))
                {
                    _lookKey[i] = look;
                    _look[i] = ActorLookParts.Parse(look);
                }
                r.Dress(look, _look[i]);
                float yaw;
                a.Anim.YawAtTime(t, out yaw);
                r.Place(p, yaw);
                _dist[i] = (p - viewer).sqrMagnitude;
            }

            int near = ActorPlay.Nearest(_dist, _shown, n, _near, PosedNear);
            for (int k = 0; k < near; k++) Pose(_near[k], t);
            // One of the others in turn, so a far one is not frozen.
            for (int step = 0; step < n; step++)
            {
                _turn = (_turn + 1) % n;
                if (!_shown[_turn]) continue;
                bool posed = false;
                for (int k = 0; k < near && !posed; k++) posed = _near[k] == _turn;
                if (posed) continue;
                Pose(_turn, t);
                break;
            }
        }

        private void Pose(int i, float t)
        {
            ActorTrack a = _tracks[i];
            int s = a.Shape;
            if (s < 0 || s >= _layers.Length || !a.Anim.HasPose) return;
            float yaw;
            if (a.Anim.PoseAt(t, _layers[s], _floats[s], out yaw)) _on[i].Pose(_layers[s], _hashes[s], _floats[s]);
        }

        private ActorReplica Take(int i)
        {
            string kind = _tracks[i].Kind;
            for (int c = 0; c < _copies.Count; c++)
            {
                if (!_free[c] || _copies[c].Kind != kind || !_copies[c].Alive) continue;
                _free[c] = false;
                _on[i] = _copies[c];
                _copies[c].Show(true);
                return _copies[c];
            }
            return null;
        }

        private void Release(int i)
        {
            ActorReplica r = _on[i];
            _on[i] = null;
            if (r == null) return;
            r.Show(false);
            int c = _copies.IndexOf(r);
            if (c >= 0) _free[c] = true;
        }

        public void Hide()
        {
            if (_on == null) return;
            for (int i = 0; i < _on.Length; i++) if (_on[i] != null) Release(i);
        }

        public void Clear()
        {
            for (int c = 0; c < _copies.Count; c++) _copies[c].Destroy();
            _copies.Clear();
            _free.Clear();
            _for = null;
            _tracks = null;
            _on = null;
            Missing = 0;
            BuildMs = 0f;
            ActorReplica.Forget();
        }
    }

    // ------------------------------------------------------------------
    // The live enemies out of a replay's way (T-1075). The game's own
    // switch and call, proved on the PC 2026-12-22: Cheats.NoEnemies =
    // true (a static field, nothing saved), then
    // mutantController.removeAllEnemies() (a coroutine): 13 cannibals and
    // 6 babies gone within a second, none back in 21 s. The switch goes
    // back to what it was when the replay ends; the enemies themselves
    // do not come back by themselves, only with a later restore or load
    // that rebuilds enemies (a cave start state and STAY DEAD rebuild
    // none: hence off by default, Modules/PracticeRunModule.Actors).
    // Only ever called from WATCH.
    //
    // A restore in the middle of a replay (StateRestored, from
    // Modules/SavestateModule before it rebuilds anything) lets go first:
    // with the switch held the restore would bring no enemy back
    // (EnemyKeeper.CannotRebuild). The replay sees Restores move and
    // leaves the restored world alone.
    //
    // A game that already has the switch on (Peaceful, Creative with
    // enemies off) is not touched: the few live cave enemies it can still
    // hold (game-notes) stay in the replay, because nothing would bring
    // them back after it (an in-place restore rebuilds no enemy while the
    // game has them off).
    // ------------------------------------------------------------------
    public static class ReplayEnemies
    {
        private static bool _held;

        /// The live enemies are out and the switch is this class's to put back.
        public static bool Holding { get { return _held; } }

        /// Counts the savestate restores, for a replay to notice one.
        public static int Restores;

        public static void StateRestored()
        {
            Restores++;
            Back();
        }

        /// Returns what happened, for the log.
        public static string Out()
        {
            if (_held) return "already out";
            try
            {
                const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                Type cheats = GameBridge.FindGameType("Cheats");
                PropertyInfo no = cheats != null ? cheats.GetProperty("NoEnemies", stat) : null;
                if (no == null || !no.CanRead || !no.CanWrite) return "left in (Cheats.NoEnemies not found)";
                if ((bool)no.GetValue(null, null)) return "left as they are (this game has enemies off)";

                Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
                FieldInfo ctrlField = scene != null ? scene.GetField("MutantControler", stat) : null;
                MonoBehaviour ctrl = ctrlField != null ? ctrlField.GetValue(null) as MonoBehaviour : null;
                MethodInfo remove = ctrl != null ? ctrl.GetType().GetMethod("removeAllEnemies", inst, null, Type.EmptyTypes, null) : null;
                if (remove == null) return "left in (removeAllEnemies not found)";

                no.SetValue(null, true, null);
                _held = true;
                System.Collections.IEnumerator run = remove.Invoke(ctrl, null) as System.Collections.IEnumerator;
                if (run != null) ctrl.StartCoroutine(run);
                return "taken out for the replay";
            }
            catch (Exception e) { return "left in (" + e.GetType().Name + ": " + e.Message + ")"; }
        }

        /// The switch back to off. True when this had set it.
        public static bool Back()
        {
            if (!_held) return false;
            _held = false;
            try
            {
                Type cheats = GameBridge.FindGameType("Cheats");
                PropertyInfo no = cheats != null ? cheats.GetProperty("NoEnemies", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
                if (no != null && no.CanWrite) no.SetValue(null, false, null);
            }
            catch (Exception) { }
            return true;
        }
    }
}
