using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// An actor's position from T on: P + V per second (dead reckoning,
    /// as the player's animator floats).
    public struct ActorPosKey
    {
        public float T;
        public Vector3 P, V;
    }

    /// Something about an actor at T: its health (Value), its animator's
    /// speed (Value = speed x 1000), dead, gone.
    public struct ActorMark
    {
        public const string Health = "hp";
        public const string Speed = "speed";
        public const string Dead = "dead";
        public const string Gone = "gone";

        public float T;
        public string What;
        public int Value;
    }

    /// An actor's look from T on (see ActorTrack.Look).
    public struct ActorLook
    {
        public float T;
        public string Look;
    }

    /// A breakable that broke during the run (a cave panel). Index is its
    /// place in the game's own list (-1 unknown); By is who stood within
    /// reach: a recorded actor's id, ByPlayer or ByUnknown.
    public struct WorldBreak
    {
        public const string Panel = "panel";
        public const int ByUnknown = -1;
        public const int ByPlayer = -2;

        public float T;
        public string Kind;
        public Vector3 P;
        public int Index;
        public int By;
    }

    /// One live actor as the game side read it this frame (Game/ActorReader
    /// owns and reuses these: nothing allocates per reading). Key is its
    /// identity while it lives (an instance id); Kind and Look are set when
    /// it is first seen. Anim holds the layers every frame and, on the
    /// 30 Hz tick, the floats and the yaw; P and Health are read on that
    /// tick too (Health NoHealth = not readable).
    public sealed class ActorSample
    {
        public const int NoHealth = int.MinValue;

        public int Key;
        public string Kind = "";
        public string Look = "";
        public Vector3 P;
        public int Health = NoHealth;
        /// Animator.speed (a cannibal's was 1.2, PC 2026-12-22): the
        /// playback needs it to replay a crossfade at the right length.
        public float Speed = 1f;
        public readonly AnimSnapshot Anim = new AnimSnapshot();
    }

    /// Asked every frame of a running run: the actors near the player now.
    /// `full` = the 30 Hz position tick (floats, yaw, position, health are
    /// fresh); otherwise only the animator layers are. Returns how many of
    /// `samples` are filled; the array is the reader's own.
    public delegate int ActorSource(bool full, out ActorSample[] samples);

    /// One recorded actor: who it was and its tracks from From on.
    public sealed class ActorTrack
    {
        /// A kind starting with this is the endgame boss (never dropped for
        /// distance, and the cap keeps room for it).
        public const string BossPrefix = "boss:";
        /// A kind starting with this is an animal ("animal:deerGo"): it has
        /// its own, smaller share of the cap (ActorSet.AnimalKeys), so the
        /// wildlife of a long run cannot use up the enemies' keys.
        public const string AnimalPrefix = "animal:";

        public int Id;
        public string Kind = "";
        /// How it looked when first seen with a renderer on (Game/ActorReader
        /// writes it: "2;scale;renderer=material[@tint],..;n:weights", each
        /// shown renderer by name); the playback dresses a copy from it.
        /// Looks holds what it changed to later (the far model giving way
        /// to the full one, a burnt skin, the boss growing).
        public string Look = "";
        public readonly List<ActorLook> Looks = new List<ActorLook>();
        public float From;
        /// The animator's shape (ActorSet.Shapes); -1 = none recorded.
        public int Shape = -1;
        /// Layers, floats and the yaw (held items unused). Never null.
        public AnimTrack Anim = new AnimTrack(0, null);
        public readonly List<ActorPosKey> Pos = new List<ActorPosKey>();
        public readonly List<ActorMark> Marks = new List<ActorMark>();

        // Recording.
        internal Vector3 PrevP;
        internal float PrevT = -1f;
        internal Vector3 Prev2P;      // the reading before PrevP
        internal float Prev2T = -1f;
        internal bool PrevLate;       // the last reading came after a gap over LongGap
        internal int LastHealth = ActorSample.NoHealth;
        internal int LastSpeed = 1000;
        internal string LastLook;
        internal bool Dead;
        internal int Seen;
        internal int Counted;

        public bool Boss { get { return Kind.StartsWith(BossPrefix, StringComparison.Ordinal); } }
        internal bool IsBoss;   // Boss, read once when the recording opens the track
        internal bool IsAnimal;

        public int KeyCount
        {
            get { return Pos.Count + Marks.Count + Looks.Count + Anim.LayerKeys.Count + Anim.FloatKeys.Count + Anim.YawKeys.Count; }
        }

        /// When it left (its gone mark); float.MaxValue while it never did.
        public float GoneAt
        {
            get
            {
                for (int i = Marks.Count - 1; i >= 0; i--)
                    if (Marks[i].What == ActorMark.Gone) return Marks[i].T;
                return float.MaxValue;
            }
        }

        /// When it died; float.MaxValue = it did not.
        public float DeadAt
        {
            get
            {
                for (int i = 0; i < Marks.Count; i++)
                    if (Marks[i].What == ActorMark.Dead) return Marks[i].T;
                return float.MaxValue;
            }
        }

        /// In the replay at t: from its first reading until it left.
        public bool ShownAt(float t)
        {
            return t >= From && t < GoneAt;
        }

        /// How it looked at t: the last change at or before, else Look.
        public string LookAt(float t)
        {
            string look = Look;
            for (int i = 0; i < Looks.Count && Looks[i].T <= t; i++) look = Looks[i].Look;
            return look;
        }

        /// Its animator's speed at t (1 until a reading said otherwise).
        public float SpeedAt(float t)
        {
            float speed = 1f;
            for (int i = 0; i < Marks.Count && Marks[i].T <= t; i++)
                if (Marks[i].What == ActorMark.Speed) speed = Marks[i].Value / 1000f;
            return speed;
        }

        /// Its health at t (the last reading at or before); false = none read.
        public bool HealthAt(float t, out int health)
        {
            health = 0;
            bool any = false;
            for (int i = 0; i < Marks.Count && Marks[i].T <= t; i++)
            {
                if (Marks[i].What != ActorMark.Health) continue;
                health = Marks[i].Value;
                any = true;
            }
            return any;
        }

        /// One position reading (the 30 Hz tick): a key when the playback's
        /// own advance from the last key would be off by more than
        /// ActorSet.PosThreshold, or when a moving actor's last key is about
        /// to stop advancing (AnimTrack.MaxExtrapolate). Values are kept at
        /// file precision, so the recorder predicts with exactly what a
        /// reader gets.
        public void AddPosition(float t, Vector3 p)
        {
            // The speed over the last two readings (about 67 ms), not one: a reading whose
            // time and place are a frame apart (a slow frame) is then half as wrong, and a
            // key never stores the speed of a single uneven tick (PC 2026-12-22: 8 m/s and
            // 45 m/s keyed for a cannibal running 13).
            bool two = Prev2T >= 0f;
            float dt = two ? t - Prev2T : PrevT >= 0f ? t - PrevT : 0f;
            Vector3 v = dt > 0f ? (p - (two ? Prev2P : PrevP)) * (1f / dt) : Vector3.zero;
            // The first reading after a freeze (no reading for LongGap): where it went in
            // that time is known, which way it goes now is not. The travel over the freeze
            // is an average: a boss that turned back in one was keyed at 4 m/s the old way
            // and its copy ran on 0.89 m before the next key pulled it back (PC 2026-12-22,
            // I-0386). Such a key stands still, and the reading before the freeze is not
            // used for the next speed either: one tick later the key has the new way.
            // When the next reading is late too (two long frames in a row, or a game
            // under 7 fps) the travel since the last reading is the best there is: a
            // second standing key would leave the copy a whole gap behind.
            bool late = PrevT >= 0f && t - PrevT > LongGap;
            bool afterFreeze = late && !PrevLate;
            if (afterFreeze) v = Vector3.zero;
            else if (late)
            {
                v = (p - PrevP) * (1f / (t - PrevT));
                // The freeze's own key, if that reading was keyed, stood still for a tick
                // that turned out to be a second long frame: it gets this travel too, or
                // the copy would stand through the gap and snap at its end.
                if (Pos.Count > 0 && Pos[Pos.Count - 1].T == ActorSet.KeyTime(PrevT))
                {
                    ActorPosKey fk = Pos[Pos.Count - 1];
                    fk.V = new Vector3(ActorSet.Q(v.x, 100f), ActorSet.Q(v.y, 100f), ActorSet.Q(v.z, 100f));
                    Pos[Pos.Count - 1] = fk;
                }
            }
            PrevLate = late;
            Prev2P = PrevP;
            Prev2T = late ? -1f : PrevT;
            PrevP = p;
            PrevT = t;
            if (Pos.Count > 0)
            {
                ActorPosKey last = Pos[Pos.Count - 1];
                // A moving actor gets a new key just before the last one's advance runs out
                // (AnimTrack.MaxExtrapolate): left to run out, the copy stood still for a tick
                // and then jumped a tick's travel, 43 cm at a run, once a second (T-1171).
                bool runsOut = t - last.T > AnimTrack.MaxExtrapolate - EarlyKey && last.V.sqrMagnitude > 0.0001f;
                Vector3 off = At(last, t) - p;
                if (!runsOut && off.sqrMagnitude <= ActorSet.PosThreshold * ActorSet.PosThreshold) return;
            }
            ActorPosKey k;
            k.T = ActorSet.KeyTime(t);
            k.P = new Vector3(ActorSet.Q(p.x, 1000f), ActorSet.Q(p.y, 1000f), ActorSet.Q(p.z, 1000f));
            k.V = new Vector3(ActorSet.Q(v.x, 100f), ActorSet.Q(v.y, 100f), ActorSet.Q(v.z, 100f));
            Pos.Add(k);
        }

        private static Vector3 At(ActorPosKey k, float t)
        {
            float d = t - k.T;
            if (d <= 0f) return k.P;
            return k.P + k.V * Math.Min(d, AnimTrack.MaxExtrapolate);
        }

        /// No position reading for this long (readings come every 33 ms) = a freeze while recording.
        public const float LongGap = 0.15f;

        private const float SmoothOver = 0.25f;
        // A moving actor's next key comes this long before the last one's advance runs out: more
        // than the longest gap between two readings (a 33 ms tick and a slow frame of 100 ms),
        // or a slow frame put the key after the stop and the copy ran ahead, then stood.
        private const float EarlyKey = 0.15f;
        private const float FreezeMost = 0.5f;      // seconds: a longer gap between keys is no freeze
        private const float FreezeSpeedCap = 30f;   // m/s (the boss ran 21.9)
        private const float JumpWindow = 0.15f;     // seconds of its own speed a step may be and still be eased
        private const float JumpSpeedCap = 20f;     // m/s: a teleport's "speed" does not make it a slide

        /// Where it was at t (before its first key: that key). False when
        /// no position was recorded.
        public bool PositionAt(float t, out Vector3 p)
        {
            p = Vector3.zero;
            if (Pos.Count == 0) return false;
            int lo = 0, hi = Pos.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Pos[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            int at = lo > 0 ? lo - 1 : 0;
            p = At(Pos[at], t);
            // Towards the next key the step it would make is taken up evenly over the last
            // SmoothOver seconds (the whole way when the keys are closer), so the figure does
            // not jump by the tolerance or more at every key. The recorder only promises the
            // extrapolation stays within the tolerance; a walker's runs out after
            // AnimTrack.MaxExtrapolate, where it would stop and then jump 15 to 19 cm.
            if (at + 1 < Pos.Count && t > Pos[at].T)
            {
                float span = Pos[at + 1].T - Pos[at].T;
                Vector3 step = Pos[at + 1].P - At(Pos[at], Pos[at + 1].T);
                float small = 3f * ActorSet.PosThreshold;
                // A step no bigger than its own speed explains is a change of speed
                // between two readings (a stop, a start, a turn back, a slow frame): taken
                // up evenly too, or the copy ran on at the old speed and made the whole
                // difference up in one frame (PC 2026-12-22: 0.3 to 0.95 m).
                float fast = Math.Min(JumpSpeedCap, Math.Max(Pos[at].V.magnitude, Pos[at + 1].V.magnitude));
                float most = Math.Max(small, fast * JumpWindow);
                bool eased = step.sqrMagnitude <= most * most;
                // And over a freeze of the game while recording (no reading for 160 ms or
                // more) the copy ran straight on and snapped back, the boss 0.8 to 4.6 m
                // (the same day). So also when the second key, up to FreezeMost later, is
                // somewhere the actor could have got to at the first key's speed, whichever
                // way it turned. Anything else is a real jump (placed somewhere else; one
                // that stood and is metres away): it stays a jump.
                if (!eased && span <= FreezeMost)
                {
                    float reach = Math.Min(FreezeSpeedCap, Pos[at].V.magnitude) * span + small;
                    eased = (Pos[at + 1].P - Pos[at].P).sqrMagnitude <= reach * reach;
                }
                if (eased)
                {
                    float over = Math.Min(span, SmoothOver);
                    float into = t - (Pos[at + 1].T - over);
                    if (over > 0f && into > 0f) p += step * (into / over);
                }
            }
            return true;
        }
    }

    /// An animator's layer count and float parameter names, shared by every
    /// actor with that animator (a line once, not per actor).
    public sealed class ActorShape
    {
        public int Layers;
        public string[] Floats = new string[0];

        public bool Is(int layers, string[] floats)
        {
            if (layers != Layers || floats == null || floats.Length != Floats.Length) return false;
            if (ReferenceEquals(floats, Floats)) return true;
            for (int i = 0; i < floats.Length; i++) if (floats[i] != Floats[i]) return false;
            return true;
        }
    }

    // ------------------------------------------------------------------
    // Everyone but the player in a run (T-1074; docs/decisions.md *Replays:
    // enemies, animals, the boss and breakables*): the cannibals near the
    // runner and the endgame boss as tracks of changes - position, yaw and
    // animator state by dead reckoning, as the player's arms (AnimTrack) -
    // and the moment each breakable broke. Animals near the runner too
    // (kind "animal:<prefab>", T-1151), within their own share of the cap.
    // The replay poses copies without AI from it (T-1075).
    //
    // Own lines in the .run, which older readers and the site skip:
    //
    //   xs|<shape>|<layers>|<float name>|...   an animator's shape
    //   x|<id>|<t>|<kind>|<shape>|<look>       an actor from t on (shape -1: no animator)
    //   xp|<id>|<t>|<x>|<y>|<z>|<vx>|<vy>|<vz> its position from t on
    //   xk|<id>|<t>|<layer>|...                a layer from t on (as ak)
    //   xf|<id>|<t>|<i>=<v>:<r>|...            floats from t on (as af)
    //   xy|<id>|<t>|<yaw>|<rate>               its yaw from t on (as ay)
    //   xe|<id>|<t>|<what>[|<value>]           hp (value) / speed (x 1000) / dead / gone
    //   xl|<id>|<t>|<look>                     its look changed (after all actors)
    //   xfull|<t>                              the cap was reached at t
    //   w|<t>|<kind>|<x>|<y>|<z>|<index>|<by>  a breakable broke
    //
    // Enemies are recorded for the whole run (author, 2026-12-22, T-1233).
    // The cap is only a stop against a recording that eats the game's
    // memory: MaxKeys keys, about five hours of six fighting cannibals, of
    // which BossReserve are the boss's alone (her fight is the run's end;
    // the forest must not use them up).
    // ------------------------------------------------------------------
    public sealed class ActorSet
    {
        // Tolerances and caps, set from three recorded fights (PC 2026-12-22, T-1171): at the
        // arms' tolerances six fighting cannibals made 415 keys a second and filled the old
        // 30,000 in 72 s. Re-keyed at these the same fights make about 40 % of the keys (45 % of the bytes).
        public const float PosThreshold = 0.12f;
        /// An actor's animator: normalised time / weight / fade progress, a float as a share
        /// of its own size (AnimTrack.FloatTolScales), the yaw in degrees.
        public const float LayerTol = 0.05f;
        public const float FloatTol = 0.02f;
        public const float YawTol = 2f;
        public const int MaxKeys = 3000000;
        public const int BossReserve = 100000;
        public const int MaxActors = 10000;
        /// Ids past MaxActors that only the boss may take (her objects
        /// over a fight), so a long run's forest cannot shut her out.
        public const int BossActors = 8;
        /// The animals' share: keys of the cap, and tracks of MaxActors.
        public const int AnimalKeys = 1000000;
        public const int AnimalActors = 7000;
        /// What a file may claim: shapes, and an animator's layers / floats.
        public const int MaxShapes = 64;
        public const int MaxLayers = 32;
        public const int MaxFloats = 128;
        /// Look changes kept per actor.
        public const int MaxLooks = 1000;
        public const int MaxBreaks = 5000;
        /// A break is "by" whoever stood within this of it.
        public const float BreakReach = 4f;

        public readonly List<ActorShape> Shapes = new List<ActorShape>();
        public readonly List<ActorTrack> Actors = new List<ActorTrack>();
        public readonly List<WorldBreak> Breaks = new List<WorldBreak>();

        // This recording's own limits (the constants; a test sets them low).
        public int KeyLimit = MaxKeys, BossShare = BossReserve, ActorLimit = MaxActors, AnimalKeyLimit = AnimalKeys, AnimalLimit = AnimalActors, LookLimit = MaxLooks;

        /// When the cap stopped the recording (-1 = it did not).
        public float FullAt = -1f;

        // Recording: the actors being followed, by their live key.
        private readonly Dictionary<int, ActorTrack> _live = new Dictionary<int, ActorTrack>();
        private readonly List<ActorTrack> _open = new List<ActorTrack>();
        private readonly List<int> _openKeys = new List<int>();
        private int _tick;
        private int _keys, _otherKeys, _animalKeys, _animals;
        private bool _animalsFull;

        public bool Empty { get { return Actors.Count == 0 && Breaks.Count == 0; } }

        /// The animals' share ran out in this recording (they stopped; the enemies went on).
        public bool AnimalsFull { get { return _animalsFull || _animalKeys >= AnimalKeyLimit || _animals >= AnimalLimit; } }

        /// Keys kept so far (every actor's).
        public int Keys { get { return _keys; } }

        // --- recording -------------------------------------------------------

        /// One reading of the live actors. Every frame: the animator layers
        /// of those already followed. On the 30 Hz tick (`full`): new actors
        /// start, floats / yaw / position / health are keyed where they
        /// changed, and one that is no longer read is marked gone.
        public void Add(float t, ActorSample[] samples, int n, bool full)
        {
            if (full) _tick++;
            for (int i = 0; i < n && samples != null; i++)
            {
                ActorSample s = samples[i];
                if (s == null) continue;
                ActorTrack a;
                if (!_live.TryGetValue(s.Key, out a))
                {
                    if (!full) continue;
                    a = Open(t, s);
                    if (a == null) continue;
                }
                if (full) a.Seen = _tick;
                if (!Room(a)) continue;

                if (s.Anim.Layers > 0 && a.Anim.Fits(s.Anim)) a.Anim.AddLayers(t, s.Anim);
                if (full)
                {
                    if (a.Anim.Floats.Length == s.Anim.Floats.Length) a.Anim.AddFloats(t, s.Anim);
                    else a.Anim.AddYaw(t, s.Anim.Yaw);
                    a.AddPosition(t, s.P);
                    // The look can come late (a far cannibal has no renderer on).
                    if (!ReferenceEquals(s.Look, a.LastLook) && !string.IsNullOrEmpty(s.Look) && s.Look != a.LastLook)
                    {
                        a.LastLook = s.Look;
                        if (a.Look.Length == 0) a.Look = s.Look;
                        else
                        {
                            ActorLook l;
                            l.T = KeyTime(t); l.Look = s.Look;
                            // At the cap the last change is replaced: one that flips between
                            // its far and full model never ends on a stale look.
                            if (a.Looks.Count < LookLimit) a.Looks.Add(l);
                            else a.Looks[a.Looks.Count - 1] = l;
                        }
                    }
                    int speed = (int)Math.Round(s.Speed * 1000f);
                    if (speed != a.LastSpeed) { a.LastSpeed = speed; Mark(a, t, ActorMark.Speed, speed); }
                    if (s.Health != ActorSample.NoHealth && s.Health != a.LastHealth)
                    {
                        a.LastHealth = s.Health;
                        Mark(a, t, ActorMark.Health, s.Health);
                        if (s.Health <= 0 && !a.Dead) { a.Dead = true; Mark(a, t, ActorMark.Dead, 0); }
                    }
                }
                Count(a);
            }
            if (full)
            {
                for (int i = _open.Count - 1; i >= 0; i--)
                    if (_open[i].Seen != _tick) Close(i, t);
            }
            // The cap: whoever may keep no more keys leaves now, so the
            // replay does not hold a figure frozen to the run's end.
            if (FullAt >= 0f || _animalsFull)
            {
                for (int i = _open.Count - 1; i >= 0; i--)
                    if (!Room(_open[i])) Close(i, t);
            }
        }

        /// The run ended at t: nobody is followed any more (no gone marks -
        /// an actor there at the end stays to the end).
        public void End()
        {
            _live.Clear();
            _open.Clear();
            _openKeys.Clear();
        }

        private ActorTrack Open(float t, ActorSample s)
        {
            string kind = s.Kind ?? "";
            bool boss = kind.StartsWith(ActorTrack.BossPrefix, StringComparison.Ordinal);
            bool animal = !boss && kind.StartsWith(ActorTrack.AnimalPrefix, StringComparison.Ordinal);
            // The animals' share is used up: no more of them, the enemies go on.
            if (animal && (_animalKeys >= AnimalKeyLimit || _animals >= AnimalLimit)) return null;
            if (Actors.Count >= ActorLimit + (boss ? BossActors : 0) || !Room(boss)) { Full(t); return null; }
            if (animal) _animals++;
            // An animator past what a file may hold is followed without it.
            if (s.Anim.Layers > MaxLayers || s.Anim.Floats.Length > MaxFloats) return OpenBare(t, s, kind, boss, animal);
            ActorTrack a = new ActorTrack();
            a.Id = Actors.Count;
            a.Kind = kind;
            a.Look = s.Look ?? "";
            a.LastLook = a.Look;
            a.From = KeyTime(t);
            a.IsBoss = boss;
            a.IsAnimal = animal;
            a.Shape = ShapeFor(s.Anim);
            if (a.Shape >= 0) a.Anim = new AnimTrack(Shapes[a.Shape].Layers, Shapes[a.Shape].Floats);
            Loosen(a.Anim);
            Actors.Add(a);
            _live[s.Key] = a;
            _open.Add(a);
            _openKeys.Add(s.Key);
            return a;
        }

        // An actor is keyed more loosely than the player's arms (the constants above).
        private static void Loosen(AnimTrack anim)
        {
            anim.LayerTol = LayerTol;
            anim.FloatTol = FloatTol;
            anim.FloatTolScales = true;
            anim.YawTol = YawTol;
        }

        // Place, yaw and marks only (its animator is too big for the file).
        private ActorTrack OpenBare(float t, ActorSample s, string kind, bool boss, bool animal)
        {
            ActorTrack a = new ActorTrack();
            a.Id = Actors.Count;
            a.Kind = kind;
            a.Look = s.Look ?? "";
            a.LastLook = a.Look;
            a.From = KeyTime(t);
            a.IsBoss = boss;
            a.IsAnimal = animal;
            Loosen(a.Anim);
            Actors.Add(a);
            _live[s.Key] = a;
            _open.Add(a);
            _openKeys.Add(s.Key);
            return a;
        }

        private void Close(int open, float t)
        {
            ActorTrack a = _open[open];
            Mark(a, t, ActorMark.Gone, 0);
            Count(a);
            _live.Remove(_openKeys[open]);
            _open.RemoveAt(open);
            _openKeys.RemoveAt(open);
        }

        private int ShapeFor(AnimSnapshot s)
        {
            if (s.Layers <= 0) return -1;
            for (int i = 0; i < Shapes.Count; i++)
                if (Shapes[i].Is(s.Layers, s.FloatNames)) return i;
            if (Shapes.Count >= MaxShapes) return -1;
            ActorShape sh = new ActorShape();
            sh.Layers = s.Layers;
            sh.Floats = s.FloatNames ?? new string[0];
            Shapes.Add(sh);
            return Shapes.Count - 1;
        }

        /// False once this actor may keep no more keys: the whole cap, or
        /// for anyone but the boss the part that is not hers.
        private bool Room(ActorTrack a)
        {
            if (a.IsAnimal && _animalKeys >= AnimalKeyLimit) return false;
            return Room(a.IsBoss);
        }

        private bool Room(bool boss)
        {
            if (_keys >= KeyLimit) return false;
            return boss || _otherKeys < KeyLimit - BossShare;
        }

        private void Count(ActorTrack a)
        {
            int now = a.KeyCount;
            int d = now - a.Counted;
            if (d == 0) return;
            a.Counted = now;
            _keys += d;
            if (!a.IsBoss) _otherKeys += d;
            if (a.IsAnimal) _animalKeys += d;
            if (Room(a)) return;
            // An animal past the animals' share leaves; that is not the recording's cap.
            if (a.IsAnimal && Room(false)) _animalsFull = true;
            else Full(a.PrevT >= 0f ? a.PrevT : a.From);
        }

        private void Full(float t)
        {
            if (FullAt < 0f) FullAt = KeyTime(t);
        }

        private static void Mark(ActorTrack a, float t, string what, int value)
        {
            ActorMark m;
            m.T = KeyTime(t); m.What = what; m.Value = value;
            a.Marks.Add(m);
        }

        /// A breakable broke now. `player` is where the runner stood; By is
        /// the nearest followed actor within BreakReach, else the player
        /// within it, else unknown. False when the list is full.
        public bool AddBreak(float t, string kind, Vector3 p, int index, Vector3 player)
        {
            if (Breaks.Count >= MaxBreaks) return false;
            WorldBreak b;
            b.T = KeyTime(t);
            b.Kind = string.IsNullOrEmpty(kind) ? WorldBreak.Panel : kind;
            b.P = p;
            b.Index = index;
            b.By = WorldBreak.ByUnknown;
            float best = BreakReach * BreakReach;
            for (int i = 0; i < _open.Count; i++)
            {
                if (_open[i].PrevT < 0f || _open[i].Dead || _open[i].IsAnimal) continue;   // a rabbit breaks no panel
                float d = (_open[i].PrevP - p).sqrMagnitude;
                if (d > best) continue;
                best = d;
                b.By = _open[i].Id;
            }
            if (b.By == WorldBreak.ByUnknown && (player - p).sqrMagnitude <= BreakReach * BreakReach) b.By = WorldBreak.ByPlayer;
            Breaks.Add(b);
            return true;
        }

        /// A key's time in the file's milliseconds, rounded down (AnimTrack's rule).
        internal static float KeyTime(float t)
        {
            return (float)(Math.Floor(t * 1000.0 + 1e-4) / 1000.0);
        }

        internal static float Q(float v, float scale)
        {
            return (float)(Math.Round(v * scale) / scale);
        }

        // --- a look's names -------------------------------------------------------

        /// A renderer's or material's name as a look holds it: none of the
        /// characters a look or a run line is split on, no " (Instance)" tail.
        public static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            const string tail = " (Instance)";
            while (name.EndsWith(tail, StringComparison.Ordinal)) name = name.Substring(0, name.Length - tail.Length);
            StringBuilder sb = null;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool bad = c == '|' || c == ';' || c == ',' || c == '=' || c == '@' || c == '#' || c == ':' || c < ' ';
                if (!bad) { if (sb != null) sb.Append(c); continue; }
                if (sb == null) sb = new StringBuilder(name, 0, i, name.Length);
                sb.Append(' ');
            }
            return (sb != null ? sb.ToString() : name).Trim();
        }

        /// The key of each renderer of a body, from their names in Unity's
        /// order: the clean name, and "#k" after it for the k-th more with
        /// the same name. The recorder (a live body) and the replay (a copy
        /// of the prefab) both make them, so a renderer one of the two lacks
        /// shifts nothing but others of its own name.
        public static string[] RendererKeys(string[] names)
        {
            string[] keys = new string[names.Length];
            Dictionary<string, int> seen = new Dictionary<string, int>();
            for (int i = 0; i < names.Length; i++)
            {
                string name = CleanName(names[i]);
                int k;
                seen.TryGetValue(name, out k);
                seen[name] = k + 1;
                keys[i] = k == 0 ? name : name + "#" + k.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            return keys;
        }

        // --- the lines ---------------------------------------------------------

        /// True for a line this class reads (its first field).
        public static bool IsLine(string first)
        {
            switch (first)
            {
                case "xs": case "x": case "xp": case "xk": case "xf": case "xy": case "xe": case "xl": case "xfull": case "w":
                    return true;
            }
            return false;
        }

        /// A run's text without what only its replay shows: its actors' lines,
        /// its bodies', props', sounds', prompts' and menus' (the panel breaks stay: a few short
        /// lines). For an upload over the size limit: the run goes without them
        /// rather than not at all. The same text when it has none.
        public static string StripActors(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            StringBuilder sb = null;
            int at = 0;
            while (at < text.Length)
            {
                int end = text.IndexOf('\n', at);
                int next = end < 0 ? text.Length : end + 1;
                int bar = text.IndexOf('|', at);
                int stop = end < 0 ? text.Length : end;
                int len = (bar >= 0 && bar < stop ? bar : stop) - at;
                bool actor = false;
                if (len >= 1 && len <= 6 && (text[at] == 'x' || text[at] == 'o' || text[at] == 'y' || text[at] == 'c' || text[at] == 'q' || text[at] == 'm'))
                {
                    // "w", a break, is an actor line too, and stays.
                    string first = text.Substring(at, len).TrimEnd('\r');
                    actor = IsLine(first) || PropSet.IsLine(first) || SoundSet.IsLine(first) || BodySet.IsLine(first) || PromptSet.IsLine(first) || MenuTrack.IsLine(first);
                }
                if (actor)
                {
                    if (sb == null) { sb = new StringBuilder(text.Length); sb.Append(text, 0, at); }
                }
                else if (sb != null) sb.Append(text, at, next - at);
                at = next;
            }
            return sb != null ? sb.ToString() : text;
        }

        public void Write(StringBuilder sb, char nl)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            for (int i = 0; i < Shapes.Count; i++)
            {
                sb.Append("xs|").Append(i.ToString(inv)).Append('|').Append(Shapes[i].Layers.ToString(inv));
                for (int f = 0; f < Shapes[i].Floats.Length; f++) sb.Append('|').Append(AttemptFormat.Clean(Shapes[i].Floats[f]));
                sb.Append(nl);
            }
            for (int i = 0; i < Actors.Count; i++)
            {
                ActorTrack a = Actors[i];
                string id = a.Id.ToString(inv);
                sb.Append("x|").Append(id).Append('|').Append(F(a.From)).Append('|').Append(AttemptFormat.Clean(a.Kind)).Append('|')
                  .Append(a.Shape.ToString(inv)).Append('|').Append(AttemptFormat.Clean(a.Look)).Append(nl);
                for (int k = 0; k < a.Pos.Count; k++)
                {
                    ActorPosKey p = a.Pos[k];
                    sb.Append("xp|").Append(id).Append('|').Append(F(p.T)).Append('|').Append(F(p.P.x)).Append('|').Append(F(p.P.y)).Append('|')
                      .Append(F(p.P.z)).Append('|').Append(F2(p.V.x)).Append('|').Append(F2(p.V.y)).Append('|').Append(F2(p.V.z)).Append(nl);
                }
                for (int k = 0; k < a.Anim.LayerKeys.Count; k++)
                {
                    AnimLayerKey lk = a.Anim.LayerKeys[k];
                    sb.Append("xk|").Append(id).Append('|').Append(F(lk.T)).Append('|').Append(lk.Layer.ToString(inv)).Append('|');
                    AttemptFormat.AppendLayerState(sb, lk.S);
                    sb.Append(nl);
                }
                float[] size = new float[a.Anim.Floats.Length];
                for (int k = 0; k < a.Anim.FloatKeys.Count; )
                {
                    float t = a.Anim.FloatKeys[k].T;
                    sb.Append("xf|").Append(id).Append('|').Append(F(t));
                    for (; k < a.Anim.FloatKeys.Count && a.Anim.FloatKeys[k].T == t; k++)
                        AppendMix(sb, a.Anim.FloatKeys[k], size);
                    sb.Append(nl);
                }
                for (int k = 0; k < a.Anim.YawKeys.Count; k++)
                    sb.Append("xy|").Append(id).Append('|').Append(F(a.Anim.YawKeys[k].T)).Append('|').Append(F1(a.Anim.YawKeys[k].Yaw))
                      .Append('|').Append(F1(a.Anim.YawKeys[k].Rate)).Append(nl);
                for (int k = 0; k < a.Marks.Count; k++)
                {
                    sb.Append("xe|").Append(id).Append('|').Append(F(a.Marks[k].T)).Append('|').Append(a.Marks[k].What);
                    if (a.Marks[k].What == ActorMark.Health || a.Marks[k].What == ActorMark.Speed) sb.Append('|').Append(a.Marks[k].Value.ToString(inv));
                    sb.Append(nl);
                }
            }
            for (int i = 0; i < Actors.Count; i++)
                for (int k = 0; k < Actors[i].Looks.Count; k++)
                    sb.Append("xl|").Append(Actors[i].Id.ToString(inv)).Append('|').Append(F(Actors[i].Looks[k].T)).Append('|')
                      .Append(AttemptFormat.Clean(Actors[i].Looks[k].Look)).Append(nl);
            if (FullAt >= 0f) sb.Append("xfull|").Append(F(FullAt)).Append(nl);
            for (int i = 0; i < Breaks.Count; i++)
            {
                WorldBreak b = Breaks[i];
                sb.Append("w|").Append(F(b.T)).Append('|').Append(AttemptFormat.Clean(b.Kind)).Append('|').Append(F(b.P.x)).Append('|')
                  .Append(F(b.P.y)).Append('|').Append(F(b.P.z)).Append('|').Append(b.Index.ToString(inv)).Append('|')
                  .Append(b.By == WorldBreak.ByPlayer ? "p" : b.By == WorldBreak.ByUnknown ? "-" : b.By.ToString(inv)).Append(nl);
            }
        }

        /// One of this class's lines, split at '|' (IsLine(p[0]) was true).
        /// A line that does not fit (an unknown id, too few fields) is skipped.
        public void Parse(string[] p)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            if (p[0] == "xfull") { if (p.Length >= 2) FullAt = P(p[1]); return; }
            if (p[0] == "w")
            {
                if (p.Length < 8 || Breaks.Count >= MaxBreaks) return;
                WorldBreak b;
                b.T = P(p[1]); b.Kind = p[2];
                b.P = new Vector3(P(p[3]), P(p[4]), P(p[5]));
                if (!int.TryParse(p[6], NumberStyles.Integer, inv, out b.Index)) b.Index = -1;
                if (p[7] == "p") b.By = WorldBreak.ByPlayer;
                else if (!int.TryParse(p[7], NumberStyles.Integer, inv, out b.By)) b.By = WorldBreak.ByUnknown;
                Breaks.Add(b);
                return;
            }
            int id;
            if (p.Length < 3 || !int.TryParse(p[1], NumberStyles.Integer, inv, out id) || id < 0) return;
            if (p[0] == "xs")
            {
                int layers;
                if (id != Shapes.Count || id >= MaxShapes || p.Length - 3 > MaxFloats) return;
                if (!int.TryParse(p[2], NumberStyles.Integer, inv, out layers) || layers < 0 || layers > MaxLayers) return;
                ActorShape sh = new ActorShape();
                sh.Layers = layers;
                sh.Floats = new string[p.Length - 3];
                for (int c = 3; c < p.Length; c++) sh.Floats[c - 3] = p[c];
                Shapes.Add(sh);
                return;
            }
            if (p[0] == "x")
            {
                if (id != Actors.Count || id >= MaxActors + BossActors || p.Length < 5) return;
                ActorTrack a = new ActorTrack();
                a.Id = id;
                a.From = P(p[2]);
                a.Kind = p[3];
                if (!int.TryParse(p[4], NumberStyles.Integer, inv, out a.Shape) || a.Shape >= Shapes.Count) a.Shape = -1;
                if (a.Shape < -1) a.Shape = -1;
                a.Look = p.Length > 5 ? p[5] : "";
                if (a.Shape >= 0) a.Anim = new AnimTrack(Shapes[a.Shape].Layers, Shapes[a.Shape].Floats);
                Actors.Add(a);
                return;
            }
            if (id >= Actors.Count) return;
            ActorTrack t = Actors[id];
            if (p[0] == "xp" && p.Length >= 9)
            {
                ActorPosKey k;
                k.T = P(p[2]);
                k.P = new Vector3(P(p[3]), P(p[4]), P(p[5]));
                k.V = new Vector3(P(p[6]), P(p[7]), P(p[8]));
                t.Pos.Add(k);
            }
            else if (p[0] == "xk" && p.Length >= 5)
            {
                int layer;
                if (!int.TryParse(p[3], NumberStyles.Integer, inv, out layer) || layer < 0 || layer >= t.Anim.Layers) return;
                AnimLayerKey k = new AnimLayerKey();
                k.T = P(p[2]);
                k.Layer = layer;
                k.S = AttemptFormat.ParseLayerState(p, 4);
                t.Anim.AddLayerKey(k);
            }
            else if (p[0] == "xf") AttemptFormat.ParseFloatKeys(p, 3, P(p[2]), t.Anim);
            else if (p[0] == "xy" && p.Length >= 4)
            {
                AnimYawKey y;
                y.T = P(p[2]); y.Yaw = P(p[3]); y.Rate = p.Length > 4 ? P(p[4]) : 0f;
                t.Anim.AddYawKey(y);
            }
            else if (p[0] == "xl" && p.Length >= 4)
            {
                if (t.Looks.Count >= MaxLooks) return;
                ActorLook l;
                l.T = P(p[2]); l.Look = p[3];
                t.Looks.Add(l);
            }
            else if (p[0] == "xe" && p.Length >= 4)
            {
                ActorMark m;
                m.T = P(p[2]); m.What = p[3]; m.Value = 0;
                if (p.Length > 4) int.TryParse(p[4], NumberStyles.Integer, inv, out m.Value);
                t.Marks.Add(m);
            }
        }

        /// One float of an actor's animator (how much of each movement is mixed in) as `|<index>=<value>:<rate>`:
        /// two decimals, one once the float has been past CoarseFrom (an angle), where the player's own arms keep
        /// three (AttemptFormat.AppendFloatKey). At most 0.7 % of a float's size off, a third of FloatTol, and a
        /// packed fight is an eighth smaller. Nothing else of an actor is rounded (author, 2026-12-22, T-1230).
        private static void AppendMix(StringBuilder sb, AnimFloatKey k, float[] size)
        {
            bool known = k.Index >= 0 && k.Index < size.Length;
            if (known) size[k.Index] = Math.Max(size[k.Index], Math.Abs(k.Value));
            bool coarse = known && size[k.Index] > CoarseFrom;
            sb.Append('|').Append(k.Index.ToString(CultureInfo.InvariantCulture))
              .Append('=').Append(Mix(k.Value, coarse)).Append(':').Append(Mix(k.Rate, coarse));
        }

        private const float CoarseFrom = 20f;

        private static string Mix(float v, bool coarse)
        {
            float r = (float)(Math.Round(v * (coarse ? 10d : 100d)) / (coarse ? 10d : 100d)) + 0f;   // + 0: never "-0.00"
            return r.ToString(coarse ? "F1" : "F2", CultureInfo.InvariantCulture);
        }

        private static string F(float v) { return v.ToString("F3", CultureInfo.InvariantCulture); }
        private static string F2(float v) { return v.ToString("F2", CultureInfo.InvariantCulture); }
        private static string F1(float v) { return v.ToString("F1", CultureInfo.InvariantCulture); }

        private static float P(string s) { return AttemptFormat.P(s); }
    }
}
