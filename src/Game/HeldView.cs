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
    public static class HeldView
    {
        private static readonly Type Drawer = GameBridge.FindGameType("TheForest.Items.World.CaveMapDrawer");
        public static readonly Type Camcorder = GameBridge.FindGameType("TheForest.Items.Special.CamCorderControler");
        public static readonly int Emission = Shader.PropertyToID("_EmissionMap");

        /// What is missing after a game update, for one log line ("" = all there).
        public static string Missing()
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
        public static Component FindDrawer()
        {
            Component player = HeldFx.Local("Transform") as Component;
            Component[] all = Drawer == null || player == null ? null : player.GetComponentsInChildren(Drawer, true);
            return all != null && all.Length > 0 ? all[0] : null;
        }

        // Bound once: they are read 30 times a second, or once a frame of a replay.
        private static readonly Type Tape = Camcorder == null ? null : Element(Camcorder.GetField("_tapesInfo", HeldFx.Any));
        private static readonly Func<object> Instance = Camcorder == null ? null : FastField.Static<object>(Camcorder.GetField("_instance", HeldFx.Any));
        private static readonly Func<object, object> Player = Get<object>(Camcorder, "_videoPlayer");
        private static readonly Func<object, bool> Rewinding = Get<bool>(Camcorder, "_rewinding");
        private static readonly Func<object, string> RewindClip = Get<string>(Camcorder, "_rewindClipName");
        private static readonly Func<object, int> TapeIndex = Get<int>(Camcorder, "_loadedTapeIndex");
        private static readonly Func<object, object> Tapes = Get<object>(Camcorder, "_tapesInfo");
        private static readonly Func<object, string> TapePath = Get<string>(Tape, "_path");
        private static readonly Func<object, float> MapZ = Get<float>(Drawer, "_mapZmin");
        private static readonly Func<object, object> Colors = Get<object>(Drawer, "_colors");
        private static Func<object, bool> _playing;
        private static bool _playingBound;

        private static Func<object, T> Get<T>(Type t, string field)
        {
            FieldInfo f = t == null ? null : t.GetField(field, HeldFx.Any);
            // Of another type than expected: as not there.
            return f == null || !(f.FieldType == typeof(T) || (!typeof(T).IsValueType && typeof(T).IsAssignableFrom(f.FieldType))) ? null : FastField.Instance<T>(f);
        }

        private static Type Element(FieldInfo list)
        {
            if (list == null) return null;
            Type t = list.FieldType;
            return t.IsArray ? t.GetElementType() : t.IsGenericType ? t.GetGenericArguments()[0] : null;
        }

        /// The one the player owns; null while there is none.
        public static object FindCamcorder()
        {
            object o = Instance != null ? Instance() : null;
            return o as UnityEngine.Object != null ? o : null;
        }

        /// The material the films are put in; null = none. The watcher's own too: never written.
        public static Material Screen()
        {
            object cam = FindCamcorder();
            return cam == null || Player == null ? null : HeldFx.Field<Material>(Player(cam), "_targetMaterial");
        }

        /// The player's own camcorder plays a film.
        public static bool FilmPlaying()
        {
            object cam = FindCamcorder();
            object player = cam == null || Player == null ? null : Player(cam);
            if (player == null) return false;
            if (!_playingBound)
            {
                _playingBound = true;
                _playing = FastField.InstanceProperty<bool>(player.GetType().GetProperty("IsPlaying", HeldFx.Any));
            }
            if (_playing == null) return false;
            // Whether it can be asked before the first film is loaded is not known (IL not read).
            try { return _playing(player); }
            catch (Exception) { return false; }
        }

        /// The film it plays, a path in the game's Resources; "" = none.
        public static string Film()
        {
            if (!FilmPlaying()) return "";
            object cam = FindCamcorder();
            if (Rewinding != null && Rewinding(cam)) return (RewindClip != null ? RewindClip(cam) : null) ?? "";
            IList tapes = Tapes == null ? null : Tapes(cam) as IList;
            int tape = TapeIndex != null ? TapeIndex(cam) : -1;
            return tapes != null && TapePath != null && tape >= 0 && tape < tapes.Count && tapes[tape] != null ? TapePath(tapes[tape]) ?? "" : "";
        }

        /// The map's corners; null = it cannot be read.
        public static Color[] ColorsOf(Component drawer) { return Colors == null ? null : Colors(drawer) as Color[]; }

        public static float LowerEdge(Component drawer) { return MapZ != null ? MapZ(drawer) : 0f; }

        public static Color Drawn(Component drawer)
        {
            FieldInfo f = Drawer.GetField("_toColor", HeldFx.Any);
            return f != null && f.FieldType == typeof(Color) ? (Color)f.GetValue(drawer) : new Color(1f, 1f, 1f, 1f);
        }

        /// The held model with this transform in it: its item id; -1 = none.
        public static int ModelOf(Transform t, Dictionary<int, GameObject> models)
        {
            if (t == null) return -1;
            foreach (KeyValuePair<int, GameObject> kv in models) if (kv.Value != null && t.IsChildOf(kv.Value.transform)) return kv.Key;
            return -1;
        }
    }

    /// Reads it on the recorder's 30 Hz tick: only what is in the hands, and
    /// nothing is allocated while it stays the same.
    public sealed class HeldViewReader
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

        /// Lists an item's parts before it is held; Forget: again when it next is.
        public void List(Transform body, int id) { if (body == _body && !_failed) { ClipsOf(id); HasScreen(id); } }
        public void Forget(int id) { _clips.Remove(id); _hasScreen.Remove(id); }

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
            Color[] colors = HeldView.ColorsOf(_drawer);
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
            _sample.MapZ = HeldView.LowerEdge(_drawer);
            _sample.MapPlace = model.localPosition;
        }
    }
}
