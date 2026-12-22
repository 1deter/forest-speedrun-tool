using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's side of what a held thing shows (T-1218; Data/HeldViewTrack
    // is the recording). From IL (2026-12-22, docs/game-notes.md *What a held
    // thing shows*):
    //   CaveMapDrawer (an object of its own under the player)
    //     _colors              a corner of the paper each; one walked by has _toColor
    //     _targetMeshFilter    the paper on the held map, _playerPositionPin its pin
    //     _mapXmin .. _mapZmax the world the paper covers; _mapZmin another in a cave
    //   MapInventoryItemView   moves the held map by the pieces owned
    //   CamCorderControler     _videoPlayer (VideoStreaming) shows the film of
    //                          _tapesInfo[_loadedTapeIndex]._path, or _rewindClipName
    //                          while _rewinding, in _targetMaterial's _EmissionMap
    // ------------------------------------------------------------------
    internal static class HeldView
    {
        private static readonly Type Drawer = GameBridge.FindGameType("TheForest.Items.World.CaveMapDrawer");
        internal static readonly Type Camcorder = GameBridge.FindGameType("TheForest.Items.Special.CamCorderControler");
        internal static readonly int Emission = Shader.PropertyToID("_EmissionMap");

        /// What is missing after a game update, for one log line ("" = all there).
        internal static string Missing()
        {
            string m = "";
            string[] map = { "_colors", "_toColor", "_targetMeshFilter", "_playerPositionPin", "_mapXmin", "_mapXmax", "_mapZmin", "_mapZmax" };
            string[] cam = { "_instance", "_videoPlayer", "_rewinding", "_rewindClipName", "_loadedTapeIndex", "_tapesInfo" };
            m += Lost(Drawer, "CaveMapDrawer", map) + Lost(Camcorder, "CamCorderControler", cam);
            return m;
        }

        private static string Lost(Type t, string name, string[] fields)
        {
            if (t == null) return " " + name;
            string m = "";
            for (int i = 0; i < fields.Length; i++) if (t.GetField(fields[i], HeldFx.Any) == null) m += " " + name + "." + fields[i];
            return m;
        }

        /// The player's map drawer; null without one.
        internal static Component FindDrawer()
        {
            Component player = HeldFx.Local("Transform") as Component;
            Component[] all = Drawer == null || player == null ? null : player.GetComponentsInChildren(Drawer, true);
            return all != null && all.Length > 0 ? all[0] : null;
        }

        /// The one the player owns; null while there is none.
        internal static object FindCamcorder()
        {
            FieldInfo f = Camcorder == null ? null : Camcorder.GetField("_instance", HeldFx.Any);
            object o = f != null && f.IsStatic ? f.GetValue(null) : null;
            UnityEngine.Object live = o as UnityEngine.Object;
            return live != null ? o : null;
        }

        /// The material the films are put in; null = none. The watcher's own too: never written.
        internal static Material Screen()
        {
            return HeldFx.Field<Material>(HeldFx.Field<object>(FindCamcorder(), "_videoPlayer"), "_targetMaterial");
        }

        private static PropertyInfo _playing;

        /// The player's own camcorder plays a film.
        internal static bool FilmPlaying()
        {
            object player = HeldFx.Field<object>(FindCamcorder(), "_videoPlayer");
            if (player == null) return false;
            if (_playing == null) _playing = player.GetType().GetProperty("IsPlaying", HeldFx.Any);
            return _playing != null && (bool)_playing.GetValue(player, null);
        }

        /// The film it plays, a path in the game's Resources; "" = none.
        internal static string Film()
        {
            if (!FilmPlaying()) return "";
            object cam = FindCamcorder();
            if (Value(cam, "_rewinding", false)) return HeldFx.Field<string>(cam, "_rewindClipName") ?? "";
            int tape = Value(cam, "_loadedTapeIndex", -1);
            IList tapes = HeldFx.Field<IList>(cam, "_tapesInfo");
            return tapes != null && tape >= 0 && tape < tapes.Count ? HeldFx.Field<string>(tapes[tape], "_path") ?? "" : "";
        }

        private static T Value<T>(object o, string name, T fallback) where T : struct
        {
            FieldInfo f = o.GetType().GetField(name, HeldFx.Any);
            object v = f == null ? null : f.GetValue(o);
            return v is T ? (T)v : fallback;
        }

        internal static Color Drawn(Component drawer)
        {
            FieldInfo f = Drawer.GetField("_toColor", HeldFx.Any);
            return f != null && f.FieldType == typeof(Color) ? (Color)f.GetValue(drawer) : new Color(1f, 1f, 1f, 1f);
        }

        /// The held model with this transform in it: its item id; -1 = none.
        internal static int ModelOf(Transform t, Dictionary<int, GameObject> models)
        {
            if (t == null) return -1;
            foreach (KeyValuePair<int, GameObject> kv in models) if (kv.Value != null && t.IsChildOf(kv.Value.transform)) return kv.Key;
            return -1;
        }
    }

    /// Reads it on the recorder's 30 Hz tick: only what is in the hands, and
    /// nothing is allocated while it stays the same.
    internal sealed class HeldViewReader
    {
        private sealed class Clip
        {
            public string Key;
            public Animator Anim;
            public int Hash;
            public string State;
        }

        private readonly ManualLogSource _log;
        private readonly HeldViewSample _sample = new HeldViewSample();
        private readonly Dictionary<int, GameObject> _models = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, List<Clip>> _clips = new Dictionary<int, List<Clip>>();
        private Transform _body;
        private Component _drawer;
        private int _mapId = -1;
        private float _drawnAlpha;
        private readonly Dictionary<int, bool> _hasScreen = new Dictionary<int, bool>();
        private bool _failed, _told;

        public HeldViewReader(ManualLogSource log) { _log = log; }

        /// Null when it cannot be read. `body` is player_BASE.
        public HeldViewSample Read(Transform body, int[] held, int count)
        {
            if (_failed && body == _body) return null;   // tried again with the next player (a load)
            try
            {
                if (body != _body) Bind(body);
                _sample.Clear();
                for (int i = 0; i < count; i++)
                {
                    if (held[i] < 0) continue;
                    List<Clip> clips = ClipsOf(held[i]);
                    for (int k = 0; k < clips.Count; k++) Look(clips[k]);
                    if (held[i] == _mapId) Map(_models[_mapId].transform);
                    if (HasScreen(held[i])) _sample.Film = HeldView.Film();
                }
                return _sample;
            }
            catch (Exception ex)
            {
                _failed = true;
                _body = body;
                _log.LogWarning("Held things: what they show is not recorded until the next load (" + ex.GetType().Name + " " + ex.Message + ").");
                return null;
            }
        }

        private void Bind(Transform body)
        {
            _body = body;
            _failed = false;
            _clips.Clear();
            _hasScreen.Clear();
            HeldFx.LiveModels(_models);
            _drawer = HeldView.FindDrawer();
            _mapId = _drawer != null ? HeldView.ModelOf(Paper(), _models) : -1;
            _drawnAlpha = _drawer != null ? HeldView.Drawn(_drawer).a : 0f;
            if (_told) return;
            _told = true;
            string missing = HeldView.Missing();
            if (_drawer != null && _mapId < 0) missing += " the held map's paper";
            if (missing.Length > 0) _log.LogWarning("Held things: not found, so what they show may not be recorded:" + missing + ".");
        }

        private Transform Paper()
        {
            Component filter = HeldFx.Field<Component>(_drawer, "_targetMeshFilter");
            return filter != null ? filter.transform : null;
        }

        private List<Clip> ClipsOf(int id)
        {
            List<Clip> found;
            if (_clips.TryGetValue(id, out found)) return found;
            found = new List<Clip>();
            GameObject model;
            _models.TryGetValue(id, out model);
            if (model != null)
            {
                Animator[] all = model.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    Clip c = new Clip();
                    c.Key = id.ToString(CultureInfo.InvariantCulture) + "/" + BodyLook.Path(model.transform, all[i].transform);
                    c.Anim = all[i];
                    found.Add(c);
                }
            }
            _clips[id] = found;
            return found;
        }

        /// The item is the camcorder. Not known before the game has made its controller.
        private bool HasScreen(int id)
        {
            bool has;
            if (_hasScreen.TryGetValue(id, out has)) return has;
            Material screen = HeldView.Screen();
            if (screen == null) return false;
            GameObject model;
            _models.TryGetValue(id, out model);
            Renderer[] all = model == null ? new Renderer[0] : model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length && !has; i++) has = Array.IndexOf(all[i].sharedMaterials, screen) >= 0;
            _hasScreen[id] = has;
            return has;
        }

        private void Look(Clip c)
        {
            if (c.Anim == null || !c.Anim.isActiveAndEnabled || c.Anim.layerCount == 0) return;
            AnimatorStateInfo s = c.Anim.GetCurrentAnimatorStateInfo(0);
            if (s.fullPathHash == 0) return;
            if (s.fullPathHash != c.Hash || c.State == null)
            {
                c.Hash = s.fullPathHash;
                c.State = c.Hash.ToString(CultureInfo.InvariantCulture);
            }
            _sample.Clip(c.Key, c.State, s.normalizedTime, s.length);
        }

        private void Map(Transform model)
        {
            Color[] colors = HeldFx.Field<Color[]>(_drawer, "_colors");
            if (colors == null || model == null) return;
            int words = (colors.Length + 31) / 32;
            if (_sample.Drawn.Length != words) _sample.Drawn = new uint[words];
            for (int w = 0; w < words; w++)
            {
                uint bits = 0;
                for (int b = 0; b < 32 && w * 32 + b < colors.Length; b++)
                    if (Mathf.Abs(colors[w * 32 + b].a - _drawnAlpha) < 0.5f) bits |= 1u << b;
                _sample.Drawn[w] = bits;
            }
            _sample.Map = true;
            _sample.MapZ = HeldFx.Number(_drawer, "_mapZmin", 0f);
            _sample.MapPlace = model.localPosition;
        }
    }
}
