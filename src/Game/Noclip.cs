using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Noclip (T-0451): the real player flown through everything.
    //
    // The body is made kinematic and its position written every frame. A
    // kinematic body ignores the game's own forces (its script adds gravity
    // and movement every FixedUpdate) and does not collide with the scenery,
    // so no collider is switched off: triggers and water keep working, which
    // is how the game learns that the player went through a cave mouth.
    // Members from IL (tasks/notes/T-0451.md), the mechanism live
    // (tasks/notes/pc-2026-12-22d/run.md N1 - N6: held 3 m under the ground
    // and in the air, camera steady, health untouched).
    //
    //  - isKinematic is re-asserted: the game's UnLockView and every special
    //    action write it.
    //  - The cave state follows the position four times a second, by the
    //    game's own rule (PlayerTeleport.SyncCaveState): a cave has no
    //    ground until the game is told the player is in one.
    //  - Where an animation or a cutscene owns the player (a rope, a cliff,
    //    the raft, the plane ...) it is refused, and ends if one starts.
    //  - The view is turned here: the host's lock (LockView) stops the
    //    game's own mouse look.
    //
    // The landing (Land) finds the place; the move there is the teleport's
    // (PracticeModule.LandAt), which ends the fall and settles the area.
    // ------------------------------------------------------------------
    public sealed class Noclip
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        /// Noclip holds the player's air under water, so a flight through a lake does not drown
        /// him (T-0451, 2026-12-22; false = the game's own air).
        private const bool HoldsAir = true;

        private const float CaveEvery = 0.25f;       // seconds between cave state checks
        private const float MovedAway = 0.5f;        // something else moved the player: a teleport, a restore

        private readonly GameBridge _bridge;
        private readonly ManualLogSource _log;

        private Transform _root;
        private Rigidbody _body;
        private Vector3 _pos, _start;
        private float _yaw, _pitch, _caveAt;

        public bool On { get; private set; }
        public float Yaw { get { return _yaw; } }
        public float Pitch { get { return _pitch; } }

        public Noclip(GameBridge bridge, ManualLogSource log)
        {
            _bridge = bridge;
            _log = log;
        }

        /// Takes the player; "" when flying, else why not.
        public string Begin(Transform root, Rigidbody body)
        {
            if (On) return "";
            if (root == null || body == null) return "no player";
            _bridge.ResolvePlayerController(root);
            string why = Blocked();
            if (why.Length > 0) return why;
            _root = root;
            _body = body;
            _pos = _start = root.position;
            _startCave = _bridge.IsInCaves();
            _yaw = root.eulerAngles.y;
            _pitch = Mathf.Clamp(_bridge.GetLookPitch(), -89f, 89f);
            _caveAt = 0f;
            On = true;
            Hold();
            AirBegin();
            return "";
        }

        /// Is the player still ours? "" yes, else why the flight is over: he is
        /// let go where he is, with no landing. Release still lets the body free (the host's unlock
        /// does it too) and clears the flight's air time, or the next landing would kill him.
        public string Lost()
        {
            if (_root == null || _body == null) return "the player is gone";
            if ((_root.position - _pos).sqrMagnitude > MovedAway * MovedAway) return "the player was moved";
            return Blocked();
        }

        /// One frame: turned by the mouse, moved by `move` metres; zero holds him where he is.
        public void Fly(float turn, float tilt, Vector3 move)
        {
            Hold();
            _yaw = Mathf.Repeat(_yaw + turn, 360f);
            _pitch = Mathf.Clamp(_pitch - tilt, -89f, 89f);
            _pos += move;
            _root.position = _pos;
            _body.position = _pos;
            _root.rotation = Quaternion.Euler(0f, _yaw, 0f);
            Transform head = _bridge.PitchTransform;
            if (head != null)
            {
                Vector3 e = head.localEulerAngles;
                e.x = _pitch;
                head.localEulerAngles = e;
            }
            if (Time.unscaledTime >= _caveAt)
            {
                _caveAt = Time.unscaledTime + CaveEvery;
                string cave = _bridge.SyncCaveState(_pos);
                if (cave.Length > 0) _log.LogInfo("Noclip: " + cave + ".");
            }
            AirHold();
        }

        /// The game's own look takes over from ours (the overlay opens, the pause menu).
        public void SettleLook()
        {
            if (_root != null) _bridge.ApplyLook(_root, _yaw, _pitch);
        }

        /// Lets the body go where it is: the game moves it again, at rest.
        public void Release()
        {
            if (!On) return;
            On = false;
            _air = null;
            _lungs = null;
            if (_body != null)
            {
                _body.isKinematic = false;
                _bridge.EndFall();   // the flight counted as air time
            }
            _root = null;
            _body = null;
        }

        private void Hold()
        {
            if (_body.isKinematic) return;
            _body.velocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.isKinematic = true;
        }

        // ------------------------------------------------------------------
        // Who else owns the player.
        // ------------------------------------------------------------------
        private static bool _resolved;
        private static FieldInfo _animControl, _stats, _inventory;   // static LocalPlayer.*
        private static Func<bool> _planecrash;
        private static Flag[] _animFlags, _bodyFlags;
        private static Flag _dead;
        private static Func<object, int> _view;
        private static int _viewWorld = -1, _viewPause = -1;

        private sealed class Flag
        {
            public string Says;
            public Func<object, bool> Get;
        }

        private static readonly string[] AnimNames =
        {
            "onRope", "on a rope", "cliffClimb", "on a cliff", "enteringACave", "entering a cave",
            "doShellRideMode", "on the shell", "flyingGlider", "on the glider", "introCutScene", "a cutscene",
            "endGameCutScene", "a cutscene", "lockGravity", "an animation is playing", "useRootMotion", "an animation is playing",
        };
        private static readonly string[] BodyNames =
        {
            "SailingRaft", "on the raft", "PushingSled", "pushing the sled", "Sitting", "sitting",
        };

        private void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            StringBuilder missing = new StringBuilder();
            if (local != null)
            {
                _animControl = local.GetField("AnimControl", Any);
                _stats = local.GetField("Stats", Any);
                _inventory = local.GetField("Inventory", Any);
            }
            _animFlags = Flags(_animControl != null ? _animControl.FieldType : null, AnimNames, missing);
            _bodyFlags = Flags(_bridge.Fpc != null ? _bridge.Fpc.GetType() : null, BodyNames, missing);
            Flag[] dead = Flags(_stats != null ? _stats.FieldType : null, new[] { "Dead", "dead" }, missing);
            if (dead.Length > 0) _dead = dead[0];
            Type clock = GameBridge.FindGameType("Clock");
            if (clock != null) _planecrash = FastField.Static<bool>(clock.GetField("planecrash", Any));
            if (_planecrash == null) missing.Append(" planecrash");
            PropertyInfo view = _inventory != null ? _inventory.FieldType.GetProperty("CurrentView", Any) : null;
            if (view != null && view.PropertyType.IsEnum)
            {
                _view = FastField.InstanceProperty<int>(view);
                if (Enum.IsDefined(view.PropertyType, "World")) _viewWorld = Convert.ToInt32(Enum.Parse(view.PropertyType, "World"));
                if (Enum.IsDefined(view.PropertyType, "Pause")) _viewPause = Convert.ToInt32(Enum.Parse(view.PropertyType, "Pause"));
            }
            if (_view == null || _viewWorld < 0) missing.Append(" CurrentView");
            ResolveAir(missing);
            if (missing.Length > 0) _log.LogWarning("Noclip: not found in this game version:" + missing + ".");
        }

        private static Flag[] Flags(Type t, string[] names, StringBuilder missing)
        {
            List<Flag> l = new List<Flag>();
            for (int i = 0; i < names.Length; i += 2)
            {
                Func<object, bool> get = null;
                if (t != null)
                {
                    FieldInfo f = t.GetField(names[i], Any);
                    PropertyInfo p = f == null ? t.GetProperty(names[i], Any) : null;
                    if (f != null && f.FieldType == typeof(bool)) get = FastField.Instance<bool>(f);
                    else if (p != null && p.PropertyType == typeof(bool)) get = FastField.InstanceProperty<bool>(p);
                }
                if (get == null) { missing.Append(' ').Append(names[i]); continue; }
                Flag flag = new Flag();
                flag.Says = names[i + 1];
                flag.Get = get;
                l.Add(flag);
            }
            return l.ToArray();
        }

        /// What owns the player now ("on a rope"), "" when nothing does.
        private string Blocked()
        {
            Component fpc = _bridge.Fpc;
            if (fpc == null) return "no player";
            Resolve();
            try
            {
                if (_planecrash != null && _planecrash()) return "in the plane";
                Behaviour b = fpc as Behaviour;
                if (b != null && !b.enabled) return "a cutscene";
                string s = First(_bodyFlags, fpc);
                if (s.Length > 0) return s;
                s = First(_animFlags, Static(_animControl));
                if (s.Length > 0) return s;
                object stats = Static(_stats);
                if (stats != null && _dead != null && _dead.Get(stats)) return "dead";
                object inv = Static(_inventory);
                if (inv != null && _view != null && _viewWorld >= 0)
                {
                    int v = _view(inv);
                    if (v != _viewWorld && v != _viewPause) return "another screen is open";
                }
                return "";
            }
            catch (Exception ex)
            {
                _log.LogWarning("Noclip: reading the player failed: " + ex.Message);
                return "the player can not be read";
            }
        }

        private static string First(Flag[] flags, object of)
        {
            if (of == null) return "";
            for (int i = 0; i < flags.Length; i++) if (flags[i].Get(of)) return flags[i].Says;
            return "";
        }

        // A static object field, null for a destroyed Unity object.
        private static object Static(FieldInfo f)
        {
            object o = f != null ? f.GetValue(null) : null;
            UnityEngine.Object u = o as UnityEngine.Object;
            return o is UnityEngine.Object && u == null ? null : o;
        }

        // ------------------------------------------------------------------
        // The air under water (LocalPlayer.Stats.AirBreathing). The lungs
        // drain by a Stopwatch, CurrentLungAirTimer: PlayerStats.Update
        // starts it under water when it is not running and takes its seconds
        // from CurrentLungAir, which itself never moves (IL and live N4,
        // 2026-12-22). Set back every frame, the breath stays full. The
        // rebreather drains CurrentRebreatherAir instead: kept as it was.
        // ------------------------------------------------------------------
        private object _air;                 // the AirBreathing object held, null when none
        private Stopwatch _lungs;
        private float _rebreather;
        private static FieldInfo _airField, _lungsField;
        private static Func<object, float> _rebreatherGet;
        private static Action<object, float> _rebreatherSet;

        private void ResolveAir(StringBuilder missing)
        {
            _airField = _stats != null ? _stats.FieldType.GetField("AirBreathing", Any) : null;
            Type t = _airField != null ? _airField.FieldType : null;
            _lungsField = t != null ? t.GetField("CurrentLungAirTimer", Any) : null;
            if (_lungsField == null || _lungsField.FieldType != typeof(Stopwatch)) { _lungsField = null; missing.Append(" CurrentLungAirTimer"); }
            FieldInfo r = t != null ? t.GetField("CurrentRebreatherAir", Any) : null;
            if (r != null && r.FieldType == typeof(float))
            {
                _rebreatherGet = FastField.Instance<float>(r);
                _rebreatherSet = FastField.InstanceSetter<float>(r);
            }
            else missing.Append(" CurrentRebreatherAir");
        }

        /// A replay holds the breath too (T-1367): his body stands in the water while he watches.
        /// `begin`: from what he has now; then every frame.
        public void KeepAir(bool begin)
        {
            if (begin) { Resolve(); AirBegin(); }
            AirHold();
        }

        private void AirBegin()
        {
            _air = null;
            _lungs = null;
            if (!HoldsAir || _airField == null) return;
            object stats = Static(_stats);
            _air = stats != null ? _airField.GetValue(stats) : null;
            if (_air == null) return;
            if (_lungsField != null) _lungs = _lungsField.GetValue(_air) as Stopwatch;
            if (_rebreatherGet != null) _rebreather = _rebreatherGet(_air);
        }

        private void AirHold()
        {
            if (_air == null) return;
            if (_lungs != null) _lungs.Reset();
            if (_rebreatherSet != null) _rebreatherSet(_air, _rebreather);
        }

        // ------------------------------------------------------------------
        // The landing: a place where the player is free, near where he
        // stopped. PhysX would push a body out of a wall by itself, but at
        // any speed and from a one-sided mesh to either side, so it is done
        // here before the body is let go.
        // ------------------------------------------------------------------
        private const int Rounds = 8;
        private const float FreeSkin = 0.03f;        // touching is not overlapping
        private const float PutDown = 3f;            // ground this near: he stands on it
        private const float GroundWithin = 50f;
        private const float LookFor = 40f;           // how far a way is looked, for the inside test

        private readonly Collider[] _near = new Collider[64];
        private readonly RaycastHit[] _hits = new RaycastHit[32];
        private CapsuleCollider _capsule;
        private Vector3 _up, _down;                  // the capsule's two ends, from the player's position
        private float _radius;
        private int _mask;
        private bool _cave;
        private bool _startCave;                     // in the caves when noclip began: what is solid at _start

        /// Where to put the player down. Call before Release; `report` says what was done. `standing` =
        /// a place to come back to later: with no ground near below, where noclip began (on the ground under it).
        public Vector3 Land(bool standing, out string report)
        {
            Vector3 at = _pos;
            StringBuilder said = new StringBuilder();
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = false;   // the inside test tells a face's sides apart
            try
            {
                string cave = _bridge.SyncCaveState(at);
                if (cave.Length > 0) said.Append(cave).Append(", ");
                _cave = _bridge.IsInCaves();
                _capsule = _bridge.Fpc != null ? _bridge.Fpc.GetComponent<CapsuleCollider>() : null;
                if (_capsule == null) { report = "no capsule, left in place"; return at; }
                Measure();

                float feet = _down.y - _radius;
                Terrain terrain = Terrain.activeTerrain;
                if (!_cave && terrain != null)
                {
                    float ground = terrain.SampleHeight(at) + terrain.transform.position.y;
                    if (at.y + feet < ground - 0.05f)
                    {
                        said.Append("lifted ").Append((ground - at.y - feet).ToString("F1")).Append(" m to the ground, ");
                        at.y = ground - feet + 0.1f;
                    }
                }

                Vector3 from = at;
                int touched = PushOut(ref at);
                said.Append("overlaps ").Append(touched).Append(", moved ").Append((at - from).magnitude.ToString("F2")).Append(" m");

                int tried = 0;
                if (!Good(at, false))
                {
                    Vector3 found = _start;
                    for (; tried < LandingSearch.Count; tried++)
                    {
                        Vector3 p = at + LandingSearch.Offset(tried);
                        if (!_cave && terrain != null && p.y + feet < terrain.SampleHeight(p) + terrain.transform.position.y) continue;
                        if (Good(p, true)) { found = p; break; }
                    }
                    said.Append(tried < LandingSearch.Count
                        ? ", inside something: free place " + (found - at).magnitude.ToString("F1") + " m away (try " + (tried + 1) + ")"
                        : ", inside something and no free place near: back to where noclip began");
                    at = found;
                    if (tried >= LandingSearch.Count)
                    {
                        if (standing) DownFromStart(ref at, said);
                        report = said.ToString();
                        return at;
                    }
                }

                float drop;
                if (GroundUnder(at, PutDown, out drop))
                {
                    at.y -= Mathf.Max(0f, drop - 0.02f);
                    said.Append(", put down ").Append(drop.ToString("F1")).Append(" m");
                }
                else if (standing)
                {
                    at = _start;
                    said.Append(", no ground near below: back to where noclip began");
                    DownFromStart(ref at, said);
                }
                report = said.ToString();
                return at;
            }
            catch (Exception ex)
            {
                report = "looking for a place failed (" + ex.Message + ")";
                return at;
            }
            finally { Physics.queriesHitBackfaces = backfaces; }
        }

        // Begun in the air (a jump, a fall): on to the ground under that, or the place kept is in the
        // air (I-0344). With what was solid there, not where the flight ended: from over a cave the
        // terrain counts, or he would come down in the cave. No ground in reach: left as it was.
        private void DownFromStart(ref Vector3 at, StringBuilder said)
        {
            _cave = _startCave;
            float drop;
            if (!GroundUnder(at, GroundWithin, out drop)) { said.Append(", no ground within ").Append(GroundWithin.ToString("F0")).Append(" m under it"); return; }
            at.y -= Mathf.Max(0f, drop - 0.02f);
            said.Append(", put down ").Append(drop.ToString("F1")).Append(" m");
        }

        private void Measure()
        {
            Vector3 centre = _root.TransformPoint(_capsule.center) - _root.position;
            _radius = _capsule.radius;
            Vector3 half = Vector3.up * Mathf.Max(0f, _capsule.height * 0.5f - _capsule.radius);
            _up = centre + half;
            _down = centre - half;
            int layer = _root.gameObject.layer;
            _mask = 0;
            for (int i = 0; i < 32; i++)
                if (i != layer && !Physics.GetIgnoreLayerCollision(layer, i)) _mask |= 1 << i;
        }

        // Solid for the player here: in a cave the game takes the terrain away from him.
        private bool Solid(Collider c)
        {
            return c != null && !c.isTrigger && c.transform.root != _root.root && !(_cave && c is TerrainCollider);
        }

        private int Overlaps(Vector3 at, float radius)
        {
            int n = Physics.OverlapCapsuleNonAlloc(at + _down, at + _up, radius, _near, _mask, QueryTriggerInteraction.Ignore);
            return Mathf.Min(n, _near.Length);
        }

        // Out of what the capsule overlaps, one collider after the other; how many it met.
        private int PushOut(ref Vector3 at)
        {
            int met = 0;
            for (int round = 0; round < Rounds; round++)
            {
                bool moved = false;
                int n = Overlaps(at, _radius);
                for (int i = 0; i < n; i++)
                {
                    Collider c = _near[i];
                    if (!Solid(c)) continue;
                    Vector3 way;
                    float far;
                    if (!Physics.ComputePenetration(_capsule, at, _root.rotation, c, c.transform.position, c.transform.rotation, out way, out far)) continue;
                    if (far < 0.001f) continue;
                    at += way * (far + 0.01f);
                    if (round == 0) met++;
                    moved = true;
                }
                if (!moved) break;
            }
            return met;
        }

        // Free, not inside a body's skin, and with ground to come down on: always asked of a place
        // searched for, and in a cave, where past the walls there is nothing at all.
        private bool Good(Vector3 at, bool searched)
        {
            int n = Overlaps(at, _radius - FreeSkin);
            for (int i = 0; i < n; i++) if (Solid(_near[i])) return false;
            int behind = 0;
            for (int i = 0; i < LandingSearch.Ways.Length; i++) if (SeenFromBehind(at, LandingSearch.Ways[i])) behind++;
            if (LandingSearch.Inside(behind)) return false;
            if (!searched && !_cave) return true;
            float down;
            return Ray(at, Vector3.down, GroundWithin, out down) && !SeenFromBehind(at, Vector3.down);
        }

        // Is the nearest surface that way one looking away from the place? Only front faces are hit,
        // so the ones looking away are met from the far end back; the last met is the nearest.
        private bool SeenFromBehind(Vector3 at, Vector3 way)
        {
            float front;
            if (!Ray(at, way, LookFor, out front)) front = float.PositiveInfinity;
            float reach = Mathf.Min(LookFor, front), left = reach, back = float.PositiveInfinity;
            for (int i = 0; i < 64 && left > 0.02f; i++)
            {
                float d;
                if (!Ray(at + way * left, -way, left, out d)) break;
                left -= d;
                back = left;
                left -= 0.01f;
            }
            return LandingSearch.Behind(front, back);
        }

        // The nearest solid front face on a ray.
        private bool Ray(Vector3 from, Vector3 way, float length, out float distance)
        {
            int n = Mathf.Min(Physics.RaycastNonAlloc(from, way, _hits, length, _mask, QueryTriggerInteraction.Ignore), _hits.Length);
            return Nearest(n, out distance);
        }

        // The ground right under the whole capsule.
        private bool GroundUnder(Vector3 at, float within, out float drop)
        {
            int n = Physics.CapsuleCastNonAlloc(at + _down, at + _up, _radius - FreeSkin, Vector3.down, _hits, within, _mask, QueryTriggerInteraction.Ignore);
            return Nearest(Mathf.Min(n, _hits.Length), out drop);
        }

        private bool Nearest(int n, out float distance)
        {
            distance = float.PositiveInfinity;
            for (int i = 0; i < n; i++)
                if (_hits[i].distance > 0f && _hits[i].distance < distance && Solid(_hits[i].collider)) distance = _hits[i].distance;
            return !float.IsPositiveInfinity(distance);
        }
    }
}
