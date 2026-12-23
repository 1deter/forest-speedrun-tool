using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Shows on the copy's held things (Game/ArmsReplica) what the runner saw
    // on theirs (Data/HeldViewTrack, T-1218): the things' own animations, the
    // map's squares and pin, the film. The copy has no scripts, so all of it
    // stands still by itself. A run without the recording leaves it so.
    //
    // The paper's mesh and the film's material are made for the copy: the
    // watcher's map and camcorder have the same ones. The film itself is one
    // object for everybody (Resources, IL), so it is left alone while the
    // watcher's own camcorder plays, and in a live run. It has no sound: that
    // is an FMOD event of its own, which the run's sounds have.
    // ------------------------------------------------------------------
    public sealed class HeldViewCopy
    {
        private sealed class Moving
        {
            public PartTrack Track;
            public Animator Anim;
            public string State;
            public int Hash;
            public float At;
        }

        private readonly ManualLogSource _log;
        private HeldViewTrack _track;
        private readonly List<Moving> _moving = new List<Moving>();

        // The map.
        private Transform _map, _pin;
        private MeshFilter _paper;
        private Mesh _was, _mesh;
        private Vector3 _mapWas;
        private Color[] _colors;
        private Color _drawn, _blank;
        private float _xMin, _xMax, _zMax;
        private int _mapNow = -1;

        // The film.
        private Renderer _screen;
        private Material[] _screenWas, _screenOwn;
        private Material _own;
        private Texture _rest;
        private MovieTexture _film;
        private readonly FilmPlay _play = new FilmPlay();
        private string _lost;

        public HeldViewCopy(ManualLogSource log) { _log = log; }

        /// The run that is shown from here on; null = none, or one without the recording.
        public void Use(HeldViewTrack track, Dictionary<int, GameObject> held)
        {
            if (ReferenceEquals(_track, track)) return;
            Clear();
            _track = track;
            if (track == null || (track.Clips.Count == 0 && track.Maps.Count == 0 && track.Films.Count == 0)) return;
            try { SetUp(track, held); }
            catch (Exception ex)
            {
                Clear();
                _track = track;
                if (_log != null) _log.LogWarning("Held things: the copy's show nothing of the run's (" + ex.GetType().Name + " " + ex.Message + ").");
            }
        }

        private void SetUp(HeldViewTrack track, Dictionary<int, GameObject> held)
        {
            string lost = "";
            for (int i = 0; i < track.Clips.Count; i++)
            {
                int id;
                string path;
                GameObject model = null;
                Transform at = HeldFxTrack.Split(track.Clips[i].Key, out id, out path) && held.TryGetValue(id, out model) && model != null
                    ? BodyLook.Find(model.transform, path) : null;
                Moving m = new Moving();
                m.Anim = at != null ? at.GetComponent<Animator>() : null;
                if (m.Anim == null) { lost += " " + track.Clips[i].Key; continue; }
                m.Track = track.Clips[i].Track;
                m.Anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                m.Anim.speed = 0f;
                _moving.Add(m);
            }
            if (track.Maps.Count > 0 && !SetUpMap(track, held)) lost += " the map's paper";
            if (track.Films.Count > 0 && !SetUpFilm(held)) lost += " the camcorder's screen";
            if (_log != null)
                _log.LogInfo("Held things: " + _moving.Count + " of " + track.Clips.Count + " animated, " + track.Maps.Count + " changes of the map, " +
                             track.Films.Count + " of the film" + (lost.Length > 0 ? ", not on the copy:" + lost : "") + ".");
        }

        private bool SetUpMap(HeldViewTrack track, Dictionary<int, GameObject> held)
        {
            Dictionary<int, GameObject> live = new Dictionary<int, GameObject>();
            HeldFx.LiveModels(live);
            Component drawer = HeldView.FindDrawer();
            MeshFilter paper = drawer != null ? HeldFx.Field<MeshFilter>(drawer, "_targetMeshFilter") : null;
            int id = paper != null ? HeldView.ModelOf(paper.transform, live) : -1;
            GameObject model;
            if (id < 0 || !held.TryGetValue(id, out model) || model == null) return false;
            Transform twin = BodyLook.Find(model.transform, BodyLook.Path(live[id].transform, paper.transform));
            _paper = twin != null ? twin.GetComponent<MeshFilter>() : null;
            if (_paper == null || _paper.sharedMesh == null) { _paper = null; return false; }
            _map = model.transform;
            _mapWas = _map.localPosition;
            Transform pin = HeldFx.Field<Transform>(drawer, "_playerPositionPin");
            string pinPath = pin != null ? BodyLook.Path(live[id].transform, pin) : null;
            _pin = pinPath != null ? BodyLook.Find(model.transform, pinPath) : null;
            _xMin = HeldFx.Number(drawer, "_mapXmin", 0f);
            _xMax = HeldFx.Number(drawer, "_mapXmax", 0f);
            _zMax = HeldFx.Number(drawer, "_mapZmax", 0f);

            _was = _paper.sharedMesh;
            _mesh = UnityEngine.Object.Instantiate(_was) as Mesh;
            _drawn = HeldView.Drawn(drawer);
            // A corner nobody walked by has the colour the game began with.
            Color[] now = HeldView.ColorsOf(drawer);
            if (now == null || now.Length != _mesh.vertexCount) now = _mesh.colors;
            _blank = _drawn;
            _blank.a = _drawn.a > 0.5f ? 0f : 1f;
            for (int i = 0; i < now.Length; i++)
                if (Mathf.Abs(now[i].a - _drawn.a) >= 0.99f) { _blank = now[i]; break; }
            _colors = new Color[_mesh.vertexCount];
            _paper.sharedMesh = _mesh;
            return true;
        }

        private bool SetUpFilm(Dictionary<int, GameObject> held)
        {
            Material shared = HeldView.Screen();
            if (shared == null) return false;
            foreach (KeyValuePair<int, GameObject> kv in held)
            {
                Renderer[] all = kv.Value == null ? new Renderer[0] : kv.Value.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    int at = Array.IndexOf(all[i].sharedMaterials, shared);
                    if (at < 0) continue;
                    _screen = all[i];
                    _screenWas = all[i].sharedMaterials;
                    _own = new Material(shared);
                    _own.hideFlags = HideFlags.HideAndDontSave;
                    _rest = _own.HasProperty(HeldView.Emission) ? _own.GetTexture(HeldView.Emission) : null;
                    _screenOwn = (Material[])_screenWas.Clone();
                    _screenOwn[at] = _own;
                    _play.Reset();
                    return true;
                }
            }
            return false;
        }

        // --- every frame ----------------------------------------------------------------

        /// `at`: where the runner stands. `replay`: a replay is watched, not a ghost in a live run; `still`: its clock stands.
        public void Show(float t, Vector3 at, bool replay, bool still)
        {
            if (_track == null) return;
            for (int i = 0; i < _moving.Count; i++) Pose(_moving[i], t);
            if (_mesh != null) Map(t, at);
            if (_screen != null) Film(t, replay, still);
        }

        private static void Pose(Moving m, float t)
        {
            string state;
            float at;
            if (m.Anim == null || !m.Anim.isActiveAndEnabled || !m.Track.ClipAt(t, out state, out at)) { m.At = float.NaN; return; }
            if (!ReferenceEquals(state, m.State))
            {
                m.State = state;
                m.At = float.NaN;
                if (!int.TryParse(state, NumberStyles.Integer, CultureInfo.InvariantCulture, out m.Hash)) m.Hash = 0;
            }
            if (m.At == at || m.Hash == 0 || !m.Anim.HasState(0, m.Hash)) return;
            m.At = at;
            m.Anim.Play(m.Hash, 0, at);
            m.Anim.Update(0f);
        }

        private void Map(float t, Vector3 at)
        {
            if (_map == null || !_map.gameObject.activeInHierarchy) return;
            int now = _track.MapAt(t);
            if (now < 0) return;
            HeldMap m = _track.Maps[now];
            if (now != _mapNow)
            {
                bool same = _mapNow >= 0 && ReferenceEquals(_track.Maps[_mapNow].Drawn, m.Drawn);
                _mapNow = now;
                _map.localPosition = m.Place;
                if (!same)
                {
                    for (int i = 0; i < _colors.Length; i++) _colors[i] = HeldViewTrack.Bit(m.Drawn, i) ? _drawn : _blank;
                    _mesh.colors = _colors;
                }
            }
            if (_pin != null) _pin.localPosition = HeldViewTrack.Pin(at, _xMin, _xMax, m.Z, _zMax);
        }

        private void Film(float t, bool replay, bool still)
        {
            // Once ours runs, theirs may say it plays: the two can be one object.
            int entry = replay && (_film != null || !HeldView.FilmPlaying()) ? _track.FilmAt(t) : -1;
            if (entry >= 0 && _track.Films[entry].Path.Length == 0) entry = -1;
            switch (_play.Step(entry, entry >= 0 ? _track.Films[entry].T : 0f, t, still))
            {
                case FilmPlay.Act.Off: StopFilm(); break;
                case FilmPlay.Act.Start: StartFilm(_track.Films[entry].Path, still); break;
                case FilmPlay.Act.Still: StartFilm(_track.Films[entry].Path, true); break;
                case FilmPlay.Act.Pause: if (_film != null) _film.Pause(); break;
                case FilmPlay.Act.GoOn: if (_film != null) _film.Play(); break;
            }
        }

        private void StartFilm(string path, bool still)
        {
            StopFilm();
            _film = Resources.Load(path) as MovieTexture;
            if (_film == null)
            {
                if (_lost != path && _log != null) _log.LogWarning("Held things: the film " + path + " was not found.");
                _lost = path;
                return;
            }
            _own.SetTexture(HeldView.Emission, _film);
            _screen.sharedMaterials = _screenOwn;
            _film.loop = false;
            _film.Play();
            if (still) _film.Pause();
        }

        private void StopFilm()
        {
            if (_film != null) _film.Stop();
            _film = null;
            if (_own != null) _own.SetTexture(HeldView.Emission, _rest);
            if (_screen != null) _screen.sharedMaterials = _screenWas;
        }

        /// The copy is not drawn: its film stops, and its animators start over when it comes back.
        public void Quiet()
        {
            for (int i = 0; i < _moving.Count; i++) _moving[i].At = float.NaN;
            if (_film == null) return;
            StopFilm();
            _play.Reset();
        }

        private void Clear()
        {
            if (_film != null) StopFilm();
            _play.Reset();
            for (int i = 0; i < _moving.Count; i++) if (_moving[i].Anim != null) _moving[i].Anim.speed = 1f;
            _moving.Clear();
            if (_paper != null) _paper.sharedMesh = _was;
            if (_map != null) _map.localPosition = _mapWas;
            if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
            if (_own != null) UnityEngine.Object.Destroy(_own);
            _map = _pin = null;
            _paper = null;
            _was = _mesh = null;
            _colors = null;
            _mapNow = -1;
            _screen = null;
            _screenWas = _screenOwn = null;
            _own = null;
            _rest = null;
            _lost = null;
            _track = null;
        }

        /// The copy goes: what was made for it too.
        public void Destroy() { Clear(); }
    }
}
