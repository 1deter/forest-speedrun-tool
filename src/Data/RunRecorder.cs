using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    public struct RunSample
    {
        public float T;          // seconds since the attempt started
        public Vector3 P;
        public float Speed;      // horizontal speed at this sample
    }

    /// Where the runner looked (replay camera, docs/run-audit-and-replays.md
    /// part 2): the view camera's yaw and pitch (degrees; pitch positive =
    /// down, as Unity) and its height above the recorded position (Eye),
    /// taken with each position sample (30 Hz). An own track (`l|` lines):
    /// older runs have none and older readers skip it.
    public struct LookSample
    {
        public float T;
        public float Yaw;
        public float Pitch;
        public float Eye;
    }

    /// Reads the look now; false = none this sample (no camera, or the
    /// view is flown away by freecam / the replay camera).
    public delegate bool LookReader(out float yaw, out float pitch, out float eye);

    /// See RunRecorder.PropSource.
    public delegate void PropSource(RunRecorder run, float t, bool full);
    /// Reads what the runner's screen shows now; false = none this sample (as the look).
    public delegate bool ScreenReader(out ScreenFxState state);

    /// False = not readable now.
    public delegate bool BodyReader(out Vector3 position);

    /// One snapshot of the player's full numeric state.
    ///
    /// Kept on a SEPARATE track from the position samples, at a lower
    /// rate. Position needs 30 Hz for the line to look smooth; health and
    /// stamina do not change meaningfully per frame, and storing ~60
    /// channels at 30 Hz would inflate a two-minute run by an order of
    /// magnitude for no analytical gain.
    ///
    /// Values are indexed against Attempt.Channels. A flat float[] rather
    /// than a named dictionary so a sample is cheap to store, cheap to
    /// write, and trivial for the viewer to filter.
    public struct StateSample
    {
        public float T;
        public float[] Values;
    }

    /// One item count changing (v0.24.161): written only when a count
    /// differs from the last sample, so any item is tracked without a fixed
    /// list and a bag that stays the same costs nothing in the file. The
    /// first sample of a run lists everything carried; a count going to 0
    /// is written as 0.
    public struct ItemChange
    {
        public float T;
        public string Name;
        public int Count;
    }

    /// Something the runner did, at its time and place (replays: markers
    /// along the ghost's line; docs/run-audit-and-replays.md part 2). The
    /// kind is a run audit kind (Data/RunAudit: crafted, used, kill,
    /// ride-start, pause-open, death, cave-enter ...), so its label is
    /// RunAudit.Label; the detail is plain words ("Bomb", "Cave 6").
    /// Every timed run records them, not only run mode attempts.
    public struct RunEvent
    {
        public float T;
        public Vector3 P;
        public string Kind;
        public string Detail;
    }

    /// A structure placed (a blueprint) or finished during the run - the
    /// replay draws the building from its time on, or this box when it
    /// has no model. The box is the structure's own: Center and Size in
    /// its local frame (P + Euler), read from its meshes when it was
    /// placed or from its logs once they are there (Fit), else a default
    /// per kind (Data/BuildingBox.DefaultSize).
    public struct RunBuilding
    {
        public const string Placed = "placed";
        public const string Built = "built";

        public float T;
        /// Placed or Built.
        public string State;
        /// The game's BuildingTypes name ("LogCabin"), or what is known.
        public string Kind;
        public Vector3 P;
        /// Its rotation as Euler angles (degrees).
        public Vector3 Euler;
        public Vector3 Center;
        public Vector3 Size;
        /// What it is made of, for a wall, floor, fence or stairs (null = not recorded).
        public BuildingPieces Pieces;

        /// Takes the box measured from its logs, which are read some frames after this was recorded.
        public void Fit()
        {
            if (Pieces == null || !Pieces.Box.Any) return;
            Center = Pieces.Box.Center;
            Size = Pieces.Box.Size;
        }
    }

    // ------------------------------------------------------------------
    // One recorded attempt: the path taken and how long it took.
    //
    // This is the substrate for everything else that was asked for - run
    // lines, ghosts, deltas, and eventually offline path analysis - so it
    // stores the full sampled path rather than only a duration. Samples
    // are cheap (16 bytes plus overhead) and a two-minute attempt at 30 Hz
    // is under 4000 of them.
    // ------------------------------------------------------------------
    public sealed class Attempt
    {
        public string AnchorLabel = "";

        /// Which route this was run on - see Segment.RouteFingerprint.
        /// Empty for attempts recorded before routes were tracked.
        public string Route = "";

        public DateTime RecordedUtc;
        public float Duration;
        public bool Completed;
        /// Finished, but its file could not be written: it is here only until the spot is read again.
        public bool NotSaved;

        /// Read from a file only (I-1260): its header said it closes with an end line (AttemptFormat.EndsKey),
        /// and that line was read. A file that says so and has none was cut short: it is not a run.
        public bool SaysEnd, EndRead;

        /// Each checkpoint's time from the start, in route order (the end
        /// is Duration). Empty for attempts recorded before v0.24.146 -
        /// Data/SplitTable shows those by their total only.
        public float[] Splits = new float[0];

        /// Load-removed time (Data/LoadTimes): the loads the timer counted -
        /// how many, their seconds in Duration, and their seconds before
        /// each checkpoint (index-aligned with Splits; empty = none before
        /// any). HasLoads false for attempts saved before loads were
        /// tracked: they count as having none.
        public bool HasLoads;
        public int Loads;
        public float LoadTime;
        public float[] SplitLoads = new float[0];

        /// Who ran it: a stable id (random per install since T-0478; a hash
        /// of the Steam id before) and the name at the time. The id
        /// decides whose run it is; the newest name is what is shown.
        public string RunnerId = "";
        public string RunnerName = "";

        /// The session had ModAPI mods loaded (UltimateCheatmenu and others;
        /// T-0295): the run is marked on the website's board. A label,
        /// never a gate (rule 12). Written as a `flags|ModAPI Detected` line.
        public bool ModApi;

        /// The run's performance summary (T-0953, Data/PerfSummary): frame times, hitches, loads,
        /// the PC. Null for a run without one (older, or the runner turned it off); written as
        /// `perf` lines at the end of the .run text.
        public PerfSummary Perf;

        /// Other mods seen that session (T-0308; "" none): the names, written
        /// as a `flags|Mods Detected: A, B` entry.
        public string Mods = "";

        /// Where this save's plane crashed (x, y, z) and its yaw - the map
        /// shows that plane (v0.24.163). HasPlane false for older runs.
        public bool HasPlane;
        public Vector3 Plane;
        public float PlaneYaw;

        /// Whether the game had the runner in a cave as the clock started, and which ("" = no number):
        /// a start state can be from before it (T-2267). BeganKnown false for older runs, and in the lab.
        public bool BeganKnown, BeganInCave;
        public string BeganCave = "";
        public readonly KeyList<RunSample> Samples = new KeyList<RunSample>();

        /// Names of the state channels, index-aligned with every
        /// StateSample.Values. Empty when state was not captured.
        public string[] Channels = new string[0];
        public readonly KeyList<StateSample> States = new KeyList<StateSample>();

        /// Inventory count changes, in time order (see ItemChange).
        public readonly KeyList<ItemChange> Items = new KeyList<ItemChange>(4);

        /// What the runner did, in time order (see RunEvent). Empty for
        /// runs recorded before the replay track.
        public readonly KeyList<RunEvent> Events = new KeyList<RunEvent>(4);

        /// Run marks (T-0644, Data/RunMarks): an official run's named game
        /// events with the run timer at each. Empty for every other attempt
        /// and for runs recorded before.
        public readonly List<RunMark> Marks = new List<RunMark>();

        /// Structures placed / finished, in time order (see RunBuilding).
        public readonly List<RunBuilding> Buildings = new List<RunBuilding>();

        /// Where the runner looked, in time order (see LookSample). Empty
        /// for runs recorded before the look track.
        public readonly KeyList<LookSample> Looks = new KeyList<LookSample>();

        /// Where the body was drawn, next to the position (T-1626; see BodyLagTrack). Null for runs
        /// recorded before it.
        public BodyLagTrack BodyLag;

        /// The effects on the runner's screen (T-1185; see ScreenFxTrack). Null or empty when the
        /// screen stayed clear, or for runs recorded before it.
        public ScreenFxTrack Screen;

        /// The arms as animator state (T-0387; see AnimTrack). Null for runs
        /// recorded before it.
        public AnimTrack Anim;

        /// Everyone but the player: the cannibals near the runner, the boss
        /// and what broke (T-1074; see ActorSet). Null for runs recorded
        /// before it or with the recording off.
        public ActorSet Actors;

        /// What was thrown and what blew up (T-1190; see PropSet). Null for
        /// runs recorded before it and for a run with neither.
        public PropSet Props;

        /// What the runner changed in the world (T-1210; see WorldSet). Null
        /// for runs recorded before it and for a run that changed nothing.
        public WorldSet World;

        /// What moved and broke in the world (T-1211; see PartSet). Null for
        /// runs without it.
        public PartSet Parts;

        /// The buildings near the runner as they were drawn (T-1588; see SceneSet). Null for
        /// runs saved before that version, and when none was near.
        public SceneSet Scene;

        /// Time of day, weather and wind (T-1212; see SkyTrack). Null for
        /// runs recorded before it or with the recording off.
        public SkyTrack Sky;

        /// The sounds near the runner (T-1196; see SoundSet). Null for runs
        /// recorded before it or with the recording off.
        public SoundSet Sounds;

        /// The bodies near the runner (T-1191; see BodySet). Null for runs
        /// recorded before it and for a run with none.
        public BodySet Bodies;

        /// The key prompts the runner saw (T-1192; see PromptSet). Null for
        /// runs from before, and for one that saw none.
        public PromptSet Prompts;

        /// The book and the inventory as the runner had them open (T-1193,
        /// T-1194; see MenuTrack). Null for runs from before, and without any.
        public MenuTrack Menus;

        /// What the inventory screen showed (T-1291; see BagTrack). Null for
        /// runs from before, and for one that never opened it.
        public BagTrack Bag;

        /// The game's cards over the inventory (T-1281; see UiTrack). Null as Bag.
        public UiTrack Ui;

        /// What the overlay drew over the game's options pages (T-2256; see DrawTrack). Null as Bag.
        public DrawTrack Drawn;

        /// The game's icons over buildings and blueprints that the runner saw (T-1551; see SignSet).
        /// Null for runs from before; empty for one that saw none.
        public SignSet Signs;

        /// The game's actions held, as changes (T-0344; see KeyTrack). Null
        /// for runs recorded before it (or when the actions were not readable).
        public KeyTrack Keys;

        /// The items on the backpack's 1-4 hotkeys (T-0344; see
        /// QuickSlotTrack). Null for runs recorded before it.
        public QuickSlotTrack QuickSlots;

        /// An item's count at time t: its last change at or before t, 0
        /// before its first.
        public int ItemCountAt(string name, float t)
        {
            int n = 0;
            for (int i = 0; i < Items.Count && Items[i].T <= t; i++)
                if (Items[i].Name == name) n = Items[i].Count;
            return n;
        }

        public int ChannelIndex(string name)
        {
            for (int i = 0; i < Channels.Length; i++)
                if (string.Equals(Channels[i], name, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        /// Value of a channel at time t, using the most recent snapshot at
        /// or before t. Step rather than interpolated: several channels are
        /// booleans, and interpolating those would invent states that never
        /// happened.
        public bool TryStateAt(int channel, float t, out float value)
        {
            value = 0f;
            if (channel < 0 || States.Count == 0) return false;

            int best = -1;
            for (int i = 0; i < States.Count; i++)
            {
                if (States[i].T > t) break;
                best = i;
            }

            if (best < 0) return false;
            if (States[best].Values == null || channel >= States[best].Values.Length) return false;

            value = States[best].Values[channel];
            return true;
        }

        public int Count { get { return Samples.Count; } }

        public float TopSpeed
        {
            get
            {
                float best = 0f;
                for (int i = 0; i < Samples.Count; i++)
                    if (Samples[i].Speed > best) best = Samples[i].Speed;
                return best;
            }
        }

        public float PathLength
        {
            get
            {
                float d = 0f;
                for (int i = 1; i < Samples.Count; i++)
                    d += Vector3.Distance(Samples[i - 1].P, Samples[i].P);
                return d;
            }
        }
    }

    // ------------------------------------------------------------------
    // Comparison maths. Deliberately static and Unity-free apart from
    // Vector3 so it can be exercised by the unit tests in tests/ - this is
    // the part most likely to be quietly wrong, and the hardest to verify
    // by playing.
    // ------------------------------------------------------------------
    public static class RunCompare
    {
        /// Where the reference was `t` seconds in - the ghost's position -
        /// interpolated between samples. False past the end of the run.
        ///
        /// `hint` is the index found last frame. Time only moves forward
        /// during a run, so the search resumes there instead of scanning
        /// from the start every frame (which grew with the run's length).
        /// A time earlier than the hint - a new run - restarts from 1.
        public static bool PositionAt(IList<RunSample> samples, float duration, float t,
                                      ref int hint, out Vector3 position)
        {
            position = Vector3.zero;
            if (samples == null || samples.Count == 0) return false;
            if (t > duration) return false;

            int i = hint < 1 || hint >= samples.Count || samples[hint - 1].T > t ? 1 : hint;

            for (; i < samples.Count; i++)
            {
                if (samples[i].T < t) continue;

                hint = i;
                float span = samples[i].T - samples[i - 1].T;
                float f = span <= 0f ? 0f : (t - samples[i - 1].T) / span;
                position = samples[i - 1].P + (samples[i].P - samples[i - 1].P) * f;
                return true;
            }

            hint = samples.Count - 1;
            position = samples[samples.Count - 1].P;
            return true;
        }

        /// Even split points through an attempt, for a splits-style
        /// readout when no explicit checkpoints exist. Returns the sample
        /// times at each fraction of the path length.
        public static float[] EvenSplits(Attempt attempt, int count)
        {
            if (attempt == null || count <= 0 || attempt.Samples.Count < 2)
                return new float[0];

            float total = attempt.PathLength;
            if (total <= 0f) return new float[0];

            float[] result = new float[count];
            float travelled = 0f;
            int next = 0;

            for (int i = 1; i < attempt.Samples.Count && next < count; i++)
            {
                travelled += Vector3.Distance(attempt.Samples[i - 1].P, attempt.Samples[i].P);

                while (next < count && travelled >= total * (next + 1) / (count + 1f))
                {
                    result[next] = attempt.Samples[i].T;
                    next++;
                }
            }

            // Any trailing entries get the final time rather than zero,
            // which would otherwise read as an impossibly fast split.
            for (int i = next; i < count; i++)
                result[i] = attempt.Duration;

            return result;
        }

        public static Attempt Best(IList<Attempt> attempts)
        {
            Attempt best = null;
            for (int i = 0; i < attempts.Count; i++)
            {
                if (!attempts[i].Completed) continue;
                if (best == null || attempts[i].Duration < best.Duration) best = attempts[i];
            }
            return best;
        }

        public static float AverageDuration(IList<Attempt> attempts)
        {
            float sum = 0f;
            int n = 0;
            for (int i = 0; i < attempts.Count; i++)
            {
                if (!attempts[i].Completed) continue;
                sum += attempts[i].Duration;
                n++;
            }
            return n == 0 ? 0f : sum / n;
        }
    }

    // ------------------------------------------------------------------
    // Drives one attempt.
    //
    // What it has put in the attempt's lists stays: a long run is written
    // out and packed while it is recorded, so a sample or key changed later
    // would be saved as it was. The exceptions are Data/AttemptLines' to know.
    //
    // The state machine is the Momentum/KSF shape: being placed at the
    // anchor ARMS a run, and the clock starts when you actually move,
    // not when you teleport. That way lining yourself up at the start
    // costs nothing, which is the whole point of a practice timer.
    // ------------------------------------------------------------------
    public sealed class RunRecorder
    {
        public enum RunState { Idle, Armed, Running }

        /// Distance from the anchor that counts as "you have started",
        /// used only when AutoStartOnLeavingRadius is set.
        public float StartRadius = 0.5f;

        /// When false the run waits for ForceStart. Segments drive the
        /// clock from their own start trigger, so leaving a radius is
        /// not the right signal for them.
        public bool AutoStartOnLeavingRadius;

        /// Position sampling rate. 30 Hz is enough to draw a smooth line
        /// and to place a ghost without storing a point per frame.
        public float SampleInterval = 1f / 30f;

        /// State sampling rate. Deliberately slower - see StateSample.
        public float StateInterval = 0.2f;

        public RunState State { get; private set; }
        public float Elapsed { get { return (float)_elapsed; } }
        public Attempt Current { get; private set; }

        /// The loads in Elapsed (load-removed time, Data/LoadTimes). The
        /// caller sets LoadingNow before each Tick: the game is loading.
        public readonly LoadClock LoadClock = new LoadClock();
        public bool LoadingNow;

        /// Elapsed with the loads taken out.
        public float Lrt { get { return LoadClock.Lrt(Elapsed); } }

        // Summed as a double: a float rounds every frame's time, seconds an hour,
        // more or less by frame rate (T-1395).
        private double _elapsed;
        private Vector3 _anchor;
        private string _anchorLabel = "";
        private float _nextSampleTime;
        private float _nextStateTime;

        /// Channel names for the run being recorded. Set before Arm.
        public string[] StateChannels = new string[0];

        /// Asked at the first state sample when the channel names were empty at
        /// Arm (the reader had not resolved yet, T-0397).
        public Func<string[]> ChannelSource;

        /// Route fingerprint stamped onto the attempt. Set before Arm.
        public string Route = "";

        /// Pulls the current state values when a state sample is due.
        /// Reading ~60 fields by reflection is not free, and it used to
        /// happen every frame to be thrown away four times out of five -
        /// with a boxed allocation per field. Used when Tick is given no
        /// state array.
        public Func<float[]> StateSource;

        /// Asked on the state cadence: fill the dictionary (cleared first)
        /// with the item counts now, by name, and return true - or return
        /// false when nothing changed since the last fill (event-driven: the
        /// source knows when the inventory was touched). `force` (a run's
        /// first sample) must always fill. Only changes are recorded.
        public Func<Dictionary<string, int>, bool, bool> ItemSource;

        /// Asked with each position sample (see LookSample); null = no look track.
        public LookReader LookSource;

        /// Asked with each position sample; null = no screen effects.
        public ScreenReader ScreenSource;

        /// Asked at the end of a frame with a position sample (BodyNow): the player's position
        /// that the drawn body stands for; null = no body track.
        public BodyReader BodySource;

        /// Asked every frame of a running run: fill the snapshot's layers
        /// (buffers reused) - and, when the bool is true (the 30 Hz position
        /// tick), its floats, yaw and held items - and return true; false =
        /// none this time (no animator). T-0387; see AnimTrack.
        public Func<AnimSnapshot, bool, bool> AnimSource;
        private readonly AnimSnapshot _animSnap = new AnimSnapshot();

        /// Asked every frame of a running run for the actors near the player
        /// (see ActorSource); null = none recorded. T-1074.
        public ActorSource ActorSource;

        /// Asked beside the actors (every frame of a running run; `full` =
        /// the 30 Hz tick): the game side puts what flies and what blew up
        /// into Props() at this time. T-1190.
        /// Each source adds itself (+=).
        public PropSource PropSource;

        /// The running run's props, made at the first use; null when no run is going.
        public PropSet Props()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Props == null) Current.Props = new PropSet();
            return Current.Props;
        }

        /// Something of the world changed, `ago` seconds before now (see
        /// WorldMark). Only while running; false when not recorded.
        public bool RecordWorld(string kind, Vector3 place, string name, string state, float ago)
        {
            if (State != RunState.Running || Current == null) return false;
            if (Current.World == null) Current.World = new WorldSet();
            return Current.World.Add(Elapsed - ago, kind, place, name, state);
        }

        /// The running run's moving parts, made at the first use; null when no run is going. T-1211.
        public PartSet Parts()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Parts == null) Current.Parts = new PartSet();
            return Current.Parts;
        }

        /// The running run's buildings, made at the first use; null when no run is going. T-1588.
        public SceneSet Scene()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Scene == null) Current.Scene = new SceneSet();
            return Current.Scene;
        }

        /// The running run's sky, made at the first use; null when no run is going. T-1212.
        public SkyTrack Sky()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Sky == null) Current.Sky = new SkyTrack();
            return Current.Sky;
        }

        /// The running run's sounds, made at the first use; null when no run is going.
        public SoundSet Sounds()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Sounds == null) Current.Sounds = new SoundSet();
            return Current.Sounds;
        }

        /// The running run's bodies, made at the first use; null when no run is going.
        public BodySet Bodies()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Bodies == null) Current.Bodies = new BodySet();
            return Current.Bodies;
        }

        /// The running run's prompts, made at the first use; null when no run is going.
        public PromptSet Prompts()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Prompts == null) Current.Prompts = new PromptSet();
            return Current.Prompts;
        }

        /// What the running run's inventory showed, made at the first use; null when no run is going.
        public BagTrack Bag()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Bag == null) Current.Bag = new BagTrack();
            return Current.Bag;
        }

        /// The icons over places the running run saw, made at the first use; null when no run is going.
        public SignSet Signs()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Signs == null) Current.Signs = new SignSet();
            return Current.Signs;
        }

        /// What the running run's cards showed, made at the first use; null when no run is going.
        public UiTrack Ui()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Ui == null) Current.Ui = new UiTrack();
            return Current.Ui;
        }

        /// What the overlay drew over the running run's options pages, made at the first use; null when no run is going.
        public DrawTrack Drawn()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Drawn == null) Current.Drawn = new DrawTrack();
            return Current.Drawn;
        }

        /// The running run's menus, made at the first use; null when no run is going.
        public MenuTrack Menus()
        {
            if (State != RunState.Running || Current == null) return null;
            if (Current.Menus == null) Current.Menus = new MenuTrack();
            return Current.Menus;
        }

        /// The input ends' names (KeyTrack.Names), asked when a run begins and
        /// every frame after until it answers (the actions bind late); null or
        /// empty = not yet. T-0344.
        public Func<string[]> InputNames;

        /// Asked every frame of a running run: fill "held" per end (the
        /// array is InputNames' length, reused) and return true; false = not
        /// readable this frame. Every frame, so a one-frame press is kept.
        public Func<bool[], bool> InputSource;
        private bool[] _held = new bool[0], _heldLast = new bool[0];

        /// Asked on the state cadence: fill the four quick-slot item ids and
        /// return true; false = not readable now (no player). Kept when they
        /// differ from the last. T-0344.
        public Func<int[], bool> QuickSlotSource;
        private readonly int[] _slots = new int[QuickSlotTrack.Slots];

        /// A run keeps at most this many events / buildings: a long run
        /// cutting trees all the way must not grow the file without end.
        public const int MaxEvents = 2000;
        public const int MaxBuildings = 500;

        private Dictionary<string, int> _itemsNow = new Dictionary<string, int>();
        private Dictionary<string, int> _itemsLast = new Dictionary<string, int>();
        private bool _itemsFirst;

        public void Arm(Vector3 anchor, string label)
        {
            _anchor = anchor;
            _anchorLabel = label;
            State = RunState.Armed;
            _elapsed = 0.0;
            Current = null;
        }

        public void Abort()
        {
            State = RunState.Idle;
            _elapsed = 0.0;
            LoadClock.Reset();
            Current = null;
        }

        /// Advance. `dt` should be unscaled: the game changes timeScale
        /// during its own sequences and a practice timer must not drift
        /// with it.
        ///
        /// `state` is the current channel values, or null when state
        /// capture is unavailable. It is COPIED when sampled, because the
        /// reader reuses its buffer.
        public void Tick(Vector3 position, float horizontalSpeed, float dt, float[] state)
        {
            // The radius rule is only a FALLBACK, for a run with no
            // start trigger. A segment starts when its trigger fires,
            // which the caller signals with ForceStart.
            if (State == RunState.Armed)
            {
                if (!AutoStartOnLeavingRadius) return;
                if ((position - _anchor).sqrMagnitude < StartRadius * StartRadius) return;
                BeginRun();
            }

            if (State != RunState.Running) return;

            _elapsed += dt;
            LoadClock.Tick(dt, LoadingNow);

            bool due = Elapsed >= _nextSampleTime;
            SampleAnim(due);
            if (ActorsAtFrameEnd) { _actorsDue = true; _actorsFull |= due; }
            else SampleActors(due);
            SampleInput();
            if (!due) return;
            _nextSampleTime = Elapsed + SampleInterval;

            RunSample s;
            s.T = Elapsed;
            s.P = position;
            s.Speed = horizontalSpeed;
            Current.Samples.Add(s);
            _bodyDue = true;

            SampleLook();
            SampleScreen();
            SampleState(state);
        }

        /// The layers every frame (a crossfade's start to the frame), the
        /// floats with the position (`floats`): AnimTrack keeps the changes.
        private void SampleAnim(bool floats)
        {
            if (AnimSource == null || Current == null) return;
            if (!AnimSource(_animSnap, floats) || _animSnap.Layers <= 0) return;
            if (Current.Anim == null) Current.Anim = new AnimTrack(_animSnap.Layers, _animSnap.FloatNames);
            else if (!Current.Anim.Fits(_animSnap)) return;   // a different animator (a load): skip
            Current.Anim.AddLayers(Elapsed, _animSnap);
            if (floats) Current.Anim.AddFloats(Elapsed, _animSnap);
        }

        /// The actors' layers every frame, the rest on the position tick
        /// (`full`): ActorSet keeps the changes. Nothing is made until the
        /// first actor is read.
        private void SampleActors(bool full)
        {
            if (PropSource != null && Current != null) PropSource(this, Elapsed, full);
            if (ActorSource == null || Current == null) return;
            ActorSample[] samples;
            int n = ActorSource(full, out samples);
            if (Current.Actors == null)
            {
                if (n <= 0) return;
                Current.Actors = new ActorSet();
            }
            Current.Actors.Add(Elapsed, samples, n, full);
        }

        /// The actors are read at the end of the frame, by ActorsNow, not in
        /// Tick. Tick runs in Update, and what the game moves after it (a
        /// cannibal's Animator; an animal on some frames) was read a frame
        /// behind its time there: the copy hopped on every uneven frame (PC
        /// 2026-12-22, three heads of guessing who moves when). At the end
        /// of the frame every actor is where that frame showed it.
        public bool ActorsAtFrameEnd;
        private bool _actorsDue, _actorsFull;

        /// The end of a frame Tick ran in (ActorsAtFrameEnd): reads the actors
        /// at that frame's time.
        public void ActorsNow()
        {
            if (!_actorsDue) return;
            bool full = _actorsFull;
            _actorsDue = false;
            _actorsFull = false;
            if (State != RunState.Running) return;
            SampleActors(full);
        }

        private bool _bodyDue;

        /// The end of a frame Tick ran in: where that frame drew the body (BodyLagTrack), against
        /// the position it recorded. Not in Tick: the game moves the body after it (LateUpdate).
        public void BodyNow()
        {
            if (!_bodyDue) return;
            _bodyDue = false;
            Vector3 body;
            if (State != RunState.Running || Current == null || Current.Samples.Count == 0 || BodySource == null || !BodySource(out body)) return;
            RunSample s = Current.Samples[Current.Samples.Count - 1];
            if (Current.BodyLag == null) Current.BodyLag = new BodyLagTrack();
            Current.BodyLag.Add(s.T, body - s.P);
        }

        /// A breakable broke now at `position` (see WorldBreak; `index` is
        /// its place in the game's list, -1 unknown). Only while running;
        /// false when not recorded.
        public bool RecordBreak(string kind, Vector3 position, int index)
        {
            if (State != RunState.Running || Current == null) return false;
            if (Current.Actors == null) Current.Actors = new ActorSet();
            Vector3 player = Current.Samples.Count > 0 ? Current.Samples[Current.Samples.Count - 1].P : position;
            return Current.Actors.AddBreak(Elapsed, kind, position, index, player);
        }

        private void SampleInput()
        {
            if (InputSource == null || Current == null) return;
            if (Current.Keys == null)
            {
                string[] names = InputNames != null ? InputNames() : null;
                if (names == null || names.Length == 0) return;
                Current.Keys = new KeyTrack(names);
                if (_held.Length != names.Length) { _held = new bool[names.Length]; _heldLast = new bool[names.Length]; }
                else { Array.Clear(_held, 0, _held.Length); Array.Clear(_heldLast, 0, _heldLast.Length); }
            }
            if (_held.Length != Current.Keys.Names.Length) return;
            if (!InputSource(_held)) return;
            for (int i = 0; i < _held.Length; i++)
            {
                if (_held[i] == _heldLast[i]) continue;
                _heldLast[i] = _held[i];
                Current.Keys.Add(Elapsed, i, _held[i]);
            }
        }

        private void SampleQuickSlots()
        {
            if (QuickSlotSource == null || !QuickSlotSource(_slots)) return;
            if (Current.QuickSlots == null) Current.QuickSlots = new QuickSlotTrack();
            Current.QuickSlots.Add(Elapsed, _slots);
        }

        private void SampleLook()
        {
            if (LookSource == null) return;
            LookSample l;
            if (!LookSource(out l.Yaw, out l.Pitch, out l.Eye)) return;
            l.T = Elapsed;
            Current.Looks.Add(l);
        }

        private void SampleScreen()
        {
            ScreenFxState s;
            if (ScreenSource == null || !ScreenSource(out s)) return;
            if (Current.Screen == null) Current.Screen = new ScreenFxTrack();
            Current.Screen.Add(Elapsed, s);
        }

        private void SampleState(float[] state)
        {
            if (Elapsed < _nextStateTime) return;
            _nextStateTime = Elapsed + StateInterval;
            SampleItems();
            SampleQuickSlots();
            if (state == null && StateSource != null) state = StateSource();
            if (state == null || state.Length == 0) return;

            if ((Current.Channels == null || Current.Channels.Length == 0) && ChannelSource != null)
            {
                string[] ch = ChannelSource();
                if (ch != null && ch.Length == state.Length) Current.Channels = ch;
            }

            StateSample ss;
            ss.T = Elapsed;

            // Copy: the reader hands back a reused buffer.
            ss.Values = new float[state.Length];
            Array.Copy(state, ss.Values, state.Length);

            Current.States.Add(ss);
        }

        private void SampleItems()
        {
            if (ItemSource == null) return;
            _itemsNow.Clear();
            if (!ItemSource(_itemsNow, _itemsFirst)) return;
            _itemsFirst = false;

            foreach (KeyValuePair<string, int> kv in _itemsNow)
            {
                int last;
                bool had = _itemsLast.TryGetValue(kv.Key, out last);
                if (had ? last == kv.Value : kv.Value == 0) continue;
                AddItemChange(kv.Key, kv.Value);
            }
            foreach (KeyValuePair<string, int> kv in _itemsLast)
                if (kv.Value != 0 && !_itemsNow.ContainsKey(kv.Key)) AddItemChange(kv.Key, 0);

            Dictionary<string, int> swap = _itemsLast;
            _itemsLast = _itemsNow;
            _itemsNow = swap;
        }

        private void AddItemChange(string name, int count)
        {
            ItemChange c;
            c.T = Elapsed;
            c.Name = name;
            c.Count = count;
            Current.Items.Add(c);
        }

        /// The side of the ground the run began on (Attempt.BeganKnown); not when first told late.
        public void BeganIn(bool inCave, string cave)
        {
            if (State != RunState.Running || Current == null || Elapsed - Current.Samples[0].T > BeganWithin) return;
            Current.BeganKnown = true;
            Current.BeganInCave = inCave;
            Current.BeganCave = inCave ? cave ?? "" : "";
        }

        private const float BeganWithin = 1f;     // s: later it says nothing of the start (a load, the lab); a resumed run counts from there

        /// Something the runner did, now (see RunEvent). Only while
        /// running; false when not recorded (not running, or full).
        public bool RecordEvent(string kind, string detail, Vector3 position)
        {
            if (State != RunState.Running || Current == null || string.IsNullOrEmpty(kind)) return false;
            // A long run's trees and bombs never cost it a death or a pause (T-1690).
            if (Current.Events.Count >= MaxEvents && kind != RunAudit.Death && kind != RunAudit.PauseOpen && kind != RunAudit.PauseClose) return false;
            RunEvent e;
            e.T = Elapsed;
            e.P = position;
            e.Kind = kind;
            e.Detail = detail ?? "";
            Current.Events.Add(e);
            return true;
        }

        /// A structure placed / finished now (its T is set here).
        public bool RecordBuilding(RunBuilding b)
        {
            if (State != RunState.Running || Current == null) return false;
            if (Current.Buildings.Count >= MaxBuildings) return false;
            b.T = Elapsed;
            if (string.IsNullOrEmpty(b.State)) b.State = RunBuilding.Built;
            if (b.Kind == null) b.Kind = "";
            Current.Buildings.Add(b);
            return true;
        }

        /// Overload for callers with no state source (and for tests).
        public void Tick(Vector3 position, float horizontalSpeed, float dt)
        {
            Tick(position, horizontalSpeed, dt, null);
        }

        /// Start the clock now, from `position`. Used when a start
        /// trigger fires.
        public void ForceStart(Vector3 position)
        {
            if (State != RunState.Armed) return;

            _anchor = position;
            BeginRun();
        }

        /// Start the clock at `elapsed` seconds, from `position`: a run
        /// resumed from a checkpoint state (Data/CheckpointStates). Samples
        /// start there; nothing before it is recorded.
        public void Resume(Vector3 position, float elapsed)
        {
            if (State != RunState.Armed) return;

            _anchor = position;
            BeginRun();
            if (elapsed < 0f) elapsed = 0f;
            _elapsed = elapsed;
            _nextSampleTime = elapsed;
            _nextStateTime = elapsed;
            RunSample s = Current.Samples[0];
            s.T = elapsed;
            Current.Samples[0] = s;
        }

        private void BeginRun()
        {
            State = RunState.Running;
            _elapsed = 0.0;
            LoadClock.Reset();
            _nextSampleTime = 0f;
            _nextStateTime = 0f;
            _itemsLast.Clear();
            _itemsFirst = true;

            Current = new Attempt();
            Current.AnchorLabel = _anchorLabel;
            Current.RecordedUtc = DateTime.UtcNow;
            Current.Channels = StateChannels ?? new string[0];
            Current.Route = Route ?? "";

            RunSample s;
            s.T = 0f;
            s.P = _anchor;
            s.Speed = 0f;
            Current.Samples.Add(s);
        }

        /// The run ended at `seconds`, before now (co-op's n/n, T-2806): the
        /// clock goes back there. Never forward. True when it moved.
        public bool EndAt(float seconds)
        {
            if (State != RunState.Running || !(seconds > 0f) || seconds >= Elapsed) return false;
            _elapsed = seconds;
            return true;
        }

        /// Ends the attempt and returns it, or null if none was running.
        public Attempt Finish()
        {
            if (State != RunState.Running || Current == null) { Abort(); return null; }

            Current.Duration = Elapsed;
            Current.Completed = true;
            Current.HasLoads = true;
            if (Current.Actors != null) Current.Actors.End();
            if (Current.Props != null) Current.Props.End();
            if (Current.Sky != null) Current.Sky.End();
            if (Current.Parts != null) Current.Parts.End();
            if (Current.Scene != null) Current.Scene.End();
            if (Current.Menus != null) Current.Menus.End();
            for (int i = 0; i < Current.Buildings.Count; i++)
            {
                RunBuilding b = Current.Buildings[i];
                b.Fit();   // a run watched before it is read from its file has the same boxes
                Current.Buildings[i] = b;
            }
            Current.Loads = LoadClock.Loads;
            Current.LoadTime = LoadClock.LoadTime;

            Attempt done = Current;
            State = RunState.Idle;
            Current = null;
            _elapsed = 0.0;
            return done;
        }
    }
}
