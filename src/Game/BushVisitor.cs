using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Bushes give way to the runner of a replay (T-2153). The game bends a
    // bush round whoever is in its trigger and carries its own
    // `touchBendingPlayerListener`; the replay's figure has none, so in
    // first person an upright bush filled the view. An object with nothing
    // but that, the player's two colliders as triggers (a bush bends once for each, T-2859) and a still body goes where the runner went
    // (Data/BushWalk), and the game does the rest. Nothing is recorded: old
    // runs too.
    //
    // It is on the layer that meets the bushes' and hardly another, and has
    // a tag nothing asks for: by the tags of buildings a bush is cut down
    // (IL, tasks/notes/T-2153-answers.md). Between replays it stands far
    // under the world: a bush only lets go of what walks out of it, not of
    // what is taken away.
    //
    // A bush sways for five more seconds after somebody left, and draws a new
    // visitor in the same place only once that is over: a jump within one bush, or back into one just
    // left, showed it upright and then bent in one step (I-1203: seen in game, that
    // its two slots are the reason is concluded from it). So after a
    // jump the bushes met lately are told that their time is over, before it comes in again.
    //
    // A replay that stands gives the game no time, so after a short jump nothing of this
    // would happen until it plays (I-1709). Where there is a bush at the new place, or the
    // visitor still stands in one, it gets half a second, once per jump.
    // ------------------------------------------------------------------
    public sealed class BushVisitor
    {
        private const int Layer = 1;            // TransparentFX
        private const string Tag = "EditorOnly";
        private const int Bushes = 1 << 3 | 1 << 6 | 1 << 7 | 1 << 11 | 1 << 12 | 1 << 13;   // what its layer meets
        private const int MostMet = 64;         // far more than anyone passes in five seconds
        private static readonly Vector3 Away = new Vector3(0f, -5000f, 0f);

        private readonly ManualLogSource _log;
        private readonly BushWalk _walk = new BushWalk();
        /// One of the game's two bush scripts.
        private sealed class Bush
        {
            public Type Type;
            public Func<object, bool> Left;          // its visitor has gone, and it still sways
            public Func<object, float> Lasts;
            public Action<object, float> SetTimer;
            public Func<object, bool> Touched;       // somebody is in it, or it still sways
            public Action<object, float> SetForce;   // how hard it was come into
            public Func<object, int> First;          // whose collider is in its first place

            // The same of its second place. One collider after the other is taken, so the player's body and head fill both.
            public Func<object, bool> Twice, Left1;
            public Func<object, int> Second;
            public Action<object, float> SetTimer1, SetForce1;

            public int Place(object bush, int of)
            {
                return BushWalk.Place(of, Touched(bush), First(bush), Left(bush), Twice(bush), Second(bush), Left1(bush));
            }
        }

        // Who was in it before this step of the physics: what is written for them stays.
        private struct Before
        {
            public Component Bush;
            public bool Body, Head;
        }

        // Met in this step of the physics: how far the run's had swayed.
        private struct Fresh
        {
            public Component Bush;
            public Bush Kind;
            public bool Body, Head;                  // came into it
            public float Force, Swayed, HeadForce, HeadSwayed;
        }

        private Type _type;
        private readonly Bush[] _kinds = new Bush[2];
        private readonly List<Component> _met = new List<Component>();   // the latest last
        private readonly List<Bush> _metKind = new List<Bush>();
        private Func<object, float> _getSpeed;
        private Action<object, float> _setSpeed;
        private Action<object, Vector3> _setWay;
        private readonly List<Fresh> _fresh = new List<Fresh>();
        private readonly Collider[] _near = new Collider[64];
        private readonly List<Before> _before = new List<Before>();
        private readonly List<Component> _never = new List<Component>();  // the run was in it all along, or is not yet
        private Component _lentFor;             // how the run came into this one, at _lentAt
        private float _lentAt, _speed;
        private Vector3 _way;
        private IList<RunSample> _samples;
        private float _t;                       // of the run's last step of the physics (BushWalk.Stepped)
        private float _wasT, _pace = 1f;        // the replay's time in the last frame, and its pace while it goes on
        private float _frame = 1f / BushWalk.Physics;   // the watcher's frames, seconds: the run's own are not recorded
        private bool _looked, _off, _failed;
        private const float RestsFor = 0.3f;    // seconds: the playhead has stopped
        private float _restT, _restFrom;        // the replay's time it waits at, and since when; unscaled
        private bool _asked;
        private GameObject _on;
        private Transform _at;
        private Collider _body, _head;
        private int _bodyId, _headId;
        private Behaviour _listener;

        public BushVisitor(ManualLogSource log) { _log = log; }

        /// `t`: the replay's time; `held`: the playhead is being dragged.
        public void Show(IList<RunSample> samples, float t, bool held)
        {
            if (_off || _failed) return;
            try { if (_on != null || Make()) Go(samples, t, held); }
            catch (Exception e)
            {
                // The rest of the replay's world goes on; the next replay tries again.
                _log.LogWarning("Replay world: bushes stay upright round the runner, " + e.GetType().Name + ": " + e.Message);
                Clear();
                _failed = true;
            }
        }

        private void Go(IList<RunSample> samples, float t, bool held)
        {
            _samples = samples;
            if (t > _wasT && Time.timeScale > 0f && Time.timeScale != ReplayPace.Fast) _pace = Time.timeScale;   // WorldPace's; paused it stays, so nothing moves
            _wasT = t;
            _t = BushWalk.Stepped(t, _pace);
            _frame = BushWalk.Usual(_frame, Time.unscaledDeltaTime);
            Vector3 p = ReplayCamera.PositionAt(samples, t);
            BushWalk.Step step = _walk.Next(t, p, Time.time, Time.fixedTime);
            AskForTime(t, p, held);
            switch (step)
            {
                case BushWalk.Step.Keep:
                    return;
                case BushWalk.Step.Leave:
                    Leave();
                    return;
                case BushWalk.Step.Stand:
                    // The listener takes the way here for one great leap: nobody may meet it before Enter puts that right.
                    _body.enabled = _head.enabled = false;
                    _listener.enabled = true;
                    Settle();
                    break;
                case BushWalk.Step.Halt:
                    _setSpeed(_listener, 0f);
                    break;
                case BushWalk.Step.GoOn:
                    _setSpeed(_listener, BushWalk.Listened(samples, _t, 1f / _frame));
                    break;
                case BushWalk.Step.Enter:
                    // How it walks now; how it came into a bush is lent for that bush (BeforeStep).
                    _setSpeed(_listener, BushWalk.Listened(samples, _t, 1f / _frame));
                    _body.enabled = _head.enabled = true;
                    _met.Clear();
                    _metKind.Clear();
                    break;
            }
            // The bush hears of the runner by steps, as in the run: the game's listener takes more from those.
            _at.position = ReplayCamera.PositionAt(samples, _t);
        }

        private void AskForTime(float t, Vector3 p, bool held)
        {
            if (!_walk.Waits || held || t != _restT)
            {
                _asked = false;
                _restFrom = Time.unscaledTime;
                _restT = t;
                return;
            }
            if (_asked || Time.unscaledTime - _restFrom < RestsFor) return;
            _asked = true;
            if (AnyBush(p) || AnyBush(_at.position)) WorldPace.Settle(BushWalk.MoveIn);
        }

        private bool AnyBush(Vector3 p)
        {
            int n = Around(p);
            Bush kind;
            for (int i = 0; i < n; i++) if (BushOf(_near[i], out kind) != null) return true;
            return false;
        }

        private int Around(Vector3 p)
        {
            Vector3 up = Vector3.up * (BushWalk.Tall / 2f - BushWalk.Radius);
            return Physics.OverlapCapsuleNonAlloc(p - up, p + up, BushWalk.Radius, _near, Bushes, QueryTriggerInteraction.Collide);
        }

        // In each frame it stands unseen: a bush hears of the leaving in a step of the physics, and ends in its next Update.
        private void Settle()
        {
            for (int i = 0; i < _met.Count; i++)
            {
                Component bush = _met[i];
                Bush kind = _metKind[i];
                if (bush == null) continue;
                if (kind.Left(bush)) kind.SetTimer(bush, kind.Lasts(bush));
                if (kind.Twice != null && kind.Twice(bush) && kind.Left1(bush)) kind.SetTimer1(bush, kind.Lasts(bush));
            }
        }

        /// The replay is over: it walks out of its bush, which stands up by itself.
        public void Clear()
        {
            _failed = false;                // _met stays: another run's replay may come into the same bush at once
            _walk.Reset(Time.fixedTime);
            _samples = null;
            _lentFor = null;
            _never.Clear();
            if (_on != null) Leave();
        }

        /// The plugin goes: the bush is left first.
        public void Remove()
        {
            Clear();
            if (_on != null) UnityEngine.Object.Destroy(_on, 1f);
            _on = null;
        }

        private void Leave()
        {
            // The collider stays as it is: switched off here, the bush would not hear of it.
            _listener.enabled = false;
            _at.position = Away;
        }

        private bool Make()
        {
            if (!_looked)
            {
                _looked = true;
                _type = PartTable.FindType("touchBendingPlayerListener");
                _kinds[0] = KindOf("touchBendingCollisionGS");
                _kinds[1] = KindOf("touchBendingCollisionGSMultiple");
                FieldInfo speed = _type != null ? _type.GetField("Player_Speed") : null;
                FieldInfo way = _type != null ? _type.GetField("Player_Direction") : null;
                if (speed == null || way == null || speed.FieldType != typeof(float) || way.FieldType != typeof(Vector3) || !typeof(Behaviour).IsAssignableFrom(_type))
                {
                    _log.LogWarning("Replay world: bushes stay upright round the runner, touchBendingPlayerListener is not as expected.");
                    _off = true;
                    return false;
                }
                _getSpeed = FastField.Instance<float>(speed);
                _setSpeed = FastField.InstanceSetter<float>(speed);
                _setWay = FastField.InstanceSetter<Vector3>(way);
            }
            // It goes with its scene, as the bushes do; the next frame makes another.
            GameObject on = new GameObject("ForestOverlay.BushVisitor");
            on.SetActive(false);
            on.layer = Layer;
            on.tag = Tag;
            on.transform.position = Away;
            CapsuleCollider body = on.AddComponent<CapsuleCollider>();
            body.isTrigger = true;
            body.radius = BushWalk.Radius;
            body.height = BushWalk.Tall;
            SphereCollider head = on.AddComponent<SphereCollider>();
            head.isTrigger = true;
            head.radius = BushWalk.HeadRadius;
            head.center = Vector3.up * BushWalk.HeadUp;
            Rigidbody still = on.AddComponent<Rigidbody>();
            still.isKinematic = true;
            still.useGravity = false;
            _listener = (Behaviour)on.AddComponent(_type);
            _listener.enabled = false;
            on.AddComponent<Feet>().Of = this;
            _body = body;
            _head = head;
            _bodyId = body.GetInstanceID();
            _headId = head.GetInstanceID();
            _at = on.transform;
            _on = on;
            on.SetActive(true);
            _walk.Reset(Time.fixedTime);
            return true;
        }

        private void BeforeStep()
        {
            _fresh.Clear();
            _before.Clear();
            if (!_walk.Lend(_getSpeed(_listener)) || _samples == null) return;
            // The way in is one for all that meet it in this step (each gets its own strength after it, AfterStep): that into the
            // nearest bush it has not met yet; with none of those the nearest, which may have been away and come up again.
            if (Mathf.Abs(_t - _lentAt) > 0.1f) { _lentFor = null; _never.Clear(); }
            Vector3 p = _at.position;
            int n = Around(p);
            for (int i = 0; i < n; i++)
            {
                Bush kind;
                Component bush = BushOf(_near[i], out kind);
                if (bush == null || kind.Twice == null || !kind.Touched(bush)) continue;
                _before.Add(new Before { Bush = bush, Body = kind.Place(bush, _bodyId) != 0, Head = kind.Place(bush, _headId) != 0 });
            }
            for (int tries = 0; tries < 4; tries++)
            {
                int k = Nearest(n, p);
                if (k < 0) return;
                Bush kind;
                Component of = BushOf(_near[k], out kind);
                // Asked for in each step while it may meet one, and the look goes far back.
                if (!ReferenceEquals(of, _lentFor))
                {
                    Vector3 middle;
                    float reach, tall, swayed;
                    Trigger(_near[k], out middle, out reach, out tall);
                    if (!BushWalk.CameIn(_samples, _t, middle, reach, out _way, out _speed, out swayed, tall, 1f / _frame)) { _lentAt = _t; _never.Add(of); continue; }
                    _lentFor = of;
                    _lentAt = _t;
                }
                _setWay(_listener, _way);
                _setSpeed(_listener, _speed);
                return;
            }
        }

        private int Nearest(int n, Vector3 p)
        {
            int best = -1;
            float near = float.MaxValue;
            bool bestMet = true;
            for (int i = 0; i < n; i++)
            {
                Bush kind;
                Component bush = BushOf(_near[i], out kind);
                if (bush == null || _never.Contains(bush)) continue;
                bool met = _met.Contains(bush);
                if (met && !bestMet) continue;
                Vector3 middle;
                float reach, tall;
                Trigger(_near[i], out middle, out reach, out tall);
                float far = BushWalk.Apart(p, middle, tall);
                if (far >= near && met == bestMet) continue;
                near = far;
                bestMet = met;
                best = i;
            }
            return best;
        }

        private Component BushOf(Collider c, out Bush kind)
        {
            kind = null;
            for (int i = 0; i < _kinds.Length; i++)
            {
                Component bush = _kinds[i] != null ? c.GetComponent(_kinds[i].Type) : null;
                if (bush == null) continue;
                kind = _kinds[i];
                return bush;
            }
            return null;
        }

        // Its middle, and how near the visitor's own middle line meets it.
        private static void Trigger(Collider c, out Vector3 middle, out float reach, out float tall)
        {
            tall = 0f;
            SphereCollider ball = c as SphereCollider;
            if (ball != null)
            {
                Vector3 size = ball.transform.lossyScale;
                middle = ball.transform.TransformPoint(ball.center);
                reach = ball.radius * Mathf.Max(Mathf.Abs(size.x), Mathf.Max(Mathf.Abs(size.y), Mathf.Abs(size.z))) + BushWalk.Radius;
                return;
            }
            Bounds box = c.bounds;
            middle = box.center;
            float wide = (box.extents.x + box.extents.z) / 2f;
            reach = wide + BushWalk.Radius;
            tall = Mathf.Max(0f, box.extents.y - wide);
        }

        private void Met(Collider other)
        {
            for (int i = 0; i < _kinds.Length; i++)
            {
                Component c = _kinds[i] != null ? other.GetComponent(_kinds[i].Type) : null;
                if (c == null) continue;
                Remember(c, _kinds[i]);
                if (_walk.Held) Sway(c, _kinds[i], other);
                return;
            }
        }

        // It lies as far as the run's by then. The bush hears of the meeting before or after this, and begins its time anew:
        // so that is written once the step is over.
        private void Sway(Component c, Bush kind, Collider trigger)
        {
            if (kind.Twice == null) { _walk.Meet(); return; }
            if (_samples == null) return;
            for (int i = 0; i < _fresh.Count; i++) if (ReferenceEquals(_fresh[i].Bush, c)) return;   // the other collider's meeting
            Vector3 middle, way;
            float reach, tall;
            Trigger(trigger, out middle, out reach, out tall);
            Fresh f = new Fresh { Bush = c, Kind = kind };
            f.Body = BushWalk.CameIn(_samples, _t, middle, reach, out way, out f.Force, out f.Swayed, tall, 1f / _frame);
            f.Head = BushWalk.HeadCameIn(_samples, _t, middle, reach, out way, out f.HeadForce, out f.HeadSwayed, tall, 1f / _frame);
            _fresh.Add(f);
        }

        private void Remember(Component c, Bush kind)
        {
            if (kind.Left == null) return;
            int had = _met.IndexOf(c);
            if (had < 0 && _met.Count >= MostMet) had = 0;
            if (had >= 0) { _met.RemoveAt(had); _metKind.RemoveAt(had); }
            _met.Add(c);
            _metKind.Add(kind);
        }

        private Bush KindOf(string name)
        {
            Bush b = new Bush();
            b.Type = PartTable.FindType(name);
            if (b.Type == null) return null;
            FieldInfo left = b.Type.GetField("left", PartTable.Any), timer = b.Type.GetField("timer", PartTable.Any), lasts = b.Type.GetField("duration", PartTable.Any);
            if (left == null || timer == null || lasts == null || left.IsStatic || timer.IsStatic || lasts.IsStatic ||
                left.FieldType != typeof(bool) || timer.FieldType != typeof(float) || lasts.FieldType != typeof(float))
            {
                _log.LogWarning("Replay world: a bush jumped back into sways a while, " + name + " is not as expected.");
                return b;
            }
            FieldInfo touched = Of(b.Type, "touched", typeof(bool)), force = Of(b.Type, "intialTouchForce", typeof(float)), first = Of(b.Type, "Player_ID", typeof(int));
            FieldInfo twice = Of(b.Type, "doubletouched", typeof(bool)), left1 = Of(b.Type, "left1", typeof(bool)), second = Of(b.Type, "Player1_ID", typeof(int));
            FieldInfo timer1 = Of(b.Type, "timer1", typeof(float)), force1 = Of(b.Type, "intialTouchForce1", typeof(float));
            if (touched == null || force == null || first == null || twice == null || left1 == null || second == null || timer1 == null || force1 == null)
                _log.LogWarning("Replay world: a bush jumped into bends by its last frame's walk, " + name + " is not as expected.");
            else
            {
                b.Touched = FastField.Instance<bool>(touched);
                b.SetForce = FastField.InstanceSetter<float>(force);
                b.First = FastField.Instance<int>(first);
                b.Twice = FastField.Instance<bool>(twice);
                b.Left1 = FastField.Instance<bool>(left1);
                b.Second = FastField.Instance<int>(second);
                b.SetTimer1 = FastField.InstanceSetter<float>(timer1);
                b.SetForce1 = FastField.InstanceSetter<float>(force1);
            }
            b.Lasts = FastField.Instance<float>(lasts);
            b.SetTimer = FastField.InstanceSetter<float>(timer);
            b.Left = FastField.Instance<bool>(left);
            return b;
        }

        private static FieldInfo Of(Type type, string name, Type kind)
        {
            FieldInfo f = type.GetField(name, PartTable.Any);
            return f != null && !f.IsStatic && f.FieldType == kind ? f : null;
        }

        private void AfterStep()
        {
            float own;
            if (_walk.Return(out own)) _setSpeed(_listener, own);
            for (int i = 0; i < _fresh.Count; i++)
            {
                Fresh f = _fresh[i];
                if (f.Bush == null) continue;
                Before was = new Before();
                for (int k = 0; k < _before.Count; k++) if (ReferenceEquals(_before[k].Bush, f.Bush)) was = _before[k];
                if (f.Body && !was.Body) Lay(f, _bodyId, f.Force, f.Swayed);
                if (f.Head && !was.Head) Lay(f, _headId, f.HeadForce, f.HeadSwayed);
            }
            _fresh.Clear();
        }

        private static void Lay(Fresh f, int collider, float force, float swayed)
        {
            int place = f.Kind.Place(f.Bush, collider);
            if (place == 1)
            {
                f.Kind.SetForce(f.Bush, force);
                f.Kind.SetTimer(f.Bush, swayed);
            }
            else if (place == 2)
            {
                f.Kind.SetForce1(f.Bush, force);
                f.Kind.SetTimer1(f.Bush, swayed);
            }
        }

        // Round each step of the physics: that is when a bush meets it.
        private sealed class Feet : MonoBehaviour
        {
            public BushVisitor Of;

            private void FixedUpdate()
            {
                try { Of.BeforeStep(); }
                catch (Exception e) { Lifecycle.Fail("Feet.FixedUpdate", e); }
            }

            private void OnTriggerEnter(Collider other)
            {
                try { Of.Met(other); }
                catch (Exception e) { Lifecycle.Fail("Feet.OnTriggerEnter", e); }
            }

            private void Start()
            {
                try { StartCoroutine(After()); }
                catch (Exception e) { Lifecycle.Fail("Feet.Start", e); }
            }

            private IEnumerator After()
            {
                WaitForFixedUpdate step = new WaitForFixedUpdate();
                while (true)
                {
                    yield return step;
                    try { Of.AfterStep(); }
                    catch (Exception e) { Lifecycle.Fail("Feet.After", e); }
                }
            }
        }
    }
}
