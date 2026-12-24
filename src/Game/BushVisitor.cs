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
    // but that, a small trigger and a still body goes where the runner went
    // (Data/BushWalk), and the game does the rest. Nothing is recorded: old
    // runs too.
    //
    // It is on the layer that meets the bushes' and hardly another, and has
    // a tag nothing asks for: by the tags of buildings a bush is cut down
    // (IL, tasks/notes/T-2153-answers.md). Between replays it stands far
    // under the world: a bush only lets go of what walks out of it, not of
    // what is taken away.
    // ------------------------------------------------------------------
    public sealed class BushVisitor
    {
        private const int Layer = 1;            // TransparentFX
        private const string Tag = "EditorOnly";
        private const float Radius = 0.5f;
        private static readonly Vector3 Away = new Vector3(0f, -5000f, 0f);

        private readonly ManualLogSource _log;
        private readonly BushWalk _walk = new BushWalk();
        private Type _type, _bush, _bushes;
        private Func<object, float> _getSpeed;
        private Action<object, float> _setSpeed;
        private Action<object, Vector3> _setWay;
        private float _speed;                   // how the run came in, for the place _from
        private Vector3 _way, _from;
        private bool _looked, _off, _failed;
        private GameObject _on;
        private Transform _at;
        private Collider _body;
        private Behaviour _listener;

        public BushVisitor(ManualLogSource log) { _log = log; }

        /// The runner is at `p` at the replay's `t`.
        public void Show(IList<RunSample> samples, float t, Vector3 p)
        {
            if (_off || _failed) return;
            try { if (_on != null || Make()) Go(samples, t, p); }
            catch (Exception e)
            {
                // The rest of the replay's world goes on; the next replay tries again.
                _log.LogWarning("Replay world: bushes stay upright round the runner, " + e.GetType().Name + ": " + e.Message);
                Clear();
                _failed = true;
            }
        }

        private void Go(IList<RunSample> samples, float t, Vector3 p)
        {
            switch (_walk.Next(t, p, Time.time, Time.fixedTime))
            {
                case BushWalk.Step.Keep:
                    return;
                case BushWalk.Step.Leave:
                    Leave();
                    return;
                case BushWalk.Step.Stand:
                    // The listener takes the way here for one great leap: nobody may meet it before Enter puts that right.
                    _body.enabled = false;
                    _listener.enabled = true;
                    break;
                case BushWalk.Step.Enter:
                    CameIn(samples, t, p);
                    _setWay(_listener, _way);
                    _setSpeed(_listener, _speed);
                    _body.enabled = true;
                    break;
            }
            // For the steps of the physics (Feet). Somebody who stands is asked for once: that look goes far back.
            if (_walk.Held && (p - _from).sqrMagnitude > 0.01f) CameIn(samples, t, p);
            _at.position = p;
        }

        private void CameIn(IList<RunSample> samples, float t, Vector3 p)
        {
            _from = p;
            BushWalk.CameIn(samples, t, out _way, out _speed);
        }

        /// The replay is over: it walks out of its bush, which stands up by itself.
        public void Clear()
        {
            _failed = false;
            _walk.Reset(Time.fixedTime);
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
                _bush = PartTable.FindType("touchBendingCollisionGS");
                _bushes = PartTable.FindType("touchBendingCollisionGSMultiple");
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
            SphereCollider ball = on.AddComponent<SphereCollider>();
            ball.isTrigger = true;
            ball.radius = Radius;
            Rigidbody still = on.AddComponent<Rigidbody>();
            still.isKinematic = true;
            still.useGravity = false;
            _listener = (Behaviour)on.AddComponent(_type);
            _listener.enabled = false;
            on.AddComponent<Feet>().Of = this;
            _body = ball;
            _at = on.transform;
            _on = on;
            on.SetActive(true);
            _walk.Reset(Time.fixedTime);
            return true;
        }

        private void BeforeStep()
        {
            if (!_walk.Lend(_getSpeed(_listener))) return;
            _setWay(_listener, _way);
            _setSpeed(_listener, _speed);
        }

        private void Met(Collider other)
        {
            if ((_bush != null && other.GetComponent(_bush) != null) || (_bushes != null && other.GetComponent(_bushes) != null)) _walk.Meet();
        }

        private void AfterStep()
        {
            float own;
            if (_walk.Return(out own)) _setSpeed(_listener, own);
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
