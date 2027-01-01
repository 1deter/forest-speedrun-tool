using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Captured sleepers lie at once (T-1254). A cannibal spawned anew is
    // asleep for the game as soon as action_sleepingFSM is in "sleeping",
    // but its body starts on its feet and goes down by the Animator's own
    // steps, seconds later; a spot that waits for the first move stops the
    // world before that (PC, 2026-12-22 and 2027-01-01). So the capture
    // reads where each layer of a sleeper's Animator is, which of the two
    // sleeping poses it drew (randInt1, rolled as the FSM enters the state
    // and written to the Animator every frame) and which way the Animator's
    // object faces, and a restore gives it that.
    //
    // mutantVis has every body it enables off for its first second and then
    // fires resetTrigger, a frame later: a pose given before is lost (IL,
    // tasks/notes/pc-2026-12-22-il/enemies.md). So not before its
    // animEnabled, and again until it stood (Data/SleepPoseHold). That second
    // is game time: a wait for the first move stops the world only once they
    // lie (Laying), at most 3 s after they were placed.
    // ------------------------------------------------------------------
    public sealed class SleepersDown
    {
        private sealed class One
        {
            public GameObject Go;
            public Component Sleep;      // its action_sleepingFSM
            public Animator Body;
            public SleepPose Pose;
            public bool Turn;            // not one that hangs from the ceiling
            public SleepTurnHold After;  // keeps it turned (SleepersTurned), null = nobody does
            public float Turned;         // degrees its body stood off
            public bool Drawn;           // the pose it drew is the captured one
            public readonly SleepPoseHold Hold = new SleepPoseHold();
        }

        private static readonly int DrawHash = Animator.StringToHash(DrawName);
        private const string DrawName = "randInt1";

        private static bool _bound;
        private static Type _vis;
        private static FieldInfo _animOn;   // mutantVis.animEnabled

        private readonly List<One> _all = new List<One>();
        private readonly Func<Component, bool> _asleep;
        private float _last = -1f;
        private static int _layingFrame = -10;

        /// Some captured sleeper near by is still to be laid down (SleepPoseHold.KeepsTheWorldRunning). Good for the
        /// frame after the last Tick too, and off by itself once nobody ticks: a restore that was given up asks nothing.
        public static bool Laying { get { return Time.frameCount - _layingFrame <= 1; } }

        public SleepersDown(Func<Component, bool> asleep) { _asleep = asleep; }

        private static void Bind()
        {
            if (_bound) return;
            _bound = true;
            _vis = GameBridge.FindGameType("mutantVis");
            if (_vis != null) _animOn = _vis.GetField("animEnabled", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (_animOn != null && _animOn.FieldType != typeof(bool)) _animOn = null;
        }

        private static bool On(Animator body)
        {
            return body != null && body.isActiveAndEnabled && body.isInitialized && body.layerCount > 0;
        }

        /// How a sleeper lies now; null when its body is off (far away) or can't be read.
        public static SleepPose Read(GameObject go, Component sleep)
        {
            try
            {
                Animator body = go.GetComponentInChildren<Animator>();
                if (!On(body)) return null;
                SleepPose p = new SleepPose();
                p.Yaw = body.transform.eulerAngles.y;
                object draw = DrawVariable(sleep);
                p.Draw = draw != null ? (int)draw.GetType().GetProperty("Value").GetValue(draw, null) : 0;
                int n = body.layerCount;
                p.Hash = new int[n];
                p.Time = new float[n];
                for (int i = 0; i < n; i++)
                {
                    // On its way into another state: that one.
                    AnimatorStateInfo st = body.IsInTransition(i) ? body.GetNextAnimatorStateInfo(i) : body.GetCurrentAnimatorStateInfo(i);
                    p.Hash[i] = st.fullPathHash;
                    p.Time[i] = SleepPose.TimeOf(st.normalizedTime, st.loop);
                }
                return p;
            }
            catch (Exception) { return null; }
        }

        // The FSM's int of that name (FsmInt), or null.
        private static object DrawVariable(Component sleep)
        {
            if (sleep == null) return null;
            object vars = sleep.GetType().GetProperty("FsmVariables").GetValue(sleep, null);
            Array ints = vars != null ? vars.GetType().GetProperty("IntVariables").GetValue(vars, null) as Array : null;
            for (int i = 0; ints != null && i < ints.Length; i++)
            {
                object v = ints.GetValue(i);
                if (v != null && (v.GetType().GetProperty("Name").GetValue(v, null) as string) == DrawName) return v;
            }
            return null;
        }

        public void Add(GameObject go, Component sleep, SleepPose pose, bool hangs, SleepTurnHold after)
        {
            if (go == null || sleep == null || pose == null || pose.Hash.Length == 0) return;
            One o = new One();
            o.Go = go;
            o.Sleep = sleep;
            o.Body = go.GetComponentInChildren<Animator>(true);
            o.Pose = pose;
            o.Turn = !hangs;
            o.After = after;
            if (o.Body != null) _all.Add(o);
        }

        /// It is put back to sleep, which draws a pose anew (SleepersKept).
        public void Again(GameObject go)
        {
            for (int i = 0; i < _all.Count; i++)
                if (ReferenceEquals(_all[i].Go, go)) { _all[i].Hold.Again(); _all[i].Drawn = false; }
        }

        /// Each frame, also while the world stands. `ran`: seconds the game ran since they were placed.
        public void Tick(float ran)
        {
            Bind();
            Camera eye = Camera.main;
            for (int i = 0; i < _all.Count; i++)
            {
                One o = _all[i];
                if (o.Hold.Done) continue;
                try
                {
                    bool asleep = o.Go != null && o.Go.activeInHierarchy && _asleep(o.Sleep);
                    bool ready = asleep && On(o.Body) && Shown(o.Go) && o.Body.HasState(0, o.Pose.Hash[0]);
                    bool there = ready && o.Body.GetCurrentAnimatorStateInfo(0).fullPathHash == o.Pose.Hash[0] && !o.Body.IsInTransition(0);
                    bool give = o.Hold.Step(ready, there);
                    float away = asleep && eye != null ? Vector3.Distance(eye.transform.position, o.Go.transform.position) : 0f;
                    if (o.Hold.KeepsTheWorldRunning(asleep, away, Time.time - EnemyKeeper.PlacedTime)) _layingFrame = Time.frameCount;
                    if (!give) continue;
                    if (o.Hold.Times == 1) o.Turned = Mathf.Abs(Mathf.DeltaAngle(o.Body.transform.eulerAngles.y, o.Pose.Yaw));
                    if (!o.Drawn)
                    {
                        o.Drawn = true;
                        object draw = DrawVariable(o.Sleep);
                        if (draw != null) draw.GetType().GetProperty("Value").SetValue(draw, o.Pose.Draw, null);
                        o.Body.SetInteger(DrawHash, o.Pose.Draw);
                    }
                    Turn(o);
                    for (int l = 0; l < o.Pose.Hash.Length && l < o.Body.layerCount; l++)
                        if (o.Pose.Hash[l] != 0 && o.Body.HasState(l, o.Pose.Hash[l])) o.Body.Play(o.Pose.Hash[l], l, o.Pose.Time[l]);
                    _last = ran;
                }
                catch (Exception) { _all.RemoveAt(i--); }
            }
        }

        // mutantVis.animEnabled; true when it can't be read (On has looked at the Animator itself).
        private static bool Shown(GameObject go)
        {
            if (_animOn == null) return true;
            Component vis = go.GetComponentInChildren(_vis);
            return vis == null || (bool)_animOn.GetValue(vis);
        }

        private static void Turn(One o)
        {
            if (!o.Turn) return;
            Transform t = o.Body.transform;
            Vector3 e = t.eulerAngles;
            t.rotation = Quaternion.Euler(e.x, o.Pose.Yaw, e.z);
        }

        /// The root was turned again (the sleepers' set-back): its body back with it.
        public void TurnAgain(GameObject go)
        {
            for (int i = 0; i < _all.Count; i++)
                if (ReferenceEquals(_all[i].Go, go) && _all[i].Hold.Held && _all[i].Body != null) Turn(_all[i]);
        }

        /// For the restore's log line; "" when no capture held a pose.
        public string Note()
        {
            if (_all.Count == 0) return "";
            int held = 0, times = 0, kept = 0;
            float turned = 0f, until = 0f;
            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i].Hold.Held) held++;
                times = Mathf.Max(times, _all[i].Hold.Times);
                turned = Mathf.Max(turned, _all[i].Turned);
                if (_all[i].After == null || _all[i].After.Times == 0) continue;
                kept++;
                until = Mathf.Max(until, _all[i].After.Last);
            }
            return ", " + held + " of " + _all.Count + " laid down as captured" +
                   (_last >= 0f ? " (the last " + _last.ToString("0.0", CultureInfo.InvariantCulture) + " s after, " + times + " time(s) at most, bodies turned by up to " +
                                  turned.ToString("0", CultureInfo.InvariantCulture) + " degrees)" : "") +
                   (kept > 0 ? ", " + kept + " turned back to it (until " + until.ToString("0.0", CultureInfo.InvariantCulture) + " s after)" : "");
        }
    }
}
