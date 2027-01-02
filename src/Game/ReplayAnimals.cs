using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The watcher's own live animals, and all dead bodies, are not drawn during a replay
    // (T-2331, for every run since T-2838; the author, 2026-12-24:
    // hiding what would interfere with the replay "makes complete sense").
    // PC 2026-12-24 (I-1206): live birds stayed drawn in a replay, 869 of
    // 869 readings, and one hung in front of the paused camera.
    //
    // HIDE ONLY, and nothing of theirs is changed for longer than a
    // camera's draw: as a camera begins to cull (Camera.onPreCull) each of
    // their renderers gets a material that draws nothing, and its own
    // materials back when that same camera has drawn (onPostRender).
    // Cameras it draws inside itself meanwhile (the game's shadow cameras
    // render from the main camera's own pre-cull) find them hidden and put
    // nothing back. A camera that begins to cull and never says it has
    // drawn (the game's "Sunshine Cascade Camera 0", PC 2026-12-24) is
    // found out at the next Update, where its leftovers are put back; from
    // then on the next camera that culls takes the hidden animals over and
    // puts them back at its own draw. So between frames every renderer is
    // as the game left it (but for the one frame that finds such a camera
    // out, and a frame in which such a camera is the last to cull), and
    // there is no state to put back at ESC, RESTART, a Quick load or the
    // title: Back() stops the hooks and puts back what is out.
    //
    // NOT `enabled = false` (the first build, PC 2026-12-24 on v0.24.506):
    // a renderer that is off for every cull is never "visible", and the
    // game's animalAI switches the animator off for an animal that is not
    // visible, over 10 m away and behind the player: raccoons, squirrels,
    // deer and boars stood still for the whole replay. A renderer that is
    // on and drawn with a material that leaves the picture as it is stays
    // visible to the game. The material: the engine's own
    // Hidden/Internal-Colored (the overlay draws with it everywhere) with
    // blend "nothing of mine, all of what is there", no depth write; it
    // has no shadow pass, so no shadow either.
    // They still move, sound and collide: not covered.
    // A hidden animal that burns: the game's flame is an object of its own
    // (no child of the animal; PC 2026-12-24 on v0.24.510, I-1245: the
    // flames stayed in the air), so each hidden animal's fire markers are
    // asked every frame for their live flame, which is hidden the same way
    // until the game destroys it.
    //
    // Which animals: Game/ActorReader.LiveAnimals (the creatures pool's
    // animals, fish and sharks; the birds; the geese), asked twice a
    // second. A replay's own copies are in none of those lists.
    //
    // THE DEAD (PC 2026-12-31: a cannibal killed before WATCH, or as it began,
    // lay in the replay): bodies of cannibals and animals and the pieces cut
    // or blown off them, by Game/BodyWatch.Lying. Hidden the same way, so
    // nothing of them changes: they lie there to be searched and cut as
    // before. One that comes during the replay is met before the first camera
    // draws it. Flames and what else gets hung on a body: its parts are
    // read again twice a second (so such a thing can be seen that long). An
    // enemy that is dying as the replay begins is in no list of the living
    // and has no body yet for up to 4 s: not drawn either, and not frozen,
    // so that it ends as it would have.
    // What the watcher's cannibals and birds DROPPED (Game/DeadDrops, T-2840)
    // is left out in the same way: their clubs, a tooth, a feather.
    // Only ever called from WATCH.
    // ------------------------------------------------------------------
    public static class ReplayAnimals
    {
        private const float SweepEvery = 0.5f;

        private sealed class One
        {
            public GameObject Root;
            public bool Dead;            // or dropped by one
            public bool Drop;
            public Renderer[] Parts;     // every renderer under it (inactive children too); of a live one read once
            public Material[][] Own;     // each one's own materials, as last read
            public Component[] Fires;    // its fire markers (null: none, or a flame itself)
            public GameObject[] Flame;   // a marker: the flame of the game's that is held already
        }

        private struct Swapped
        {
            public One Of;
            public int Part;
        }

        private static readonly List<One> _held = new List<One>();
        private static readonly List<GameObject> _live = new List<GameObject>();
        private static readonly List<Swapped> _off = new List<Swapped>();   // drawn as nothing for the camera drawing now
        private static readonly List<Material[]> _blank = new List<Material[]>();   // by length: that many of the material below
        private static Material _nothing;
        private static readonly List<Renderer> _partsRead = new List<Renderer>();
        private static readonly List<GameObject> _dropped = new List<GameObject>();
        private static int _lain;    // BodyWatch.Lain as the bodies were last taken in
        private static bool _on;
        private static float _nextSweep;

        // The material that leaves the picture as it is; null = this game has no such shader.
        private static Material Nothing()
        {
            if (_nothing != null) return _nothing;
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) return null;
            _nothing = new Material(shader);
            _nothing.hideFlags = HideFlags.HideAndDontSave;
            _nothing.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            _nothing.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            _nothing.SetInt("_ZWrite", 0);
            _nothing.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            _nothing.SetColor("_Color", new Color(0f, 0f, 0f, 0f));
            return _nothing;
        }

        private static Material[] Blank(int n)
        {
            while (_blank.Count <= n)
            {
                Material[] m = new Material[_blank.Count];
                for (int i = 0; i < m.Length; i++) m[i] = _nothing;
                _blank.Add(m);
            }
            return _blank[n];
        }

        /// Animals hidden now (for the log and the tests of the PC).
        public static int Count { get { return _held.Count; } }

        /// From the start of a replay of a run that changed `world`. Returns what happened, for the log.
        public static string Hide(BepInEx.Logging.ManualLogSource log, ForestOverlay.Data.WorldSet world)
        {
            if (_on) return "already hidden";
            // With recording switched off there is no reader yet: one of its own, for its lists only.
            if (ActorReader.Last == null) new ActorReader(log);
            if (Nothing() == null) return "left in (no shader to hide them with)";
            _on = true;
            _lain = -1;
            DeadDrops.Begin(world);
            Camera.onPreCull += BeforeCull;
            Camera.onPostRender += AfterDraw;
            Sweep();
            Flames();
            int dead = 0, drops = 0;
            for (int i = 0; i < _held.Count; i++)
            {
                if (_held[i].Drop) drops++;
                else if (_held[i].Dead) dead++;
            }
            return _held.Count - dead - drops + " not drawn during the replay, nor " + dead + " bodies and pieces of the dead" +
                   (drops > 0 ? ", nor " + drops + " club(s), teeth and feathers they dropped" : "") +
                   (BodyWatch.Watching ? "" : " (they are not watched, [Runs] RecordActors is off)");
        }

        /// Every frame of the replay: the list follows what the game has out.
        public static void Hold()
        {
            if (!_on) return;
            // Nothing should be left over from a camera. If something is, the camera they were
            // hidden for never said it had drawn: it is not waited for again.
            if (_off.Count > 0 && _by != null) _silent.Add(_by.GetInstanceID());
            PutBack();
            if (Time.unscaledTime >= _nextSweep) Sweep();
            Flames();   // after the sweep: an animal first seen burning has its flame held at once
        }

        /// The replay is over (its end, a restore under it, the title): drawn again from the
        /// next camera on. The number that were hidden, -1 when nothing was held.
        public static int Back()
        {
            if (!_on) return -1;
            _on = false;
            Camera.onPreCull -= BeforeCull;
            Camera.onPostRender -= AfterDraw;
            PutBack();
            int n = _held.Count;
            _held.Clear();
            _live.Clear();
            _dropped.Clear();
            _partsRead.Clear();
            return n;
        }

        // The flames the game has lit on a hidden animal since the last frame: held like an
        // animal of their own. A field read a fire marker of each hidden animal, every frame.
        private static void Flames()
        {
            try
            {
                for (int i = _held.Count - 1; i >= 0; i--)   // backwards: what is added here has no markers
                {
                    One a = _held[i];
                    if (a.Fires == null || a.Root == null) continue;
                    for (int k = 0; k < a.Fires.Length; k++)
                    {
                        GameObject flame = ActorFire.FlameOf(a.Fires[k]);
                        if (flame == null || ReferenceEquals(flame, a.Flame[k])) continue;
                        a.Flame[k] = flame;
                        One f = new One();
                        f.Root = flame;
                        f.Parts = flame.GetComponentsInChildren<Renderer>(true);
                        f.Own = new Material[f.Parts.Length][];
                        _held.Add(f);
                    }
                }
            }
            catch (Exception) { }
        }

        private static void Sweep()
        {
            _nextSweep = Time.unscaledTime + SweepEvery;
            _live.Clear();
            try { ActorReader.Last.LiveAnimals(_live); ReplayEnemies.Unlisted(_live); }
            catch (Exception) { return; }   // the list stays as it was
            for (int i = 0; i < _live.Count; i++)
            {
                GameObject go = _live[i];
                One had = null;
                for (int k = 0; k < _held.Count && had == null; k++) if (ReferenceEquals(_held[k].Root, go)) had = _held[k];
                if (had == null)
                {
                    had = new One();
                    had.Root = go;
                    had.Parts = go.GetComponentsInChildren<Renderer>(true);
                    had.Own = new Material[had.Parts.Length][];
                    had.Fires = ActorFire.Spawners(go, null);
                    if (had.Fires != null) had.Flame = new GameObject[had.Fires.Length];
                    _held.Add(had);
                }
            }
            // One the game parked or pooled stays known (a bird switched on again is hidden from
            // its first frame, not at the next look); only a destroyed one goes.
            for (int i = _held.Count - 1; i >= 0; i--) if (_held[i].Root == null) _held.RemoveAt(i);
            _live.Clear();
            for (int i = 0; i < _held.Count; i++) if (_held[i].Dead) ReadAgain(_held[i]);
            Dead();
            Dropped(true);
        }

        private static void Dropped(bool again)
        {
            DeadDrops.New(_dropped, again);
            if (_dropped.Count == 0) return;
            for (int i = 0; i < _dropped.Count; i++) Lay(_dropped[i], true);
            _dropped.Clear();
        }

        private static void Lay(GameObject go, bool drop)
        {
            One one = new One();
            one.Root = go;
            one.Dead = true;
            one.Drop = drop;
            one.Parts = go.GetComponentsInChildren<Renderer>(true);
            one.Own = new Material[one.Parts.Length][];
            _held.Add(one);
        }

        // The bodies not known yet. Asked before each camera: one number is compared.
        private static void Dead()
        {
            if (_lain == BodyWatch.Lain) return;
            _lain = BodyWatch.Lain;
            List<Transform> lying = BodyWatch.Lying;
            for (int i = 0; i < lying.Count; i++)
            {
                if (lying[i] == null) continue;
                GameObject go = lying[i].gameObject;
                bool known = false;
                for (int k = 0; k < _held.Count && !known; k++) known = ReferenceEquals(_held[k].Root, go);
                if (!known) Lay(go, false);
            }
        }

        private static bool Has(List<Renderer> all, int first, Renderer r)
        {
            for (int i = 0; i < first; i++) if (ReferenceEquals(all[i], r)) return true;
            return false;
        }

        // Between two draws only (nothing is out then).
        private static void ReadAgain(One one)
        {
            if (one.Root == null || !one.Root.activeInHierarchy) return;
            one.Root.GetComponentsInChildren<Renderer>(true, _partsRead);
            // A part the game has taken off the body meanwhile is still a piece of it.
            int under = _partsRead.Count;
            for (int i = 0; i < one.Parts.Length; i++)
            {
                Renderer r = one.Parts[i];
                if (r != null && !Has(_partsRead, under, r)) _partsRead.Add(r);
            }
            bool same = _partsRead.Count == one.Parts.Length;
            for (int i = 0; same && i < one.Parts.Length; i++) same = ReferenceEquals(one.Parts[i], _partsRead[i]);
            if (same) return;
            one.Parts = _partsRead.ToArray();
            one.Own = new Material[one.Parts.Length][];
        }

        private static Camera _by;   // the camera they are off for
        // Cameras that began to cull and never said they had drawn (by instance id; Hold() finds
        // them). The game's "Sunshine Cascade Camera 0" calls onPreCull and no onPostRender (PC
        // 2026-12-24 on v0.24.508: with it as the owner nothing was put back until the next
        // Update, so the animals carried the see-through material at the end of every frame).
        private static readonly HashSet<int> _silent = new HashSet<int>();

        private static bool Ours(Material m)
        {
            // Ours, or a copy some script made of it. (An animal whose own material had this
            // shader would only stay drawn; none is known to.)
            return m != null && (ReferenceEquals(m, _nothing) || ReferenceEquals(m.shader, _nothing.shader));
        }

        private static void BeforeCull(Camera cam)
        {
            if (!_on) return;
            // A camera drawn inside another's draw: they are off already, and stay off until the outer one ends.
            if (_off.Count > 0 && _by != null && !ReferenceEquals(_by, cam))
            {
                // Hidden for a camera that says when it has drawn: it puts them back. Hidden for
                // one that never does: this later camera takes them over, so they come back when
                // it has drawn.
                if (!_silent.Contains(_by.GetInstanceID())) return;
                _by = cam;
                return;
            }
            _by = cam;
            try
            {
                Dead();
                Dropped(false);
                for (int i = 0; i < _held.Count; i++)
                {
                    One a = _held[i];
                    if (a.Root == null || !a.Root.activeInHierarchy) continue;
                    for (int k = 0; k < a.Parts.Length; k++)
                    {
                        Renderer r = a.Parts[k];
                        if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                        // Its own materials as they are now. One with a single material is read again
                        // only when the game changed it (asking for the list makes a new array each
                        // time); one with several is read at every draw, so a change the game makes
                        // to any of them during the replay is kept.
                        Material first = r.sharedMaterial;
                        if (Ours(first)) continue;   // hidden already
                        Material[] own = a.Own[k];
                        if (own == null || own.Length != 1 || !ReferenceEquals(own[0], first))
                        {
                            own = r.sharedMaterials;
                            a.Own[k] = own;
                        }
                        if (own.Length == 0) continue;
                        r.sharedMaterials = Blank(own.Length);
                        Swapped w;
                        w.Of = a;
                        w.Part = k;
                        _off.Add(w);
                    }
                }
            }
            catch (Exception) { }
        }

        private static void AfterDraw(Camera cam)
        {
            // A camera that says it has drawn is waited for again (it may have missed one report).
            if (cam != null && _silent.Count > 0) _silent.Remove(cam.GetInstanceID());
            // The camera they were hidden for has drawn; or they are held by one that never
            // says so (it cannot be waited for) and another camera has just drawn.
            if (ReferenceEquals(_by, cam) || (_by != null && _off.Count > 0 && _silent.Contains(_by.GetInstanceID()))) PutBack();
        }

        private static void PutBack()
        {
            for (int i = 0; i < _off.Count; i++)
            {
                try
                {
                    One a = _off[i].Of;
                    Renderer r = a.Parts[_off[i].Part];
                    if (r != null && Ours(r.sharedMaterial)) r.sharedMaterials = a.Own[_off[i].Part];
                }
                catch (Exception) { }
            }
            _off.Clear();
            _by = null;
        }
    }
}
