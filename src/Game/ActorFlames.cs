using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The flames on a replay's copy of a burning cannibal or animal (the
    // practice file; the recorder's half and the game facts: Game/ActorFire).
    //
    // A copy's flame is an instance of the game's own flame prefab (the
    // `go` of the fire marker's spawner, read from the copy before its
    // scripts are stripped) at the place of the copy's own marker. It runs none of
    // the game's scripts: it is instantiated under an inactive holder (no
    // Awake) and stripped there like a copy (ArmsReplica.Strip: scripts,
    // colliders, bodies, sound sources go), then put under the copy's top
    // object and moved to the marker each frame. What is left is its
    // particles and its light. Its sound is not made here (the run's sounds are the sound
    // recorder's).
    // ------------------------------------------------------------------
    public static class ActorFlames
    {
        /// A fire marker of a copy: where a flame goes, which prefab, the one shown now.
        public sealed class Marker
        {
            public Transform At;
            public GameObject Prefab;
            public GameObject Flame;
        }

        private static GameObject _nursery;
        private static readonly List<Marker> Made = new List<Marker>();

        /// A copy's markers and their flame prefabs, read before its scripts are stripped; null = none.
        public static Marker[] Markers(GameObject body)
        {
            try
            {
                if (!ActorFire.Bind() || body == null) return null;
                ActorFire.MarkersOf(body, ActorFire.Found);
                Made.Clear();
                for (int i = 0; i < ActorFire.Found.Count; i++)
                {
                    GameObject prefab = ActorFire.Prefab.GetValue(ActorFire.Found[i]) as GameObject;
                    if (prefab == null) continue;
                    ByName[prefab.name] = prefab;
                    Marker m = new Marker();
                    m.At = ActorFire.Found[i].transform;
                    m.Prefab = prefab;
                    Made.Add(m);
                }
                return Made.Count > 0 ? Made.ToArray() : null;
            }
            catch (Exception) { return null; }
        }

        /// Flames that could not be made since the last look (the replay's end logs them), and the last reason.
        public static int Failures;
        public static string LastFailure = "";

        /// Each frame a copy burns: its flames go where the markers are (the game's follow the
        /// marker's place only, not the bone's turn).
        public static void Follow(Marker[] markers)
        {
            for (int i = 0; i < markers.Length; i++)
            {
                Marker m = markers[i];
                if (m.Flame != null && m.At != null) m.Flame.transform.position = m.At.position;
            }
        }

        // The game's flame prefabs by name, for a dead body's copy (T-2271): its recording names
        // the flame, and the body's own prefab has no marker to read it from.
        private static readonly Dictionary<string, GameObject> ByName = new Dictionary<string, GameObject>();

        public static bool Knows(string prefab)
        {
            GameObject g;
            return ByName.TryGetValue(prefab, out g) && g != null;
        }

        /// A flame prefab found by the bodies' stage (its walk over the loaded fire markers at a replay's start).
        public static void Learn(GameObject prefab)
        {
            if (prefab != null && !Knows(prefab.name)) ByName[prefab.name] = prefab;
        }

        /// The game's flame of that name as a child of `bone`, stripped as a living copy's; null = none.
        public static GameObject Make(string prefab, Transform bone)
        {
            GameObject flame = null;
            try
            {
                GameObject from;
                ByName.TryGetValue(prefab, out from);
                if (from == null)
                {
                    Failures++;
                    LastFailure = prefab + ": the game's flame of that name is not loaded";
                    return null;
                }
                flame = Stripped(from);
                if (flame == null) return null;
                flame.transform.SetParent(bone, false);
                if (!flame.activeSelf) flame.SetActive(true);
                return flame;
            }
            catch (Exception e)
            {
                Failures++;
                LastFailure = e.GetType().Name + ": " + e.Message;
                if (flame != null) UnityEngine.Object.Destroy(flame);
                return null;
            }
        }

        // Under the inactive holder nothing of it wakes, and everything that could
        // is taken off there (a script that is only switched off still gets its Awake
        // when its object goes active): the copies' own strip, which leaves
        // transforms, renderers, particle systems and lights. A flame that keeps
        // anything else is not shown.
        private static GameObject Stripped(GameObject prefab)
        {
            if (_nursery == null)
            {
                _nursery = new GameObject("ForestOverlay replay flames (off)");
                _nursery.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(_nursery);
            }
            GameObject flame = UnityEngine.Object.Instantiate(prefab, _nursery.transform) as GameObject;
            if (flame == null) return null;
            ArmsReplica.Strip(flame);
            int left = ArmsReplica.Remaining(flame);
            if (left == 0)
            {
                // The flame burns for as long as the recording says, not for the prefab's own
                // length (I-1200: it ran out after 11.4 s and began anew on the dead body).
                ParticleSystem[] all = flame.GetComponentsInChildren<ParticleSystem>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    ParticleSystem.MainModule m = all[i].main;
                    m.loop = true;
                }
                return flame;
            }
            Failures++;
            LastFailure = prefab.name + ": " + left + " component(s) could not be taken off";
            UnityEngine.Object.Destroy(flame);
            return null;
        }

        private const float WarmMost = 5f;
        private const float FadeGuess = 2f;   // read on the PC: a life of 4 at a simulation speed of 2

        /// The flame as it looks after making particles for `burnt` seconds and then none for
        /// `quiet` seconds, worked out at once: for one made in the middle of a burn, on a dead
        /// body, or met by a jump or a step while the replay is paused (I-1201). It goes on
        /// from there, making particles only if `quiet` is 0.
        public static void State(GameObject flame, float burnt, float quiet)
        {
            if (flame == null) return;
            ParticleSystem ps = flame.GetComponent<ParticleSystem>();
            if (ps == null) return;
            Making(flame, true);
            ps.Simulate(Mathf.Clamp(burnt, 0.02f, WarmMost), true, true);
            if (quiet > 0f)
            {
                Making(flame, false);
                ps.Simulate(quiet, true, false);
            }
            ps.Play(true);
        }

        /// New particles or none; the ones there live on and fade as in the game.
        public static void Making(GameObject flame, bool on)
        {
            if (flame == null) return;
            ParticleSystem[] all = flame.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < all.Length; i++)
            {
                ParticleSystem.EmissionModule e = all[i].emission;
                e.enabled = on;
            }
        }

        /// How long its last particles take to fade once it makes no more.
        public static float Fade(GameObject flame)
        {
            ParticleSystem ps = flame != null ? flame.GetComponent<ParticleSystem>() : null;
            if (ps == null) return FadeGuess;
            // In real seconds: a particle's life is counted in the system's own time, which this
            // flame runs at twice the clock's (PC 2026-12-24 on v0.24.506: startLifetime 4,
            // simulationSpeed 2, so it fades in 2 s; without the division the copy's flames
            // stopped 2.0 s early, 17.62 against 19.60 s).
            ParticleSystem.MainModule main = ps.main;
            float speed = main.simulationSpeed;
            float life = main.startLifetime.constantMax / (speed > 0.01f ? speed : 1f);
            return life > 0.05f && life < 30f ? life : FadeGuess;
        }

        private const float TrailStep = 0.05f;

        /// The same on a living copy, `of` at run time `t`. The flames' particles stay in the world
        /// where they were made (live, simulationSpace World), so they are made along the way the
        /// body came: at one point they were a thick ball where the run had a trail (T-2838).
        public static void State(Marker[] markers, float burnt, float quiet, ActorTrack of, float t)
        {
            burnt = Mathf.Clamp(burnt, 0.02f, WarmMost);
            int steps = Mathf.CeilToInt(burnt / TrailStep);
            float step = burnt / steps, from = t - quiet - burnt;
            Vector3 now;
            bool known = of.PositionAt(t, out now);
            for (int i = 0; i < markers.Length; i++)
            {
                GameObject flame = markers[i].Flame;
                ParticleSystem ps = flame != null ? flame.GetComponent<ParticleSystem>() : null;
                if (ps == null) continue;
                if (!known) { State(flame, burnt, quiet); continue; }
                Transform at = flame.transform;
                Vector3 end = at.position;
                Making(flame, true);
                for (int s = 1; s <= steps; s++)
                {
                    Vector3 was;
                    of.PositionAt(from + s * step, out was);
                    at.position = end + (was - now);
                    ps.Simulate(step, true, s == 1, false);
                }
                at.position = end;
                if (quiet > 0f)
                {
                    Making(flame, false);
                    ps.Simulate(quiet, true, false);
                }
                ps.Play(true);
            }
        }

        public static void Making(Marker[] markers, bool on)
        {
            for (int i = 0; i < markers.Length; i++) Making(markers[i].Flame, on);
        }

        public static float Fade(Marker[] markers)
        {
            for (int i = 0; i < markers.Length; i++) if (markers[i].Flame != null) return Fade(markers[i].Flame);
            return FadeGuess;
        }

        /// Flames on or off at a copy's markers; `holder` is the copy's own top object.
        public static void Set(Marker[] markers, bool on, Transform holder)
        {
            for (int i = 0; i < markers.Length; i++)
            {
                Marker m = markers[i];
                GameObject flame = null;
                try
                {
                    if (!on)
                    {
                        if (m.Flame != null) UnityEngine.Object.Destroy(m.Flame);
                        m.Flame = null;
                        continue;
                    }
                    if (m.Flame != null || m.At == null || m.Prefab == null || holder == null) continue;
                    flame = Stripped(m.Prefab);
                    if (flame == null) { m.Prefab = null; continue; }   // not tried again on this copy
                    // As the game's flame: in the world beside the body, at the marker's place
                    // (Follow, each frame), with the prefab's own turn and size.
                    flame.transform.SetParent(holder, false);
                    flame.transform.position = m.At.position;
                    if (!flame.activeSelf) flame.SetActive(true);
                    m.Flame = flame;
                }
                catch (Exception e)
                {
                    Failures++;
                    LastFailure = e.GetType().Name + ": " + e.Message;
                    if (flame != null && m.Flame == null) UnityEngine.Object.Destroy(flame);   // none is left under the holder
                    m.Prefab = null;
                }
            }
        }
    }
}
