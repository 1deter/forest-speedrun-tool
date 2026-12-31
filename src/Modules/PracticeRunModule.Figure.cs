using System.Globalization;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The copy of the player's body (Game/ArmsReplica) and its two uses:
    // the first-person replay's arms (T-0387) and the ghost's FIGURE, seen
    // from outside in a replay or beside the runner in a live run (T-0979).
    // One copy does both: only one ghost exists at a time.
    //
    // Posed from the run's recorded animator state; a run without it (an
    // older one) idles, walks and runs by the speed and direction of its
    // path (Data/GhostBody.Gait).
    //
    // WHEN IT IS BUILT: 15 ms, the first in a session 118 ms (live
    // 2026-12-22), so never while a run is going. A replay builds a fresh
    // one as it starts. For live runs WarmFigureForRun builds it when the
    // runner is placed at a spot (Go to, a restart, a load - each a hitch
    // already), WarmFigure when it becomes wanted between runs; it then
    // outlives restarts and is built again only after a scene load took it.
    //
    // AFTER A FINISH (T-2205): the run just finished is often the next
    // comparison, and setting the copy up for it (every thing it held) took
    // some 16 to 29 ms of the finish's own frame. Nobody sees the figure
    // before the next run, so it waits (Data/LaterParts), then goes a part a
    // frame. A new arming or a WATCH does what is left at once, as before.
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private ArmsReplica _arms;
        private Attempt _armsFor;
        private bool _armsFailed;      // no copy until the next placement or replay
        private bool _armsBare;        // set up in the middle of a run: hands empty until it ends
        private bool _figureNear = true;   // a live run's ghost is too near the camera to be drawn
        private bool _figureShown;     // this frame's ghost is the copy
        private float _figureT = -1f;  // the run time the walk stands at
        private int[] _armsHashes = new int[0];
        private AnimLayerState[] _poseLayers = new AnimLayerState[0];
        private float[] _poseFloats = new float[0];
        private int _armsHeldIdx = -2;
        private static readonly int[] NoHeld = new int[0];

        private const int LastPart = 4;                // the parts after the held things (ArmsPart)
        private const double LookMs = 4;               // the clothes, in pieces of this long (27 ms at once)
        private readonly LaterParts _armsParts = new LaterParts();
        private readonly System.Collections.Generic.List<int> _armsIds = new System.Collections.Generic.List<int>();
        private readonly int[] _oneId = new int[1];
        private float _figureLongest;
        private string _figurePart = "", _figureLongestPart = "";   // named for the log only
        private int _figureFrames;

        // --- the copy ----------------------------------------------------------------

        /// The copy is there; false when it could not be made (the log says
        /// why; not tried again before the next placement or replay).
        private bool BuildArms()
        {
            if (_arms != null && !_arms.Alive) DestroyArms();   // a load took it
            if (_arms != null) return true;
            if (_armsFailed) return false;
            string why;
            _arms = ArmsReplica.Build(Ctx.Log, out why);
            if (_arms == null)
            {
                _armsFailed = true;
                Ctx.Log.LogWarning("Replay camera: no copy of the player - " + why + ".");
                return false;
            }
            _arms.Show(false);
            return true;
        }

        /// The copy is there and set up for this run.
        private bool EnsureArms(Attempt src)
        {
            if (src == null || !BuildArms()) return false;
            // Another comparison in the middle of a live run (an online run that
            // finished downloading): copying its held items then is a hitch.
            bool live = !_camOn && _timer.Run.Recorder.State == RunRecorder.RunState.Running;
            if (!ReferenceEquals(_armsFor, src) || (_armsBare && !live)) SetUpArms(src, live);
            else if (_armsParts.Left)
            {
                if (live) SetUpArms(src, true);   // begun after a finish and not done: the rest is a hitch too
                else while (_armsParts.Left) ArmsPart(src);
            }
            return true;
        }

        private void SetUpArms(Attempt src, bool bare)
        {
            BeginArms(src, bare);
            while (_armsParts.Left) ArmsPart(src);   // one hitch now, not mid-replay
        }

        /// The copy without the last run's things; what this run needs is left in _armsParts.
        private void BeginArms(Attempt src, bool bare)
        {
            _armsParts.Drop();
            _armsFor = src;
            _armsBare = bare;
            _armsHeldIdx = -2;
            _arms.SetHeld(NoHeld);      // not the last run's, nor what the player held at the copy
            _figureT = -1f;
            _arms.Show(false);          // its animator starts over
            _arms.UseView(null);
            _arms.UseBook(null);
            _arms.UseFx(null);
            _arms.UseLook(null);
            _arms.UseUpgrades(null);
            _arms.PlaceLamp(Vector3.zero, Quaternion.identity, default(ScreenFxState), false);
            AnimTrack an = src.Anim;
            if (an == null || !an.HasPose) return;
            _armsHashes = new int[an.Floats.Length];
            for (int i = 0; i < _armsHashes.Length; i++) _armsHashes[i] = Animator.StringToHash(an.Floats[i]);
            _poseLayers = new AnimLayerState[an.Layers];
            _poseFloats = new float[an.Floats.Length];
            _arms.UseBook(_replayBookCfg.Value ? src.Menus : null);
            if (bare) return;
            _armsIds.Clear();
            an.AllHeldIds(_armsIds);
            _armsParts.Begin(_armsIds.Count + LastPart);
        }

        /// One part of the set-up: each held thing, then what goes on them (all copied by then).
        private void ArmsPart(Attempt src)
        {
            int part = _armsParts.Take();
            if (part < _armsIds.Count)
            {
                _oneId[0] = _armsIds[part];
                _figurePart = "item " + _armsIds[part].ToString(CultureInfo.InvariantCulture);
                _arms.Prepare(_oneId);
                return;
            }
            AnimTrack an = src.Anim;
            switch (part - _armsIds.Count)
            {
                case 0: _figurePart = "lights and fires"; _arms.UseFx(an.Fx); break;
                case 1:
                    if (!_arms.UseLookSome(an.Look, LookMs)) _armsParts.Again();
                    _figurePart = an.Look != null && an.Look.HasAny ? "clothes and blood: " + _arms.Dress.Doing : "clothes and blood";
                    break;
                case 2: _figurePart = "weapon upgrades"; _arms.UseUpgrades(an.Upgrades); break;
                default: _figurePart = "map, films, moving things"; _arms.UseView(an.View); break;
            }
        }

        private void DestroyArms()
        {
            if (_arms != null) { _arms.Show(false); _arms.Destroy(); }
            _arms = null;
            _armsFor = null;
            _armsParts.Drop();
            _armsFailed = false;
        }

        /// The ghost is not drawn this frame. Not in first person: there the
        /// copy is the runner's arms (TickArms).
        private void HideGhostFigure()
        {
            if (_camOn && _camView == ReplayView.FirstPerson) return;
            HideFigure();
        }

        private void HideFigure()
        {
            _figureShown = false;
            if (_arms == null) return;
            _arms.Show(false);
            _figureT = -1f;
        }

        // --- built ahead of a live run ---------------------------------------------------

        /// A live run would show the figure (once there is a run to compare
        /// with: the copy is there before the first finish needs it).
        private bool FigureWanted
        {
            get { return Enabled && ViewsOn && _ghostCfg.Value && FigureLook && _timer.Segment != null && Ctx.Player.Found; }
        }

        /// The runner was placed at a spot: before its clock can start.
        private void WarmFigureForRun()
        {
            if (_camOn) return;
            _armsParts.Now();                // what a finish left waiting is done before this run
            if (_arms == null) _armsFailed = false;
            if (FigureWanted) BuildArms();   // set up for its comparison by the same frame's WarmFigure
        }

        /// Between runs, every tick: the ghost or FIGURE switched on, another
        /// comparison picked, a first run finished. Gone when not wanted.
        private void WarmFigure()
        {
            if (_timer.Run.Recorder.State == RunRecorder.RunState.Running) return;
            if (GameLoading.Now) return;   // the save is still putting the player's clothes and items on
            if (!FigureWanted) { if (_arms != null) DestroyArms(); }
            else if (_armsParts.Waits) WarmFigureLater(_timer.ReferenceAttempt);
            else if (BuildArms()) EnsureArms(_timer.ReferenceAttempt);
        }

        /// A finish: the figure is not set up in this frame (see the top).
        private void FigureLater()
        {
            _armsParts.Wait(Time.unscaledTime);
            _figureLongest = 0f;
            _figureLongestPart = "";
            _figureFrames = 0;
        }

        private void WarmFigureLater(Attempt src)
        {
            if (src == null || !_armsParts.Due(Time.unscaledTime)) return;
            if (_arms != null && _arms.Alive && !_armsParts.Left && !_armsBare && ReferenceEquals(_armsFor, src))
            {
                _armsParts.Now();
                if (_figureFrames > 0)
                    Ctx.Log.LogInfo("Ghost's figure: set up after the finish, a part a frame: " + _figureFrames + " frame(s), the longest " +
                                    _figureLongest.ToString("0.0", CultureInfo.InvariantCulture) + " ms (" + _figureLongestPart + ").");
                return;
            }
            float t = Time.realtimeSinceStartup;
            if (_arms == null || !_arms.Alive) { _figurePart = "the copy"; if (!BuildArms()) _armsParts.Now(); }
            else if (_armsParts.Left && ReferenceEquals(_armsFor, src)) ArmsPart(src);
            else { _figurePart = "the last run's things off"; BeginArms(src, false); }
            _figureFrames++;
            float ms = (Time.realtimeSinceStartup - t) * 1000f;
            if (ms > _figureLongest) { _figureLongest = ms; _figureLongestPart = _figurePart; }
        }

        // --- shown -------------------------------------------------------------------------

        /// The ghost as the player's model at `t`, seen from outside. False:
        /// no copy (the caller draws the wire figure).
        private bool ShowFigure(Attempt src, float t, Vector3 position, float yaw, float pitch)
        {
            if (src == null) return false;
            // Never built in the middle of a run: that is the hitch.
            if (!_camOn && (_arms == null || !_arms.Alive)) return false;
            if (!EnsureArms(src)) return false;

            float opacity = ReplayOpacity;
            if (!_camOn)
            {
                Camera cam = DrawTarget.View();
                _figureNear = cam != null && !GhostBody.NearShown(!_figureNear, cam.transform.position - position);
            }
            if (opacity < GhostBody.GoneBelow || (!_camOn && _figureNear)) { _arms.Show(false); _figureT = -1f; return true; }

            _arms.Show(true);
            if (!PoseArms(src, t, position))
            {
                _arms.Place(position, yaw);
                // From the last pose on: a seek or the first frame settles in one step.
                float dt = _figureT < 0f || t < _figureT || t - _figureT > 0.25f ? 0.25f : t - _figureT;
                float overall, forward, side;
                GhostBody.Gait(src, t, yaw, out overall, out forward, out side);
                if (t != _figureT) _arms.Walk(overall, forward, side, dt);
                _figureT = t;
            }
            ScreenFxState screen = src.Screen != null ? src.Screen.At(t) : default(ScreenFxState);
            Quaternion look = Quaternion.Euler(pitch, yaw, screen.Roll);
            _arms.PlaceLamp(_arms.EyeAt(look, ScreenFxTrack.Rest + screen.Shake), look, screen, false);
            // Its torch lights a replay as it did the run, never the runner's own world.
            _arms.Look.Set(true, _camOn);
            return true;
        }

        /// The recorded pose at `t`; false when the run has none.
        private bool PoseArms(Attempt src, float t, Vector3 position)
        {
            AnimTrack an = src.Anim;
            float yaw;
            if (an != null) t = an.FromFirst(t);
            if (an == null || !an.HasPose || !an.PoseAt(t, _poseLayers, _poseFloats, out yaw)) return false;
            _arms.Place(position, yaw);
            _arms.PoseLayers(_poseLayers, _armsHashes, _poseFloats);
            int held = an.HeldIndexAt(t);
            if (held != _armsHeldIdx && !_armsBare)
            {
                _armsHeldIdx = held;
                _arms.SetHeld(held < 0 ? NoHeld : an.HeldChanges[held].Ids);
            }
            _arms.Fx.Recorded = ReferenceEquals(_soundsFor, src) ? src.Sounds : null;
            _arms.Dress.Show(t);
            _arms.Book.Show(t);
            _arms.Upgrades.Show(t);
            _arms.View.Show(t, position, _camOn, _clock.Paused);
            _arms.Fx.Show(t, _camOn && !_clock.Paused);
            return true;
        }

        /// First person: the copy posed at the clock's time; the camera goes
        /// to its head. False when the run has no recorded arms (then the view
        /// is the plain first person) or there is no copy.
        private bool TickArms(GhostPose g, ScreenFxState screen, ref CamPose target)
        {
            Attempt src = Watched;
            if (src == null || src.Anim == null || !src.Anim.HasPose || !EnsureArms(src)) { HideFigure(); return false; }
            _arms.Show(true);
            if (!PoseArms(src, _clock.T, g.Body)) { HideFigure(); return false; }
            _arms.Look.Set(false, true);
            Quaternion look = Quaternion.Euler(target.Pitch, target.Yaw, screen.Roll);
            target.Position = src.Screen != null ? _arms.EyeAt(look, ScreenFxTrack.Rest + screen.Shake) : _arms.EyeAt(look);
            _arms.PlaceLamp(target.Position, look, screen, true);
            return true;
        }
    }
}
