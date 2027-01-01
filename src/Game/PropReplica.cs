using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A picture and a sound of something thrown, or of its explosion, for
    // a replay (T-1190; decisions.md *Replays: bombs, bodies, prompts and
    // menus*). Never the thing itself: made under an inactive holder and
    // stripped of every script, collider and rigidbody before it is first
    // switched on, so no fuse starts and nothing is hit. All the harm of a
    // blast is in the Explode script's Start (IL, game-notes *Bombs as a
    // replay sees them*); a copy that keeps any script is thrown away.
    //
    // FROM: the prefab a throw instantiates, found by its name among the
    // item views' _worldPrefab / _altWorldPrefab and the items' thrower
    // prefabs. The explosion is an object already in the bomb, in its
    // Bomb.Explosion field; it gets a copy of its own.
    //
    // THE CLOCK: particles are stepped by the replay's clock
    // (ParticleSystem.Simulate), never playing by themselves.
    //
    // SOUND: the game's emitters (FMOD_StudioEventEmitter) hold the event's
    // path as data. Each gets a fresh one with that path on an object of
    // its own, which starts the sound when switched on and stops it when
    // switched off: a looping fuse ends with its bomb.
    // ------------------------------------------------------------------
    public sealed class PropReplica
    {
        /// How long a blast's light is seen. The game's own fade is a
        /// script or a clip, which a copy has not.
        private const float LightSeconds = 0.6f;

        public string Kind;
        public int User = -1;   // the track or blast it shows now
        public bool On;         // it was shown in the frame before

        private GameObject _holder;
        private Transform _body;
        // One particle system. Simulate takes the ones right below it along.
        private sealed class Layer
        {
            public ParticleSystem P;
            public int Part;     // of the thing's parts, -1 = none
            public int Top;      // the topmost of the systems it hangs under without a gap, or itself
            public float Since;  // its start on the run's clock, as it was last simulated
            public bool Seen;    // this frame
            public float From;   // this frame: when it came on
        }

        private readonly List<Layer> _layers = new List<Layer>();
        private Light[] _lights;
        private float[] _intensity;
        private readonly List<GameObject> _sounds = new List<GameObject>();
        private readonly List<string> _paths = new List<string>();
        private bool _sounding;
        private Component[] _parts;
        private bool[] _plain;       // on in the prefab
        private bool _seeing;
        private bool _piece;         // of something broken
        private ulong _seen;

        public string Report = "";

        public bool Alive { get { return _holder != null && _body != null; } }

        // --- the prefabs -----------------------------------------------------------

        private static Dictionary<string, GameObject> _prefabs;

        /// Between replays: prefabs can unload with a scene.
        public static void Forget() { _prefabs = null; _inHand = null; }

        // The models held in the hand: a multi-thrower shoots a copy of one where an item has no prefab for it
        // (IL, tasks/notes/pc-2026-12-22-il/a-bombs.md, 4). Asked last, so no other kind is taken from here.
        private static Dictionary<string, GameObject> _inHand;

        private static GameObject Prefab(string kind, bool blast)
        {
            if (_prefabs == null) ReadPrefabs();
            GameObject p;
            if (_prefabs.TryGetValue(kind, out p) && p != null) return p;
            p = LoosePrefabs.Thing(kind);
            if (p == null && blast) p = LoosePrefabs.Blast(kind);
            if (p == null && !blast) _inHand.TryGetValue(kind, out p);
            return p;
        }

        private static void ReadPrefabs()
        {
            _prefabs = new Dictionary<string, GameObject>();
            _inHand = new Dictionary<string, GameObject>();
            object inv = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Inventory");
            IDictionary views = inv != null ? ActorReplica.Member(inv, "_inventoryItemViewsCache") as IDictionary : null;
            if (views != null)
                foreach (object list in views.Values)
                {
                    IEnumerable each = list as IEnumerable;
                    if (each == null) continue;
                    foreach (object view in each)
                    {
                        AddPrefab(ActorReplica.Member(view, "_worldPrefab"));
                        AddPrefab(ActorReplica.Member(view, "_altWorldPrefab"));
                        AddTo(_inHand, ActorReplica.Member(view, "_held"));
                    }
                }
            object db = GameBridge.ReadStaticField("TheForest.Items.ItemDatabase", "_instance");
            IEnumerable items = db != null ? ActorReplica.Member(db, "_items") as IEnumerable : null;
            if (items != null) foreach (object item in items) 
            {
                AddPrefab(ActorReplica.Member(item, "_throwerProjectilePrefab"));
                AddPrefab(ActorReplica.Member(item, "_pickupPrefab"));
            }
        }

        private static void AddPrefab(object prefab) { AddTo(_prefabs, prefab); }

        private static void AddTo(Dictionary<string, GameObject> list, object prefab)
        {
            GameObject g = prefab as GameObject;
            Component c = prefab as Component;
            if (g == null && c != null) g = c.gameObject;
            if (g == null) return;
            string kind = PropSet.KindOf(g.name);
            if (!list.ContainsKey(kind)) list[kind] = g;
        }

        // --- built ---------------------------------------------------------------------

        /// The thing itself (`blast` false) or its explosion. Null with `why`.
        public static PropReplica Build(string kind, bool blast, out string why)
        {
            why = null;
            string way;
            string of = PropSet.WholeKind(kind, out way);
            GameObject prefab = Prefab(of, blast);
            if (prefab == null) { why = "the game has no '" + of + "' here"; return null; }
            PropReplica r = new PropReplica();
            r.Kind = kind;
            try
            {
                r._holder = new GameObject((blast ? "ForestOverlay_Blast_" : "ForestOverlay_Prop_") + kind.Replace('/', '_'));
                r._holder.SetActive(false);
                GameObject whole = UnityEngine.Object.Instantiate(prefab, r._holder.transform) as GameObject;
                if (whole == null) { why = "the prefab did not copy"; r.Destroy(); return null; }

                if (way.Length > 0)
                {
                    // A piece of it alone, in the size it has there; what holds it may be off until it breaks.
                    Transform piece = whole.transform.Find(way);
                    if (piece == null) { why = "'" + of + "' has no '" + way + "'"; r.Destroy(); return null; }
                    piece.SetParent(r._holder.transform, true);
                    UnityEngine.Object.DestroyImmediate(whole);
                    whole = piece.gameObject;
                    r._piece = true;
                }

                Component[] parts = PartsOf(whole);
                Type bombType = GameBridge.FindGameType("Bomb");
                Component bomb = bombType != null ? whole.GetComponentInChildren(bombType, true) : null;
                bool alone = blast && bomb == null && prefab == LoosePrefabs.Blast(kind);   // the worm's: the explosion is all there is
                if (bomb == null && !alone)
                {
                    // GetComponentInChildren(type, true) reads an inactive parent too, but not a missing type.
                    if (blast) { why = "'" + kind + "' has no explosion"; r.Destroy(); return null; }
                }
                GameObject explosion = bomb != null ? ActorReplica.Member(bomb, "Explosion") as GameObject : null;
                GameObject react = bomb != null ? ActorReplica.Member(bomb, "reactTrigger") as GameObject : null;
                if (blast && !alone)
                {
                    if (explosion == null || !explosion.transform.IsChildOf(whole.transform))
                    {
                        why = "'" + kind + "' has no explosion object";
                        r.Destroy();
                        return null;
                    }
                    explosion.transform.SetParent(r._holder.transform, true);
                    UnityEngine.Object.DestroyImmediate(whole);
                    whole = explosion;
                }
                else if (!blast)
                {
                    if (explosion != null && explosion.transform.IsChildOf(whole.transform) && explosion != whole) UnityEngine.Object.DestroyImmediate(explosion);
                    if (react != null && react.transform.IsChildOf(whole.transform) && react != whole) UnityEngine.Object.DestroyImmediate(react);
                }
                r._body = whole.transform;
                if (!blast)
                {
                    r._parts = parts;
                    r._plain = new bool[parts.Length];
                    for (int i = 0; i < parts.Length; i++)
                        if (parts[i] != null)   // null: went with the bomb's explosion
                            r._plain[i] = parts[i] is Renderer ? ((Renderer)parts[i]).enabled : ((Light)parts[i]).enabled;
                }

                List<Transform> at = new List<Transform>();
                List<string> paths = new List<string>();
                Type emitter = GameBridge.FindGameType("FMOD_StudioEventEmitter");
                // Only a bomb's and a blast's: an arrow's emitters wait for a hit, and the recorded sounds have it.
                if (emitter != null && (blast || bomb != null))
                {
                    Component[] all = whole.GetComponentsInChildren(emitter, true);
                    for (int i = 0; i < all.Length; i++)
                    {
                        string path = ActorReplica.Member(all[i], "path") as string;
                        if (string.IsNullOrEmpty(path)) continue;
                        at.Add(all[i].transform);
                        paths.Add(path);
                    }
                }

                int stripped = ArmsReplica.Strip(whole);
                int left = ArmsReplica.Remaining(whole);
                if (left > 0) { why = left + " component(s) of '" + kind + "' could not be removed"; r.Destroy(); return null; }
                // Its animators would run on real time, and their clips call scripts it no longer has.
                Animator[] anims = whole.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < anims.Length; i++) UnityEngine.Object.DestroyImmediate(anims[i]);

                r.TakeParticles(whole);
                r._lights = whole.GetComponentsInChildren<Light>(true);
                r._intensity = new float[r._lights.Length];
                for (int i = 0; i < r._lights.Length; i++) r._intensity[i] = r._lights[i].intensity;
                for (int i = 0; i < paths.Count; i++) r.AddSound(at[i], paths[i]);
                whole.SetActive(true);

                r.Report = (blast ? "explosion of '" : "'") + kind + "': " + whole.GetComponentsInChildren<Renderer>(true).Length + " renderer(s), " +
                           whole.GetComponentsInChildren<ParticleSystem>(true).Length + " particle system(s), " + r._lights.Length + " light(s), " +
                           stripped + " component(s) removed, " + anims.Length + " animator(s), sound " +
                           (paths.Count > 0 ? string.Join(" + ", paths.ToArray()) : "none") + Speeds(whole);
                return r;
            }
            catch (Exception e)
            {
                why = e.GetType().Name + ": " + e.Message;
                r.Destroy();
                return null;
            }
        }

        // Which of its particles don't run at the clock's speed.
        private static string Speeds(GameObject whole)
        {
            string s = "";
            ParticleSystem[] all = whole.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i].main.simulationSpeed != 1f) s += (s.Length == 0 ? ", speeds: " : ", ") + all[i].name + " " + all[i].main.simulationSpeed.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return s;
        }

        /// The renderers, then the lights: the order a recording counts them in (PropWatch.PartsOf).
        private static Component[] PartsOf(GameObject whole)
        {
            Renderer[] seen = whole.GetComponentsInChildren<Renderer>(true);
            Light[] lights = whole.GetComponentsInChildren<Light>(true);
            Component[] parts = new Component[seen.Length + lights.Length];
            seen.CopyTo(parts, 0);
            lights.CopyTo(parts, seen.Length);
            return parts;
        }

        /// How many parts a recording must speak of to fit this copy.
        public int Parts { get { return _parts != null ? _parts.Length : 0; } }

        /// The prefab's own look again, for a recording that says nothing of its parts.
        public void SeePlain()
        {
            if (!_seeing) return;
            _seeing = false;
            for (int i = 0; i < _parts.Length; i++)
            {
                Renderer r = _parts[i] as Renderer;
                Light l = _parts[i] as Light;
                if (r != null) r.enabled = _plain[i];
                if (l != null) l.enabled = _plain[i];
            }
        }

        /// Shows these parts and no other.
        public void See(ulong seen)
        {
            if (_seeing && _seen == seen) return;
            _seeing = true;
            _seen = seen;
            for (int i = 0; i < _parts.Length; i++)
            {
                if (_parts[i] == null) continue;   // the bomb's explosion was taken out
                bool on = (seen & (1UL << i)) != 0;
                Renderer r = _parts[i] as Renderer;
                Light l = _parts[i] as Light;
                if (r != null) r.enabled = on;
                if (l != null) l.enabled = on;
                if (!on) continue;
                // Off in the prefab until it is lit or broken: its other parts are set by their own bits.
                for (Transform t = _parts[i].transform; t != null && t != _body; t = t.parent) if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            }
        }

        private void TakeParticles(GameObject whole)
        {
            ParticleSystem[] all = whole.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < all.Length; i++)
            {
                ParticleSystem.MainModule main = all[i].main;
                main.playOnAwake = false;
                all[i].useAutoRandomSeed = false;   // a jump back shows the same burst
                all[i].randomSeed = (uint)(i + 1);
                Layer l = new Layer();
                l.P = all[i];
                l.Part = -1;
                for (int k = 0; _parts != null && k < _parts.Length; k++)
                    if (_parts[k] != null && _parts[k] is ParticleSystemRenderer && _parts[k].transform == all[i].transform) l.Part = k;   // null: went with the bomb's explosion
                // Simulate goes from a system to the systems right below it and stops at a
                // plain object, so one that hangs under a plain object is stepped by itself.
                l.Top = _layers.Count;
                for (int k = 0; k < _layers.Count; k++)   // parents come first in the list
                    if (all[i].transform.parent == _layers[k].P.transform) l.Top = _layers[k].Top;
                _layers.Add(l);
            }
        }

        private void AddSound(Transform at, string path)
        {
            GameObject g = SoundStage.NewEmitter(at, path);
            if (g == null) return;
            _sounds.Add(g);
            _paths.Add(path);
        }

        public bool Plays(string path) { return _paths.Contains(path); }

        public void Destroy()
        {
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
            _holder = null;
            _body = null;
        }

        // --- shown -----------------------------------------------------------------------

        public void Place(Vector3 position, Quaternion rotation, bool turn)
        {
            _body.position = position;
            if (turn) _body.rotation = rotation;
        }

        /// Off, or on at this moment of its life. `flash`: its light dies away
        /// (a blast). `start`: when it came. `o`: the recorded thing it shows at `t`, null for a blast.
        public void Show(EffectMove move, float by, float start, bool flash, PropTrack o, float t)
        {
            On = move != EffectMove.Off;
            if (!On)
            {
                Sound(false);
                if (_holder.activeSelf) _holder.SetActive(false);
                return;
            }
            if (!_holder.activeSelf) _holder.SetActive(true);
            bool states = o != null && _seeing && o.States.Count > 0 && o.Parts == Parts;
            for (int i = 0; i < _layers.Count; i++)
            {
                // A splash or a flame has the age of its own start, not of the throw.
                Layer l = _layers[i];
                l.Seen = !states || l.Part < 0 || (_seen & (1UL << l.Part)) != 0;
                l.From = states && l.Part >= 0 && l.Seen ? o.SeenSince(t, l.Part) : start;
            }
            for (int i = 0; i < _layers.Count; i++) if (_layers[i].Top == i) Step(i, move, by, t);
            if (!flash) return;
            float left = Mathf.Clamp01(1f - (t - start) / LightSeconds);
            for (int i = 0; i < _lights.Length; i++) _lights[i].intensity = _intensity[i] * left;
        }

        // A topmost system and all below it. In one go when the ones that are
        // seen came on together (one may feed another), whether the topmost
        // is seen itself or not; else each by itself at its own age.
        private void Step(int top, EffectMove move, float by, float t)
        {
            Layer first = null;
            bool together = true, going = true;
            for (int i = top; i < _layers.Count; i++)
            {
                Layer l = _layers[i];
                if (l.Top != top || !l.Seen) continue;
                if (first == null) first = l;
                if (l.From != first.From) together = false;
                if (l.Since != l.From) going = false;
            }
            if (first == null)
            {
                for (int i = top; i < _layers.Count; i++) if (_layers[i].Top == top) _layers[i].Since = float.NaN;
                return;
            }
            if (together && !_piece)
            {
                Simulate(_layers[top].P, true, move == EffectMove.Jump || !going, move, by, t - first.From);
                for (int i = top; i < _layers.Count; i++) if (_layers[i].Top == top) _layers[i].Since = first.From;
                return;
            }
            for (int i = top; i < _layers.Count; i++)
            {
                Layer l = _layers[i];
                if (l.Top != top) continue;
                // Begun anew Simulate leaves a system's own speed out, playing on it does not (live, 2027-01-01). What was
                // seen to be right before is left as it is.
                float speed = _piece ? l.P.main.simulationSpeed : 1f;
                if (l.Seen) Simulate(l.P, false, move == EffectMove.Jump || l.Since != l.From, move, by, (t - l.From) * speed);
                l.Since = l.Seen ? l.From : float.NaN;
            }
        }

        private static void Simulate(ParticleSystem p, bool below, bool afresh, EffectMove move, float by, float age)
        {
            if (!afresh && move == EffectMove.Hold) return;
            // Begun anew and past its end, Simulate left the particles it had (live, 2027-01-01).
            if (afresh) p.Clear(below);
            // Not in Unity's fixed steps when it plays on: a slow replay's frame is shorter than one.
            p.Simulate(afresh ? Mathf.Max(0f, age) : by, below, afresh, afresh);
        }

        public void Sound(bool on)
        {
            if (_sounding == on) return;
            _sounding = on;
            for (int i = 0; i < _sounds.Count; i++) if (_sounds[i] != null) _sounds[i].SetActive(on);
        }
    }
}
