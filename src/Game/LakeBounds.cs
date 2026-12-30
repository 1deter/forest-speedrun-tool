using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A lake that is not drawn after a jump out of it (T-2649).
    //
    // WHY (IL and live, tester-2, 2026-12-30): while the player's body is in a
    // lake `WaterViz.Update` sets the bounds of the lake's shared mesh round
    // the camera, 2 m ahead, and never puts them back. As a restart or a
    // replay takes the body out, one more Update can run that still says "in
    // water": the bounds are then where the body went, and Unity leaves the
    // lake out, above and below the surface. Bounds set back by hand round the
    // eye brought it back.
    //
    // WHAT: a lake's own bounds are noted before the game first moves them,
    // and put back in the first Update that finds the body out of it. While a
    // replay shows the look under water, the lake its camera is at gets the
    // bounds as the game gives them to a swimmer, for the drawing only.
    // In the practice file: official runs keep the plain game's way.
    // ------------------------------------------------------------------
    internal static class LakeBounds
    {
        private const float Ahead = 2f;
        /// A lake put back from farther outside its own bounds than this (in the mesh's measure) was not to be seen: told in the log.
        private const float Astray = 10f;

        private static readonly OwnPlaces<Mesh> Places = new OwnPlaces<Mesh>();
        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static Func<object, object> _buoyancy, _collider, _current;
        private static Func<object, bool> _inWater;
        private static object _lastCollider;
        private static Mesh _lastMesh;
        private static bool _failed;

        private static Mesh _drawn;          // moved for the drawing
        private static Bounds _before;
        private static Component _atWater;   // WaterEngine.currentWater, and its mesh
        private static MeshFilter _atMesh;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            _log = log;
            _failed = false;
            try
            {
                Type viz = GameBridge.FindGameType("WaterViz"), engine = GameBridge.FindGameType("TheForest.Graphics.WaterEngine");
                MethodInfo update = viz != null ? viz.GetMethod("Update", HeldFx.Any, null, Type.EmptyTypes, null) : null;
                Type buoyancy;
                bool stat;
                _buoyancy = Reader(viz, "Buoyancy", out buoyancy, out stat);
                Type t;
                _collider = Reader(buoyancy, "WaterCollider", out t, out stat);
                Func<object, object> inWater = Reader(buoyancy, "InWater", out t, out stat);
                FieldInfo f = buoyancy != null ? buoyancy.GetField("InWater", HeldFx.Any) : null;
                PropertyInfo p = buoyancy != null ? buoyancy.GetProperty("InWater", HeldFx.Any) : null;
                _inWater = inWater == null || t != typeof(bool) ? null : f != null ? FastField.Instance<bool>(f) : FastField.InstanceProperty<bool>(p);
                _current = Reader(engine, "currentWater", out t, out stat);
                if (!stat) _current = null;
                if (_current == null) log.LogWarning("Lake bounds: WaterEngine.currentWater not found, or not static; a replay draws a lake by its own bounds only.");
                if (update == null || _buoyancy == null || _collider == null || _inWater == null)
                {
                    log.LogWarning("Lake bounds: the game's members not found (" + (update == null ? "WaterViz.Update " : "") + (_buoyancy == null ? "Buoyancy " : "") + (_collider == null ? "WaterCollider " : "") + (_inWater == null ? "InWater" : "") + "); a lake can be missing after a jump out of it.");
                    return;
                }
                _harmony = new Harmony(harmonyId + ".lakebounds");
                _harmony.Patch(update, prefix: new HarmonyMethod(typeof(LakeBounds).GetMethod("BeforeUpdate", BindingFlags.Static | BindingFlags.NonPublic)));
            }
            catch (Exception ex) { log.LogWarning("Lake bounds: off, " + ex.GetType().Name + ": " + ex.Message); }
        }

        public static void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
            _harmony = null;
            Drawn();
            Mesh left = Places.Left(null);
            if (left != null) PutBack(left);
            Places.Clear();
            _lastCollider = null;
            _lastMesh = null;
            _atWater = null;
            _atMesh = null;
        }

        // A field or a property, on the object or static (then the object handed in is not looked at).
        private static Func<object, object> Reader(Type t, string name, out Type of, out bool stat)
        {
            of = null;
            stat = false;
            if (t == null) return null;
            FieldInfo f = t.GetField(name, HeldFx.Any);
            if (f != null) { of = f.FieldType; stat = f.IsStatic; return delegate(object on) { return f.GetValue(f.IsStatic ? null : on); }; }
            PropertyInfo p = t.GetProperty(name, HeldFx.Any);
            MethodInfo get = p != null ? p.GetGetMethod(true) : null;
            if (get == null) return null;
            of = p.PropertyType;
            stat = get.IsStatic;
            return delegate(object on) { return get.Invoke(get.IsStatic ? null : on, null); };
        }

        // Before the game's own Update, each frame. Never throws into the game.
        private static void BeforeUpdate(object __instance)
        {
            if (_failed) return;
            try
            {
                Mesh here = null;
                UnityEngine.Object body = _buoyancy(__instance) as UnityEngine.Object;
                if (body != null && _inWater(body)) here = MeshOf(_collider(body) as Component);
                if (here != null)
                {
                    // For the drawing it had other bounds only between LateUpdate and the frame's end: these are the game's.
                    Places.Note(here, here.bounds.center);
                }
                Mesh left = Places.Left(here);
                if (left != null) PutBack(left);
            }
            catch (Exception ex)
            {
                _failed = true;
                _log.LogWarning("Lake bounds: stopped, " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        // As the game finds it: the mesh of what the water's collider hangs under.
        private static Mesh MeshOf(Component collider)
        {
            if (collider == null) return null;
            if (ReferenceEquals(collider, _lastCollider) && _lastMesh != null) return _lastMesh;
            Transform lake = collider.transform.parent;
            MeshFilter filter = lake != null ? lake.GetComponent<MeshFilter>() : null;
            _lastCollider = collider;
            _lastMesh = filter != null ? filter.sharedMesh : null;
            return _lastMesh;
        }

        private static void PutBack(Mesh lake)
        {
            Vector3 own;
            if (lake == null || !Places.Own(lake, out own)) return;
            Bounds b = lake.bounds;
            Vector3 was = b.center;
            if (was == own) return;
            b.center = own;
            lake.bounds = b;
            float off = Mathf.Sqrt(b.SqrDistance(was));
            if (off >= Astray) _log.LogInfo("Lake bounds: " + lake.name + " put back, the game had left it " + off.ToString("F0") + " outside its own place, where it is not drawn.");
        }

        /// A replay's camera is in the water, before the frame is drawn.
        public static void ForDrawing(Transform eye)
        {
            if (_current == null || eye == null || _drawn != null) return;
            try { Move(eye); }
            catch (Exception ex)
            {
                _current = null;
                Drawn();
                _log.LogWarning("Lake bounds: a replay draws a lake by its own bounds only, " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void Move(Transform eye)
        {
            Component water = _current(null) as Component;
            if (water == null) return;
            if (!ReferenceEquals(water, _atWater))
            {
                _atWater = water;
                _atMesh = water.GetComponent<MeshFilter>();
            }
            Mesh lake = _atMesh != null ? _atMesh.sharedMesh : null;
            if (lake == null) return;
            _before = lake.bounds;
            Bounds b = _before;
            b.center = _atMesh.transform.InverseTransformPoint(eye.position + eye.forward * Ahead);
            _drawn = lake;
            lake.bounds = b;
        }

        /// The frame is drawn: the bounds as they were.
        public static void Drawn()
        {
            if (_drawn != null) _drawn.bounds = _before;
            _drawn = null;
        }
    }
}
