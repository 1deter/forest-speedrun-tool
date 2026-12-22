using System;
using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The recorded switches (Data/HeldFxTrack) on the copy's held models
    // (Game/ArmsReplica): flames, lights, a weapon on fire, the logs.
    //
    // A copy is made of the WATCHER's model, so it came with the watcher's
    // flame, lit or not, and kept it. Rest() first puts it to what a run
    // without a recording is shown with: the lighter and the flashlight on
    // while held (they come on by themselves in the hand), nothing burning.
    // Then the run's own states go over it.
    //
    // The scripts are gone from the copy, so what they did every frame is done
    // here: a flame's flicker, a running sound, the fire on a weapon. That
    // fire's particles leave the hand in the game (weaponFireParticleController
    // unparents them) and follow it; the copy's just stay on the weapon.
    // ------------------------------------------------------------------
    public sealed class HeldFxCopy
    {
        private sealed class Flickering
        {
            public Light Light;
            public float Min, Max, Speed, Seed;
        }

        private sealed class Part
        {
            public int Id;
            public bool Root;          // the item's own object: SetHeld switches it
            public GameObject Go;
            public Renderer Mesh;
            public Light Light;
            public GameObject Fire;    // the burning flame, made up front
            public Material Own, Alight;
            public string Loop;        // its running sound, while it is on
            public GameObject Sound;
            public int Now = -1;
            // What it was before a run was put on it.
            public bool WasActive, WasShown, WasLit;
            public float WasLevel;
        }

        private readonly ManualLogSource _log;
        private readonly FigureLook _look;
        private readonly List<Flickering> _flicker = new List<Flickering>();
        private readonly List<Part> _parts = new List<Part>();   // one per track part; null = not on this copy
        private HeldFxTrack _track;
        private HeldFxTrack.Cursor _cursor;
        private int _strikes = -1, _flame = -1;
        private float _t = -1f;
        private string _strikeSound;
        private Transform _soundAt;

        public HeldFxCopy(FigureLook look, ManualLogSource log) { _look = look; _log = log; }

        // --- a fresh copy ------------------------------------------------------------

        /// `copy` was just made of `live` (same shape, scripts gone): the
        /// watcher's own flames off, its lights' flicker noted.
        public void Rest(GameObject live, GameObject copy)
        {
            Transform l = live.transform, c = copy.transform;
            Flickers(l, c, HeldFx.Flicker, "_minIntensity", "_maxIntensity", "_flickerSpeed", 0.2f, 0.3f, 8f);
            Flickers(l, c, HeldFx.FlickerPlain, "minIntensity", "maxIntensity", "timeMult", 0.45f, 1.25f, 1f);
            Component[] found = Of(live, HeldFx.Battery);
            for (int i = 0; i < found.Length; i++)
            {
                float high = HeldFx.Number(found[i], "_highBatteryIntensity", 0.45f);
                Shine(On(l, c, HeldFx.Field<Light>(found[i], "_mainLight")), high);
                Shine(On(l, c, HeldFx.Field<Light>(found[i], "_fillLight")), high * 0.5f);
            }
            found = Of(live, HeldFx.Cloth);
            for (int i = 0; i < found.Length; i++)
            {
                Renderer r = found[i].GetComponent<Renderer>();
                Transform at = r == null ? null : Twin(l, c, r.transform);
                if (at != null) at.GetComponent<Renderer>().enabled = false;   // no cloth wrapped
                Switch(l, c, HeldFx.Field<GameObject>(found[i], "_customFireEffect"), false);
            }
            found = Of(live, HeldFx.Lightable);
            for (int i = 0; i < found.Length; i++) Switch(l, c, HeldFx.Field<GameObject>(found[i], "fire"), false);
            found = Of(live, HeldFx.LightableFlare);
            for (int i = 0; i < found.Length; i++) Switch(l, c, HeldFx.Field<GameObject>(found[i], "fire"), false);
            found = Of(live, HeldFx.HeldFlare);
            for (int i = 0; i < found.Length; i++) Switch(l, c, HeldFx.Field<GameObject>(found[i], "_flareLight"), false);
            Switch(l, c, HeldFx.Special(HeldFxTrack.LighterFlameId), true);
            Switch(l, c, HeldFx.Special(HeldFxTrack.PlayerFlamesId), false);
            Switch(l, c, HeldFx.Special(HeldFxTrack.FirstLogId), false);
            Switch(l, c, HeldFx.Special(HeldFxTrack.SecondLogId), false);
        }

        private static readonly Component[] None = new Component[0];

        private static Component[] Of(GameObject live, Type t)
        {
            return t == null ? None : live.GetComponentsInChildren(t, true);
        }

        /// The copy's object at the place `of` has under the live one; null when it is not under it.
        private static Transform Twin(Transform live, Transform copy, Transform of)
        {
            string path = of == null ? null : HeldFx.Path(live, of);
            return path == null ? null : path.Length == 0 ? copy : copy.Find(path);
        }

        private static Light On(Transform live, Transform copy, Light of)
        {
            Transform t = of == null ? null : Twin(live, copy, of.transform);
            return t == null ? null : t.GetComponent<Light>();
        }

        private static void Shine(Light l, float intensity)
        {
            if (l == null) return;
            l.enabled = true;
            l.intensity = intensity;
        }

        private static void Switch(Transform live, Transform copy, GameObject of, bool on)
        {
            Transform t = of == null ? null : Twin(live, copy, of.transform);
            if (t != null && t != copy) t.gameObject.SetActive(on);
        }

        private void Flickers(Transform live, Transform copy, Type script, string min, string max, string speed, float min0, float max0, float speed0)
        {
            Component[] found = Of(live.gameObject, script);
            for (int i = 0; i < found.Length; i++)
            {
                Flickering f = new Flickering();
                f.Light = On(live, copy, found[i].GetComponent<Light>());
                if (f.Light == null) continue;
                f.Min = HeldFx.Number(found[i], min, min0);
                f.Max = HeldFx.Number(found[i], max, max0);
                f.Speed = HeldFx.Number(found[i], speed, speed0);
                f.Seed = UnityEngine.Random.Range(0f, 65535f);
                _flicker.Add(f);
            }
        }

        // --- a run --------------------------------------------------------------------

        /// The run whose states are shown from here on (null = none recorded:
        /// the rest state). `copyOf` gives the copy's model of an item, `liveOf`
        /// the watcher's; `src` and `body` are the player's body and its copy.
        /// Makes the flames its weapons need: a hitch, so not mid-replay.
        public void Use(HeldFxTrack track, Func<int, GameObject> liveOf, Func<int, GameObject> copyOf, Transform src, Transform body)
        {
            if (ReferenceEquals(_track, track)) return;
            Clear();
            _track = track;
            if (track == null || !track.HasAny) return;
            bool[] burns = new bool[track.Parts.Count];
            for (int i = 0; i < track.Keys.Count; i++)
                if ((track.Keys[i].State & HeldFxTrack.Burning) != 0) burns[track.Keys[i].Part] = true;
            int missing = 0;
            string first = null;
            for (int i = 0; i < track.Parts.Count; i++)
            {
                Part p = null;
                if (track.Parts[i] != HeldFxTrack.Strikes)
                {
                    try { p = Find(track.Parts[i], burns[i], liveOf, copyOf, src, body); }
                    catch (Exception ex) { if (_log != null) _log.LogWarning("Held lights: " + track.Parts[i] + " not set up (" + ex.GetType().Name + " " + ex.Message + ")."); }
                    if (p == null) { missing++; if (first == null) first = track.Parts[i]; }
                }
                _parts.Add(p);
            }
            _cursor = new HeldFxTrack.Cursor(track);
            _strikeSound = HeldFx.StrikeSound(out _soundAt);
            if (_log != null)
                _log.LogInfo("Held lights: " + track.Parts.Count + " parts and " + track.Keys.Count + " changes in the run, " +
                             (missing == 0 ? "all on the copy." : missing + " not on the copy (first: " + first + ")."));
        }

        private Part Find(string key, bool burns, Func<int, GameObject> liveOf, Func<int, GameObject> copyOf, Transform src, Transform body)
        {
            int id;
            string path;
            if (!HeldFxTrack.Split(key, out id, out path)) return null;
            Transform live, at;
            if (id < 0)
            {
                GameObject go = HeldFx.Special(id);
                live = go != null ? go.transform : null;
                at = live != null && src != null ? Twin(src, body, live) : null;
                if (at == null && live != null) at = InHand(live, liveOf, copyOf);
            }
            else
            {
                GameObject l = liveOf(id), c = copyOf(id);
                live = l == null ? null : path.Length == 0 ? l.transform : l.transform.Find(path);
                at = c == null ? null : path.Length == 0 ? c.transform : c.transform.Find(path);
            }
            if (at == null) return null;
            Part p = new Part();
            p.Id = id;
            p.Root = id >= 0 && path.Length == 0;
            p.Go = at.gameObject;
            p.Mesh = at.GetComponent<Renderer>();
            p.Light = at.GetComponent<Light>();
            p.WasActive = p.Go.activeSelf;
            p.WasShown = p.Mesh != null && p.Mesh.enabled;
            p.WasLit = p.Light != null && _look.LightOn(p.Light);
            p.WasLevel = p.Light != null ? p.Light.intensity : 0f;
            if (live != null)
            {
                p.Loop = HeldSound.LoopOf(live.gameObject);
                if (burns) Ignite(p, live, id < 0 ? null : liveOf(id), id < 0 ? null : copyOf(id));
            }
            return p;
        }

        /// The lighter's flame hangs on the lighter, which is not under the
        /// player's body while it is put away.
        private static Transform InHand(Transform live, Func<int, GameObject> liveOf, Func<int, GameObject> copyOf)
        {
            GameObject l = liveOf(ArmsReplica.LighterItem), c = copyOf(ArmsReplica.LighterItem);
            return l == null || c == null ? null : Twin(l.transform, c.transform, live);
        }

        /// The fire the game puts on a burning cloth or torch, from the same
        /// prefab, off until the run lights it.
        private void Ignite(Part p, Transform live, GameObject liveItem, GameObject copyItem)
        {
            Component burner = HeldFx.Cloth != null ? live.GetComponent(HeldFx.Cloth) : null;
            bool cloth = burner != null;
            if (burner == null && HeldFx.Burnable != null) burner = live.GetComponent(HeldFx.Burnable);
            if (burner == null) return;
            p.Alight = HeldFx.Field<Material>(burner, "_burningMat");
            object prefab = HeldFx.Field<object>(burner, "_weaponFirePrefab");
            GameObject from = prefab as GameObject;
            if (from == null && prefab is Component) from = ((Component)prefab).gameObject;
            if (from == null) { if (_log != null) _log.LogWarning("Held lights: no fire to show on " + live.name + "."); return; }
            Transform spawn = HeldFx.Field<Transform>(burner, "_weaponFireSpawn");
            Transform on = spawn == null || liveItem == null || copyItem == null ? null : Twin(liveItem.transform, copyItem.transform, spawn);
            GameObject temp = new GameObject("ForestOverlay_HeldFireTemp");
            temp.SetActive(false);   // its scripts never wake (Game/ArmsReplica)
            GameObject fire = UnityEngine.Object.Instantiate(from, temp.transform) as GameObject;
            if (fire != null)
            {
                ArmsReplica.Strip(fire);
                if (ArmsReplica.Remaining(fire) == 0)
                {
                    // The game's strength of it (IL): the particle size, 1.2, times 3/7 (a cloth) or 6/7.
                    float strength = HeldFx.Number(burner, "_fireParticleSize", 1.2f) * (cloth ? 3f : 6f) / 7f * HeldFx.Number(burner, "_firelightIntensityRatio", 1f);
                    Light[] lights = fire.GetComponentsInChildren<Light>(true);
                    for (int i = 0; i < lights.Length; i++) { lights[i].enabled = true; lights[i].intensity = strength; }
                    fire.SetActive(false);
                    fire.transform.SetParent(on != null ? on : p.Go.transform, false);
                    fire.transform.localPosition = Vector3.zero;
                    fire.transform.localRotation = Quaternion.identity;
                    _look.Add(fire);
                    p.Fire = fire;
                    if (p.Loop == null) p.Loop = HeldSound.LoopOf(from);
                }
            }
            UnityEngine.Object.Destroy(temp);
        }

        // --- every frame ----------------------------------------------------------------

        /// The states at `t`. `heard`: a replay is playing at its time (its
        /// sounds go with it); not a paused one, nor a run's ghost.
        public void Show(float t, bool heard)
        {
            for (int i = 0; i < _flicker.Count; i++)
            {
                Flickering f = _flicker[i];
                if (f.Light != null && f.Light.isActiveAndEnabled)
                    f.Light.intensity = Mathf.Lerp(f.Min, f.Max, Mathf.PerlinNoise(f.Seed, Time.time * f.Speed));
            }
            if (_cursor == null) return;
            bool on = heard && _t >= 0f && t > _t && t - _t < 0.5f;   // not over a jump on the bar
            _t = t;
            if (_cursor.MoveTo(t))
            {
                bool strike = false;
                for (int i = 0; i < _parts.Count; i++)
                {
                    int s = _cursor.State[i];
                    if (s < 0) continue;
                    Part p = _parts[i];
                    if (p == null)
                    {
                        if (_track.Parts[i] != HeldFxTrack.Strikes) continue;
                        if (s > _strikes && _strikes >= 0) strike = true;   // one that failed
                        _strikes = s;
                        continue;
                    }
                    if (p.Id == HeldFxTrack.LighterFlameId)
                    {
                        if (_flame == 0 && (s & HeldFxTrack.Active) != 0) strike = true;   // the one that lit it
                        _flame = s & HeldFxTrack.Active;
                    }
                    Set(p, s, _cursor.Level[i]);
                }
                if (strike && on && !string.IsNullOrEmpty(_strikeSound)) UiSound.Play(_strikeSound, HandAt(), _log);
            }
            Loops(heard);
        }

        private Vector3 HandAt()
        {
            for (int i = 0; i < _parts.Count; i++)
                if (_parts[i] != null && _parts[i].Id == HeldFxTrack.LighterFlameId) return _parts[i].Go.transform.position;
            return _soundAt != null ? _soundAt.position : Vector3.zero;
        }

        private void Set(Part p, int s, float level)
        {
            if (p.Go == null) return;
            if (s != p.Now)
            {
                p.Now = s;
                bool active = (s & HeldFxTrack.Active) != 0;
                if (!p.Root && p.Go.activeSelf != active) p.Go.SetActive(active);
                if (p.Mesh != null) p.Mesh.enabled = (s & HeldFxTrack.Shown) != 0;
                if (p.Light != null) _look.SetLight(p.Light, (s & HeldFxTrack.Lit) != 0);
                Burn(p, (s & HeldFxTrack.Burning) != 0);
            }
            if (level >= 0f && p.Light != null) p.Light.intensity = level;
        }

        private static void Burn(Part p, bool on)
        {
            if (p.Fire != null && p.Fire.activeSelf != on) p.Fire.SetActive(on);
            if (p.Alight == null || p.Mesh == null) return;
            if (on && p.Own == null) { p.Own = p.Mesh.sharedMaterial; p.Mesh.sharedMaterial = p.Alight; }
            else if (!on && p.Own != null) { p.Mesh.sharedMaterial = p.Own; p.Own = null; }
        }

        private void Loops(bool heard)
        {
            for (int i = 0; i < _parts.Count; i++)
            {
                Part p = _parts[i];
                if (p == null || p.Loop == null || p.Go == null) continue;
                bool on = heard && (p.Fire != null ? p.Fire.activeInHierarchy : p.Go.activeInHierarchy);
                if (on == (p.Sound != null)) continue;
                if (on) { p.Sound = HeldSound.Start(p.Loop, p.Go.transform, _log); if (p.Sound == null) p.Loop = null; }
                else { UnityEngine.Object.Destroy(p.Sound); p.Sound = null; }
            }
        }

        /// The copy is hidden or a replay ended: its sounds stop with it.
        public void Quiet() { Loops(false); }

        /// Every part back to what it was before the run.
        private void Clear()
        {
            Loops(false);
            for (int i = 0; i < _parts.Count; i++)
            {
                Part p = _parts[i];
                if (p == null || p.Go == null) continue;
                Burn(p, false);
                if (p.Fire != null) UnityEngine.Object.Destroy(p.Fire);
                if (!p.Root) p.Go.SetActive(p.WasActive);
                if (p.Mesh != null) p.Mesh.enabled = p.WasShown;
                if (p.Light != null) { _look.SetLight(p.Light, p.WasLit); p.Light.intensity = p.WasLevel; }
            }
            _parts.Clear();
            _cursor = null;
            _track = null;
            _strikes = -1;
            _flame = -1;
            _t = -1f;
        }

        public void Destroy()
        {
            Loops(false);
            _parts.Clear();
            _flicker.Clear();
            _cursor = null;
            _track = null;
        }
    }
}
