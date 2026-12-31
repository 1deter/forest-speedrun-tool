using System;
using System.Collections;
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
    // follows 17 enemies, 8 land animals, 8 fish or sharks and 16 birds or geese at a time, so a kind gets as many copies as it ever had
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
                for (int c = 0; c < most[k]; c++)
                {
                    string why;
                    ActorReplica r = ActorReplica.Build(kinds[k], out why);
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
                float lit, outAt;
                bool burns = a.BurnAt(t, out lit, out outAt);
                // After the copy is placed: a flame is made where the copy now is.
                r.Burn(burns, t - lit, outAt - t, t < _burnT || t - _burnT > JumpOver || (Time.timeScale == 0f && t != _burnT));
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
            // Flames go to their markers once the bones are posed.
            for (int i = 0; i < n; i++)
            {
                if (!_shown[i] || _on[i] == null) continue;
                if (_on[i].FlamesDue) Pose(i, t);   // a far one too, once: its flames are made where it is now
                _on[i].FollowFlames(_tracks[i], t);
            }
            _burnT = t;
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

        // The replay's time at the last frame flames were set, and the step that is no longer "played on".
        private float _burnT = -1f;
        private const float JumpOver = 0.25f;

        private void Release(int i)
        {
            ActorReplica r = _on[i];
            _on[i] = null;
            if (r == null) return;
            r.Burn(false, 0f, 0f, false);   // its flames go with it: the next one it shows starts its own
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
    // The live enemies out of a replay's way, and back after it (T-1152;
    // decisions.md *Replays: enemies...*, *Live enemies*). They are hidden
    // and frozen where they stand, never removed: the same objects carry
    // on from the same state when the replay ends, so nothing has to
    // respawn. (Removing them - Cheats.NoEnemies + removeAllEnemies,
    // T-1075 - left 8 of a cave's 11 in and lost the other 3 under STAY
    // DEAD: PC 2026-12-22.)
    //
    // The recipe, proved on the PC 2026-12-22 (tester-2's probe, L1 cave
    // with its own 11 and a surface family of 5), for every entry of
    // Scene.MutantControler.activeCannibals and .activeBabies:
    //   1. RestartOnEnable = false on each PlayMakerFSM (true on all the
    //      game's enemy FSMs: with it they start over when switched back)
    //   2. every non-kinematic Rigidbody kinematic (without: 7 of 11 slid
    //      up to 3.4 m)
    //   3. off: Renderers, the Animators, the PlayMakerFSMs, Colliders and
    //      EVERY other MonoBehaviour (with only the movers off,
    //      mutantMeshSwitcher shows the bodies again and coroutines still
    //      carry them)
    //   back in reverse order, each flag to what it was.
    // Switching the whole object off instead restarts the Animator and the
    // FSMs (crouched cannibals stand up and stay up), so it is not used.
    // Two leftovers the probe saw, both handled here: an enemy can still
    // shift (up to 0.27 m), so each root's place is held every frame and
    // put back at the end; and the game switches a far sleeper's FSM back
    // on after a moment, so the parts are held off every frame.
    //
    // The lists are read again twice a second: an enemy the game spawns
    // during the replay is hidden too, and a part that was off at the
    // freeze and that the game has switched on since goes off with the
    // rest (and on again at the end).
    //
    // WATCH restores the spot's start first, and that restore goes on
    // placing enemies after it returns (Modules/SavestateModule's enemy
    // steps after a restore or a load: the captured places a moment
    // later, families rebuilt, sleepers 4.5 s after). While
    // EnemyKeeper.Restoring an enemy only loses its renderers; it is
    // frozen, and its place taken, once the restore is through - so the
    // runner gets the enemies where RESTART would have put them. Until
    // then (1.5 to about 12 s after an in-place restore, longer after a
    // load) they are unseen but live and can move, as every enemy was
    // for the whole of a replay before this; their model switcher
    // (mutantMeshSwitcher, which would show them again) is off too, and
    // their renderers are read again every frame, in Update and once
    // more before the first camera culls (Camera.onPreCull), together
    // with the lists and the members of the families the restore has
    // just rebuilt (EnemyKeeper.RebuiltMembers) and, while the restore
    // runs, whatever the "enemies" pool has out: on the surface the new
    // enemies showed in 719 of 1799 frames of the restore's 5 s (PC
    // 2026-12-22, c1dbc961; the tester's frames - listed, hidden in one
    // frame and shown in the next - point to a script switching them on
    // after Update; being listed late is covered too). (A rebuilt sleeper's
    // own 5 s timer runs on in a switched-off script; what it finds when
    // it fires during the freeze is not probed.)
    //
    // An enemy the game puts back in its pool during the replay (it goes
    // inactive: a cave left behind) is let go at once, every flag as it
    // was and its place untouched; used again, it is a new enemy here.
    //
    // The endgame boss (T-2835, IL reads in its notes; not probed live) is not
    // in those lists in her fight: SceneTracker.EndgameBoss, looked at every frame.
    // The same recipe, but three of her scripts stay on, as they alone
    // neither move her nor hit and switching them would change her:
    // creepyAnimEvents (OnDisable ends the boss music, nothing starts it
    // again; its short timers end a hit), EnemyHealth (on: the blood is
    // wiped, 1 health more) and mutantDayCycle (on: a wake-up 5 s later).
    // EnemyHealth goes on burning her for the few seconds a burn takes, and
    // giving health back, so her health is held and put back to what it was;
    // the burn itself is over after the replay. The colliders of her hits
    // (nine, `weapon...`, live) are left to those timers, else one that was
    // on in the middle of a hit would come back on for good; what she touches
    // meanwhile does no harm (DeathTools skips an enemy's hits in a
    // replay).
    //
    // A burning one's flames are objects of their own in the world, not under it
    // (Game/ActorFire): unseen with it, for the boss and for all (I-1683), and
    // still when the game takes the enemy away first.
    //
    // Not covered: the enemies' FMOD sounds (not listened to on the PC yet). Live
    // animals are Game/ReplayAnimals: not drawn, nothing else (T-2331).
    //
    // A restore in the middle of a replay (StateRestored, from
    // Modules/SavestateModule before it rebuilds or keeps anything) puts
    // them back first: the restored world gets its enemies as they are.
    // The replay ends itself as that restore begins (Restoring).
    // Only ever called from WATCH; nothing here runs outside a replay.
    // ------------------------------------------------------------------
    public static class ReplayEnemies
    {
        private const float SweepEvery = 0.5f;

        private sealed class Hidden
        {
            public GameObject Root;
            public bool Frozen;                                                // false: only its renderers are off yet
            public Vector3 P;
            public Quaternion R;
            public readonly List<object> Fsms = new List<object>();            // Fsm objects whose RestartOnEnable was true
            public readonly List<Rigidbody> Bodies = new List<Rigidbody>();     // were not kinematic
            public readonly List<Renderer> Renderers = new List<Renderer>();    // were on
            public readonly List<Animator> Animators = new List<Animator>();
            public readonly List<MonoBehaviour> FsmParts = new List<MonoBehaviour>();
            public readonly List<Collider> Colliders = new List<Collider>();
            public readonly List<MonoBehaviour> Scripts = new List<MonoBehaviour>();
            public Component[] Fires;                                           // its fire markers, null = not read yet
            public GameObject[] Flame;                                          // the live flame at each
            public Renderer[][] FlameLooks;                                     // what was on of it
            // The boss alone: what the game knows as her hangs under Root, and which of the two moves is not known.
            public Transform Boss;
            public Vector3 BossP;
            public Quaternion BossR;
            public object HealthOf;
            public int Health, HeldAt;
        }

        private const int BurnFloor = 10;   // a burn's tick takes 2 (knowledge: megan-boss)

        /// A flame still in the air whose enemy the game has taken away.
        private sealed class Orphan
        {
            public GameObject Flame;
            public Renderer[] Looks;    // to switch on again; null entries were off
        }

        private static readonly List<Orphan> _orphans = new List<Orphan>();
        private static readonly List<Hidden> _hidden = new List<Hidden>();
        private static readonly List<GameObject> _fresh = new List<GameObject>();
        private static int _cullFrame = -1;
        private static readonly List<GameObject> _failed = new List<GameObject>();   // not tried again this replay
        // Read into again every sweep: while an enemy waits they run every frame (I-0371).
        private static readonly List<MonoBehaviour> _scriptsRead = new List<MonoBehaviour>();
        private static readonly List<Renderer> _renderersRead = new List<Renderer>();
        private static readonly List<Collider> _collidersRead = new List<Collider>();
        private static readonly List<Animator> _animatorsRead = new List<Animator>();
        private static Type _switcherType;   // mutantMeshSwitcher
        private static bool _held;
        private static float _nextSweep;
        private static bool _resolved;
        private static FieldInfo _ctrlField, _activeField, _babiesField;
        private static Func<object> _tracker;                         // Scene.SceneTracker
        private static Func<object, object> _boss;                    // its EndgameBoss
        private static Func<object, int> _health;
        private static Action<object, int> _setHealth;
        private static Type _healthType;
        private static readonly List<Type> _staysOn = new List<Type>();   // of the boss's scripts
        private static PropertyInfo _fsmOf, _restartProp;
        private static FieldInfo _restartField;   // PlayMaker 1.6 (this game): a public field
        private static string _failNote;          // the first enemy that could not be frozen, for the log
        private static bool _fsmTried;
        private static string _why;

        /// The live enemies are hidden and this class's to put back.
        public static bool Holding { get { return _held; } }

        /// Counts the savestate restores, for a replay to notice one.
        public static int Restores;

        /// Called as a restore begins, before it touches the world: the replay
        /// ends itself here (the practice run module), as it does for a restart.
        public static Action Restoring;

        /// What the last Back() gave back of the watcher's animals (-1: none were hidden), for the log.
        public static int LastAnimalsBack = -1;

        public static void StateRestored()
        {
            Restores++;
            if (Restoring != null)
            {
                Restoring();   // catches and logs its own failures
            }
            Back();
        }

        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            try
            {
                Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
                Type ctrl = GameBridge.FindGameType("mutantController");
                _ctrlField = scene != null ? scene.GetField("MutantControler", stat) : null;
                _activeField = ctrl != null ? ctrl.GetField("activeCannibals", inst) : null;
                _babiesField = ctrl != null ? ctrl.GetField("activeBabies", inst) : null;
                _switcherType = GameBridge.FindGameType("mutantMeshSwitcher");
                Type tracker = GameBridge.FindGameType("sceneTracker");
                FieldInfo trackerField = scene != null ? scene.GetField("SceneTracker", stat) : null;
                FieldInfo bossField = tracker != null ? tracker.GetField("EndgameBoss", inst) : null;
                if (trackerField != null && bossField != null)
                {
                    _tracker = FastField.Static<object>(trackerField);
                    _boss = FastField.Instance<object>(bossField);
                }
                _healthType = GameBridge.FindGameType("EnemyHealth");
                FieldInfo health = IntField(_healthType, "Health");
                if (health != null)
                {
                    _setHealth = FastField.InstanceSetter<int>(health);
                    if (_setHealth != null) _health = FastField.Instance<int>(health);
                }
                Type events = GameBridge.FindGameType("creepyAnimEvents"), day = GameBridge.FindGameType("mutantDayCycle");
                if (events != null) _staysOn.Add(events);
                if (day != null) _staysOn.Add(day);
                if (_health != null) _staysOn.Add(_healthType);   // only when her health can be held
                _why = _ctrlField == null || _activeField == null ? "the enemy lists were not found" : null;
            }
            catch (Exception e) { _why = e.GetType().Name + ": " + e.Message; }
        }

        private static FieldInfo IntField(Type t, string name)
        {
            FieldInfo f = t != null ? t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) : null;
            return f != null && f.FieldType == typeof(int) ? f : null;
        }

        // The watcher's own endgame boss, null when there is none.
        private static GameObject Boss()
        {
            object tracker = _tracker != null && _boss != null ? _tracker() : null;
            return tracker as UnityEngine.Object != null ? _boss(tracker) as GameObject : null;
        }

        // `girlMutant(Clone)`, a root of its scene, over the `girl_base` the game knows (game-notes *Megan after a Quick load*).
        private static GameObject RootOf(GameObject boss)
        {
            Transform root = boss.transform.root;
            return root.name.StartsWith("girlMutant", StringComparison.Ordinal) ? root.gameObject : boss;
        }

        private static bool NewBoss()
        {
            GameObject boss = Boss();
            if (boss == null || !boss.activeInHierarchy) return false;
            Transform t = boss.transform;
            for (int i = 0; i < _hidden.Count; i++) if (_hidden[i].Root != null && t.IsChildOf(_hidden[i].Root.transform)) return false;
            for (int i = 0; i < _failed.Count; i++) if (_failed[i] != null && t.IsChildOf(_failed[i].transform)) return false;
            return true;
        }

        // A list's entry that is the boss, or hangs under her: hers is made already, from what the game knows as her.
        private static bool OfTheBoss(GameObject go)
        {
            for (int i = 0; i < _hidden.Count; i++)
                if (_hidden[i].Boss != null && _hidden[i].Root != null && go.transform.IsChildOf(_hidden[i].Root.transform)) return true;
            return false;
        }

        /// Hides every live enemy. Returns what happened, for the log.
        public static string Hide()
        {
            if (_held) return "already hidden";
            Resolve();
            if (_why != null) return "left in (" + _why + ")";
            _held = true;
            Camera.onPreCull += BeforeDraw;
            int failed = Sweep();
            _nextSweep = Time.unscaledTime + SweepEvery;
            bool boss = false;
            for (int i = 0; i < _hidden.Count; i++) if (_hidden[i].Boss != null) boss = true;
            return _hidden.Count + " hidden" + (boss ? " (the boss too)" : "") + (EnemyKeeper.Restoring ? ", frozen once the restore has placed them" : " and frozen") + " for the replay" +
                   (failed > 0 ? ", " + failed + " left in (could not be frozen)" : "");
        }

        /// Every frame of the replay: the hidden stay off and in place, and new ones join them.
        public static void Hold()
        {
            if (!_held) return;
            HoldOrphans();
            bool waiting = false;
            for (int i = _hidden.Count - 1; i >= 0; i--)
            {
                Hidden h = _hidden[i];
                if (h.Root == null) { KeepFlames(h); Show(h); _hidden.RemoveAt(i); continue; }   // the game destroyed it
                if (!h.Root.activeInHierarchy)
                {
                    // The game put it back in its pool (a cave left behind): it is the game's
                    // again, with every flag as it was and no place of ours. Used again later,
                    // it is a new enemy to this class.
                    KeepFlames(h);
                    try { Show(h); } catch (Exception) { }
                    _hidden.RemoveAt(i);
                    continue;
                }
                // The restore is through: frozen now, listed or not. One that died while it
                // waited is in no list any more and would be swept every frame for good (I-0371).
                if (!h.Frozen && !EnemyKeeper.Restoring)
                {
                    try { Veil(h); Freeze(h); }
                    catch (Exception e) { LeaveIn(h, e); continue; }
                }
                if (!h.Frozen) waiting = true;
                try { KeepOff(h); }
                catch (Exception) { }
            }
            // While a restore is placing enemies, and until the last waiting one is frozen, the
            // lists and the waiting enemies' parts are read every frame: a family rebuilt now,
            // or a renderer some script switches on, is not seen for a moment.
            bool everyFrame = waiting || EnemyKeeper.Restoring;
            if (!everyFrame && !NewBoss() && Time.unscaledTime < _nextSweep) return;
            _nextSweep = Time.unscaledTime + SweepEvery;
            Sweep();
        }

        // Once a frame, before the first camera culls: while a restore places enemies, or an
        // enemy waits to be frozen, their scripts still run, and what one switches on or
        // spawns after this class's Update (a coroutine, a LateUpdate) would be drawn for that
        // frame - every frame, if it does so every frame. Frozen enemies need none of this.
        private static void BeforeDraw(Camera cam)
        {
            if (!_held || Time.frameCount == _cullFrame) return;
            _cullFrame = Time.frameCount;
            bool waiting = EnemyKeeper.Restoring;
            for (int i = 0; i < _hidden.Count && !waiting; i++) if (!_hidden[i].Frozen) waiting = true;
            if (!waiting) return;
            try { Sweep(); }
            catch (Exception) { }
        }

        /// Everything back as it was. The number switched back on, -1 when nothing was held.
        public static int Back()
        {
            // The watcher's own animals too (their own class; a run may hide them and no enemy).
            LastAnimalsBack = ReplayAnimals.Back();
            if (!_held) return -1;
            _held = false;
            Camera.onPreCull -= BeforeDraw;
            int n = 0;
            for (int i = _hidden.Count - 1; i >= 0; i--)
            {
                if (_hidden[i].Root != null && _hidden[i].Root.activeInHierarchy) n++;
                try { Show(_hidden[i]); }
                catch (Exception) { }
            }
            for (int i = 0; i < _orphans.Count; i++) SwitchOn(_orphans[i].Looks);
            _orphans.Clear();
            _hidden.Clear();
            _failed.Clear();
            _failNote = null;
            _scriptsRead.Clear();   // no hold on the enemies' parts between replays
            _renderersRead.Clear();
            _collidersRead.Clear();
            _animatorsRead.Clear();
            return n;
        }

        // Hides the list entries not hidden yet. Returns how many failed.
        private static int Sweep()
        {
            int failed = 0;
            try
            {
                object ctrl = _ctrlField.GetValue(null);
                if (ctrl == null || (ctrl is UnityEngine.Object && (UnityEngine.Object)ctrl == null)) return 0;
                GameObject boss = Boss();     // first: the overworld's Megan is in the lists too (by the code)
                if (boss != null && !Take(RootOf(boss), boss.transform, EnemyKeeper.Restoring)) failed++;
                failed += SweepList(_activeField.GetValue(ctrl) as IList);
                if (_babiesField != null) failed += SweepList(_babiesField.GetValue(ctrl) as IList);
                // The families a restore has just rebuilt, straight from their spawners: on
                // the surface the new enemies showed for the restore's 5 s (PC 2026-12-22).
                _fresh.Clear();
                EnemyKeeper.RebuiltMembers(_fresh);
                if (_fresh.Count > 0) failed += SweepList(_fresh);
                // And while a restore places enemies, whatever the "enemies" pool has out: in
                // the frame a family spawns, its members are in no list yet and were drawn
                // once (PC 2026-12-22, 765a07b4: one frame 0.2 s into the replay).
                if (EnemyKeeper.Restoring || AnyWaiting()) failed += SweepList(PoolSpawned());   // waiting: one found only here is frozen too
            }
            catch (Exception) { failed++; }
            return failed;
        }

        private static bool AnyWaiting()
        {
            for (int i = 0; i < _hidden.Count; i++) if (!_hidden[i].Frozen) return true;
            return false;
        }

        /// Enemies the game has out that are neither held here nor failed: the dying, who leave the game's
        /// lists seconds before their body comes. Not to be frozen in the middle of it (Game/ReplayAnimals).
        public static void Unlisted(List<GameObject> into)
        {
            IList pool = _held ? PoolSpawned() : null;
            for (int i = 0; pool != null && i < pool.Count; i++)
            {
                Transform t = pool[i] as Transform;
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                GameObject go = t.gameObject;
                if (Find(go) == null && !_failed.Contains(go) && !OfTheBoss(go)) into.Add(go);
            }
        }

        private static bool _poolBound;
        private static FieldInfo _poolsField, _poolsDict, _spawnedField;
        private static PropertyInfo _poolsProp;
        private static object _pool;

        // PathologicalGames.PoolManager.Pools["enemies"]._spawned: the Transforms the pool has
        // out (as Game/ActorReader reads "creatures"). That a member is in it in the frame it
        // spawns is not read from IL: the PC's surface run is its proof.
        private static IList PoolSpawned()
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            try
            {
                if (!_poolBound)
                {
                    _poolBound = true;
                    Type pm = GameBridge.FindGameType("PathologicalGames.PoolManager");
                    _poolsField = pm != null ? pm.GetField("Pools", any) : null;
                    _poolsProp = pm != null && _poolsField == null ? pm.GetProperty("Pools", any) : null;
                    Type dict = _poolsField != null ? _poolsField.FieldType : _poolsProp != null ? _poolsProp.PropertyType : null;
                    if (dict != null) _poolsDict = dict.GetField("_pools", any);
                }
                if (_poolsDict == null) return null;
                if ((_pool as UnityEngine.Object) == null)
                {
                    _pool = null;
                    object all = _poolsField != null ? _poolsField.GetValue(null) : _poolsProp.GetValue(null, null);
                    IDictionary pools = all != null ? _poolsDict.GetValue(all) as IDictionary : null;
                    if (pools == null || !pools.Contains("enemies")) return null;
                    _pool = pools["enemies"];
                    if ((_pool as UnityEngine.Object) == null) { _pool = null; return null; }
                    _spawnedField = _pool.GetType().GetField("_spawned", any);
                }
                return _spawnedField != null ? _spawnedField.GetValue(_pool) as IList : null;
            }
            catch (Exception) { return null; }
        }

        // A new entry loses its renderers at once. The freeze waits while a savestate restore is
        // still placing enemies (Game/EnemyKeeper.Restoring: it moves them to their captured
        // places a moment after the restore, and sleepers again 4.5 s later) - frozen earlier,
        // they would be pinned to, and left at, places the restore never meant.
        private static int SweepList(IList list)
        {
            if (list == null) return 0;
            int failed = 0;
            bool restoring = EnemyKeeper.Restoring;
            for (int i = 0; i < list.Count; i++)
            {
                GameObject go = list[i] as GameObject;
                if (go == null)
                {
                    Transform tr = list[i] as Transform;   // a pool's list holds Transforms
                    if (tr != null) go = tr.gameObject;
                }
                if (go != null && !OfTheBoss(go) && !Take(go, null, restoring)) failed++;
            }
            return failed;
        }

        // `boss`: of the endgame boss, what the game knows as her; else null. False when it could not be frozen.
        private static bool Take(GameObject go, Transform boss, bool restoring)
        {
            if (!go.activeInHierarchy || _failed.Contains(go)) return true;
            Hidden h = Find(go);
            if (h == null)
            {
                h = new Hidden();
                h.Root = go;
                h.Boss = boss;
                _hidden.Add(h);   // listed before anything is switched, so Back undoes a half-done one
            }
            try
            {
                if (!h.Frozen)
                {
                    Veil(h);
                    if (!restoring) Freeze(h);
                }
                else Late(h);
                return true;
            }
            catch (Exception e)
            {
                LeaveIn(h, e);
                return false;
            }
        }

        // Of the boss, not switched: see the header.
        private static bool StaysOn(Hidden h, MonoBehaviour m)
        {
            return h.Boss != null && _staysOn.Contains(m.GetType());
        }

        private static bool StaysOn(Hidden h, Collider c)
        {
            return h.Boss != null && c.name.StartsWith("weapon", StringComparison.Ordinal);
        }

        // Each flame that burns at it now is unseen; one it has done with is as it was (its pool may give it out again).
        private static void VeilFlames(Hidden h)
        {
            for (int i = 0; h.Fires != null && i < h.Fires.Length; i++)
            {
                GameObject flame = ActorFire.FlameOf(h.Fires[i]);
                if (flame == null) flame = null;                               // a destroyed one too
                if (!ReferenceEquals(flame, h.Flame[i]))
                {
                    ShowFlame(h, i);
                    h.Flame[i] = flame;
                    h.FlameLooks[i] = flame != null ? flame.GetComponentsInChildren<Renderer>(true) : null;
                    for (int k = 0; flame != null && k < h.FlameLooks[i].Length; k++)
                        if (!h.FlameLooks[i][k].enabled) h.FlameLooks[i][k] = null;
                }
                Renderer[] looks = h.FlameLooks[i];
                for (int k = 0; looks != null && k < looks.Length; k++)
                    if (looks[k] != null && looks[k].enabled) looks[k].enabled = false;
            }
        }

        private static void ShowFlame(Hidden h, int i)
        {
            SwitchOn(h.FlameLooks[i]);
            h.FlameLooks[i] = null;
            h.Flame[i] = null;
        }

        private static void SwitchOn(Renderer[] looks)
        {
            for (int k = 0; looks != null && k < looks.Length; k++) if (looks[k] != null) looks[k].enabled = true;
        }

        // The game took the enemy away (a restore sends the old families off a second into the replay): a flame
        // of its lives on by itself for up to 14 s and more, and stays unseen until it goes or the replay ends.
        private static void KeepFlames(Hidden h)
        {
            for (int i = 0; h.Fires != null && i < h.Fires.Length; i++)
            {
                if (!Burns(h.Flame[i]) || h.FlameLooks[i] == null) continue;
                Orphan o = new Orphan();
                o.Flame = h.Flame[i];
                o.Looks = h.FlameLooks[i];
                _orphans.Add(o);
                h.Flame[i] = null;
                h.FlameLooks[i] = null;
            }
        }

        // Also one that hangs on a dead body now: that is not drawn either (Game/ReplayAnimals).
        private static bool Burns(GameObject flame)
        {
            return flame != null && flame.activeInHierarchy;
        }

        private static void HoldOrphans()
        {
            for (int i = _orphans.Count - 1; i >= 0; i--)
            {
                Orphan o = _orphans[i];
                if (!Burns(o.Flame)) { SwitchOn(o.Looks); _orphans.RemoveAt(i); continue; }
                for (int k = 0; k < o.Looks.Length; k++) if (o.Looks[k] != null && o.Looks[k].enabled) o.Looks[k].enabled = false;
            }
        }

        private static void HoldBoss(Hidden h)
        {
            if (h.Boss == null) return;
            if (h.Boss.position != h.BossP) h.Boss.position = h.BossP;
            if (h.Boss.rotation != h.BossR) h.Boss.rotation = h.BossR;
            if (h.HealthOf != null && _health(h.HealthOf) != h.HeldAt) _setHealth(h.HealthOf, h.HeldAt);
        }

        // One that could not be frozen: as it was, seen, and not tried again this replay.
        private static void LeaveIn(Hidden h, Exception e)
        {
            try { Show(h); } catch (Exception) { }
            _hidden.Remove(h);
            _failed.Add(h.Root);
            if (_failed.Count == 1) _failNote = h.Root.name + ": " + e.GetType().Name + ": " + e.Message;
        }

        // PlayMaker is its own assembly and nothing here references it: its members come from
        // the first FSM met. False when this game's PlayMaker has no such switch.
        private static bool FsmMembers(Type fsmType)
        {
            if (_fsmTried) return _restartField != null || _restartProp != null;
            _fsmTried = true;
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo of = fsmType.GetProperty("Fsm", inst);
            if (of == null) return false;
            // PC 2026-12-22: HutongGames.PlayMaker.Fsm.RestartOnEnable is a public FIELD in the
            // game's PlayMaker 1.6.0.0 (PlayMakerFSM.Fsm is a property). Either is taken.
            FieldInfo field = of.PropertyType.GetField("RestartOnEnable", inst);
            if (field != null && field.FieldType != typeof(bool)) field = null;
            PropertyInfo prop = field == null ? of.PropertyType.GetProperty("RestartOnEnable", inst) : null;
            if (prop != null && (prop.PropertyType != typeof(bool) || !prop.CanRead || !prop.CanWrite)) prop = null;
            if (field == null && prop == null) return false;
            _fsmOf = of;
            _restartField = field;
            _restartProp = prop;
            return true;
        }

        private static bool Restart(object fsm)
        {
            return _restartField != null ? (bool)_restartField.GetValue(fsm) : (bool)_restartProp.GetValue(fsm, null);
        }

        private static void SetRestart(object fsm, bool on)
        {
            if (_restartField != null) _restartField.SetValue(fsm, on);
            else if (_restartProp != null) _restartProp.SetValue(fsm, on, null);
        }

        /// The first enemy this replay could not freeze (it is left live and seen), once.
        public static string TakeFailure()
        {
            string note = _failNote;
            _failNote = null;
            return note;
        }

        private static Hidden Find(GameObject go)
        {
            for (int i = 0; i < _hidden.Count; i++) if (ReferenceEquals(_hidden[i].Root, go)) return _hidden[i];
            return null;
        }

        private static void Veil(Hidden h)
        {
            // The script that swaps an enemy's near and far model goes off with the renderers:
            // left on, it shows the body again at once (the PC's probe), and a swap made while
            // waiting would leave both models on at the end.
            h.Root.GetComponentsInChildren<MonoBehaviour>(true, _scriptsRead);
            for (int i = 0; i < _scriptsRead.Count; i++)
            {
                MonoBehaviour m = _scriptsRead[i];
                if (m == null || !m.enabled || !IsSwitcher(m)) continue;
                m.enabled = false;
                if (!h.Scripts.Contains(m)) h.Scripts.Add(m);
            }
            VeilRenderers(h);
            if (h.Fires == null)
            {
                h.Fires = ActorFire.Spawners(h.Root, null) ?? new Component[0];
                h.Flame = new GameObject[h.Fires.Length];
                h.FlameLooks = new Renderer[h.Fires.Length][];
            }
            VeilFlames(h);
        }

        private static bool IsSwitcher(MonoBehaviour m)
        {
            return _switcherType != null ? ReferenceEquals(m.GetType(), _switcherType) : m.GetType().Name == "mutantMeshSwitcher";
        }

        private static void VeilRenderers(Hidden h)
        {
            h.Root.GetComponentsInChildren<Renderer>(true, _renderersRead);
            for (int i = 0; i < _renderersRead.Count; i++)
            {
                Renderer r = _renderersRead[i];
                if (r == null || !r.enabled) continue;
                r.enabled = false;
                if (!h.Renderers.Contains(r)) h.Renderers.Add(r);
            }
        }

        // A part that was off at the freeze and that the game has switched on since goes off
        // like the rest, and on again at the end: the game asked for it.
        private static void Late(Hidden h)
        {
            VeilRenderers(h);
            h.Root.GetComponentsInChildren<Collider>(true, _collidersRead);
            for (int i = 0; i < _collidersRead.Count; i++)
            {
                Collider c = _collidersRead[i];
                if (c == null || !c.enabled || StaysOn(h, c)) continue;
                c.enabled = false;
                if (!h.Colliders.Contains(c)) h.Colliders.Add(c);
            }
            h.Root.GetComponentsInChildren<Animator>(true, _animatorsRead);
            for (int i = 0; i < _animatorsRead.Count; i++)
            {
                Animator a = _animatorsRead[i];
                if (a == null || !a.enabled) continue;
                a.enabled = false;
                if (!h.Animators.Contains(a)) h.Animators.Add(a);
            }
            h.Root.GetComponentsInChildren<MonoBehaviour>(true, _scriptsRead);
            for (int i = 0; i < _scriptsRead.Count; i++)
            {
                MonoBehaviour m = _scriptsRead[i];
                if (m == null || !m.enabled || StaysOn(h, m)) continue;
                m.enabled = false;
                if (!h.Scripts.Contains(m)) h.Scripts.Add(m);
            }
        }

        private static void Freeze(Hidden h)
        {
            Transform t = h.Root.transform;
            h.P = t.position;
            h.R = t.rotation;
            if (h.Boss != null)
            {
                h.BossP = h.Boss.position;
                h.BossR = h.Boss.rotation;
                h.HealthOf = _health != null ? h.Root.GetComponentInChildren(_healthType) : null;
                if (h.HealthOf as UnityEngine.Object == null) h.HealthOf = null;
                else
                {
                    // Held where it is: a burn's tick writes the blood by it. With next to none left a
                    // little higher, so that the burn can't end her under a replay.
                    h.Health = _health(h.HealthOf);
                    h.HeldAt = h.Health > 0 ? Math.Max(h.Health, BurnFloor) : h.Health;
                }
            }
            Veil(h);   // once more: what was switched on during the wait
            MonoBehaviour[] ms = h.Root.GetComponentsInChildren<MonoBehaviour>(true);

            // 1. the FSMs keep their state over the switch
            for (int i = 0; i < ms.Length; i++)
            {
                if (ms[i] == null || ms[i].GetType().Name != "PlayMakerFSM") continue;
                if (!FsmMembers(ms[i].GetType())) throw new MissingMemberException("PlayMakerFSM.Fsm.RestartOnEnable");
                object fsm = _fsmOf.GetValue(ms[i], null);
                if (fsm == null || !Restart(fsm)) continue;
                SetRestart(fsm, false);
                h.Fsms.Add(fsm);
            }
            // 2. nothing slides
            Rigidbody[] bodies = h.Root.GetComponentsInChildren<Rigidbody>(true);
            for (int i = 0; i < bodies.Length; i++)
            {
                if (bodies[i] == null || bodies[i].isKinematic) continue;
                bodies[i].isKinematic = true;
                h.Bodies.Add(bodies[i]);
            }
            // 3. off, in the proved order (the renderers went first, in Veil); only what was on,
            //    so each goes back to what it was
            Animator[] ans = h.Root.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < ans.Length; i++)
                if (ans[i] != null && ans[i].enabled) { ans[i].enabled = false; h.Animators.Add(ans[i]); }
            for (int i = 0; i < ms.Length; i++)
                if (ms[i] != null && ms[i].enabled && ms[i].GetType().Name == "PlayMakerFSM") { ms[i].enabled = false; h.FsmParts.Add(ms[i]); }
            Collider[] cs = h.Root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cs.Length; i++)
                if (cs[i] != null && cs[i].enabled && !StaysOn(h, cs[i])) { cs[i].enabled = false; h.Colliders.Add(cs[i]); }
            for (int i = 0; i < ms.Length; i++)
                if (ms[i] != null && ms[i].enabled && !StaysOn(h, ms[i])) { ms[i].enabled = false; h.Scripts.Add(ms[i]); }   // the FSMs are off already
            h.Frozen = true;
        }

        // What the game switched back on goes off again, and the root stays where it stood.
        private static void KeepOff(Hidden h)
        {
            for (int i = 0; i < h.Renderers.Count; i++) if (h.Renderers[i] != null && h.Renderers[i].enabled) h.Renderers[i].enabled = false;
            for (int i = 0; i < h.Animators.Count; i++) if (h.Animators[i] != null && h.Animators[i].enabled) h.Animators[i].enabled = false;
            for (int i = 0; i < h.FsmParts.Count; i++) if (h.FsmParts[i] != null && h.FsmParts[i].enabled) h.FsmParts[i].enabled = false;
            for (int i = 0; i < h.Colliders.Count; i++) if (h.Colliders[i] != null && h.Colliders[i].enabled) h.Colliders[i].enabled = false;
            for (int i = 0; i < h.Scripts.Count; i++) if (h.Scripts[i] != null && h.Scripts[i].enabled) h.Scripts[i].enabled = false;
            VeilFlames(h);
            if (!h.Frozen) return;   // not placed by its restore yet: no place to hold
            Transform t = h.Root.transform;
            if (t.position != h.P) t.position = h.P;
            if (t.rotation != h.R) t.rotation = h.R;
            HoldBoss(h);
        }

        private static void Show(Hidden h)
        {
            for (int i = 0; h.Fires != null && i < h.Fires.Length; i++) ShowFlame(h, i);
            if (h.Root == null) return;
            if (h.Frozen && h.Root.activeInHierarchy)
            {
                Transform t = h.Root.transform;
                t.position = h.P;
                t.rotation = h.R;
            }
            if (h.Frozen)
            {
                h.HeldAt = h.Health;
                HoldBoss(h);
            }
            for (int i = h.Scripts.Count - 1; i >= 0; i--) if (h.Scripts[i] != null) h.Scripts[i].enabled = true;
            for (int i = h.Colliders.Count - 1; i >= 0; i--) if (h.Colliders[i] != null) h.Colliders[i].enabled = true;
            for (int i = h.FsmParts.Count - 1; i >= 0; i--) if (h.FsmParts[i] != null) h.FsmParts[i].enabled = true;
            for (int i = h.Animators.Count - 1; i >= 0; i--) if (h.Animators[i] != null) h.Animators[i].enabled = true;
            for (int i = h.Renderers.Count - 1; i >= 0; i--) if (h.Renderers[i] != null) h.Renderers[i].enabled = true;
            for (int i = h.Bodies.Count - 1; i >= 0; i--) if (h.Bodies[i] != null) h.Bodies[i].isKinematic = false;
            for (int i = h.Fsms.Count - 1; i >= 0; i--) SetRestart(h.Fsms[i], true);
        }
    }
}
