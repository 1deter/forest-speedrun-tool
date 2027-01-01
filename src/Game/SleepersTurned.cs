using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A captured sleeper keeps the way it faced (T-2281, second mend).
    // SleepersDown turns its body as it is laid down. A cave family that was
    // there already had been up and about a moment before, and something
    // begun then goes on turning the body, asleep or not: seen 30 to 140
    // degrees off within a second, in steps that got smaller, in 8 of 10
    // RESTARTs (PC, 2027-01-01). What turns it is not known.
    //
    // So it is turned back each frame, after the frame's scripts and before
    // it is drawn, for as long as something turns it (Data/SleepTurnHold);
    // one that wakes for good is let go at once.
    // ------------------------------------------------------------------
    internal sealed class SleepersTurned : MonoBehaviour
    {
        private sealed class One
        {
            public GameObject Go;
            public MonoBehaviour Spawner;
            public Transform Body;
            public Component Sleep;
            public float Yaw, From;
            public Func<bool> Dead;
            public SleepTurnHold Rule;
        }

        private static SleepersTurned _it;
        private static Func<GameObject, MonoBehaviour, bool> _isMember;
        private static Func<Component, bool> _asleep;
        private readonly List<One> _all = new List<One>();

        /// A newer restore places this one: what an older one wanted of it is over.
        internal static void Forget(GameObject go)
        {
            if (_it == null) return;
            for (int i = _it._all.Count - 1; i >= 0; i--)
                if (ReferenceEquals(_it._all[i].Go, go)) _it._all.RemoveAt(i);
        }

        /// From now on. The rule is given back for the restore's log line; null when it has no body.
        internal static SleepTurnHold Hold(GameObject go, MonoBehaviour spawner, Component sleep, float yaw,
                                           Func<GameObject, MonoBehaviour, bool> isMember, Func<Component, bool> asleep, Func<bool> dead)
        {
            Animator body = go != null ? go.GetComponentInChildren<Animator>(true) : null;
            if (body == null || sleep == null) return null;
            if (_it == null)
            {
                GameObject host = new GameObject("ForestOverlay_SleepersTurned");
                host.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(host);
                _it = host.AddComponent<SleepersTurned>();
            }
            Forget(go);
            _isMember = isMember;
            _asleep = asleep;
            One o = new One();
            o.Go = go;
            o.Spawner = spawner;
            o.Body = body.transform;
            o.Sleep = sleep;
            o.Yaw = yaw;
            o.From = Time.time;
            o.Dead = dead;
            o.Rule = new SleepTurnHold();
            _it._all.Add(o);
            _it.enabled = true;
            return o.Rule;
        }

        private void LateUpdate()
        {
            try
            {
                if (ReplayEnemies.Holding && !EnemyKeeper.Restoring) return;   // a replay keeps them as they are
                bool waits = BodyTurns.WaitComes || Time.deltaTime == 0f;
                for (int i = _all.Count - 1; i >= 0; i--)
                {
                    One o = _all[i];
                    // Only while it is this family's: the pool hands the same objects on.
                    if (o.Body == null || !_isMember(o.Go, o.Spawner)) { _all.RemoveAt(i); continue; }
                    Vector3 e = o.Body.eulerAngles;
                    float off = Mathf.Abs(Mathf.DeltaAngle(e.y, o.Yaw));
                    if (o.Rule.Step(Time.time - o.From, off, _asleep(o.Sleep), waits, o.Dead()))
                        o.Body.rotation = Quaternion.Euler(e.x, o.Yaw, e.z);
                    if (o.Rule.Over) _all.RemoveAt(i);
                }
                if (_all.Count == 0) enabled = false;
            }
            catch (Exception ex) { _all.Clear(); enabled = false; Lifecycle.Fail("SleepersTurned.LateUpdate", ex); }
        }
    }
}
