using System;
using System.Collections.Generic;
using System.Reflection;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Captured sleepers stay asleep while their restore is fresh (T-2279).
    // The player's noise reaches cannibals every 0.5 s (game-notes *Noise*),
    // and one new body that hears it stands up with its family: seen in the
    // wait after a RESTART in walkToNoiseSource and stop2 (PC, 2027-01-01,
    // 1 of 22, and 3 of 5 where the placement came late, the bodies having
    // stood about for 1.5 s). The plugin looked again only 4.5 s later.
    // Here each frame, until SleepAgain.Fresh is over; then a noise wakes
    // them as always.
    // ------------------------------------------------------------------
    public sealed class SleepersKept
    {
        private sealed class One
        {
            public GameObject Go;
            public MonoBehaviour Spawner;
            public Component Sleep, Brain;
            public Vector3 At;
            public bool Ours, Ordered, Counted;
        }

        private readonly List<One> _all = new List<One>();
        private readonly Func<GameObject, MonoBehaviour, bool> _isMember;
        private readonly Func<GameObject, Vector3, bool> _order;
        private readonly SleepersDown _down;
        private int _woken, _back, _orders, _bad;
        private string _first = "";

        private static PropertyInfo _stateName;
        private static int _busyFrame = -10;

        /// One near by is on its way back to sleep: a wait for the first move lets the world run for it (at most 3 s).
        public static bool Busy { get { return Time.frameCount - _busyFrame <= 1; } }

        public SleepersKept(Func<GameObject, MonoBehaviour, bool> isMember, Func<GameObject, Vector3, bool> order, SleepersDown down)
        {
            _isMember = isMember;
            _order = order;
            _down = down;
        }

        public void Add(GameObject go, MonoBehaviour spawner, Component sleep, Component brain, Vector3 at)
        {
            if (go == null || sleep == null) return;
            One o = new One();
            o.Go = go;
            o.Spawner = spawner;
            o.Sleep = sleep;
            o.Brain = brain;
            o.At = at;
            _all.Add(o);
        }

        private static string State(Component fsm)
        {
            if (fsm == null) return "";
            if (_stateName == null) _stateName = fsm.GetType().GetProperty("ActiveStateName");
            return _stateName != null ? (_stateName.GetValue(fsm, null) as string) ?? "" : "";
        }

        /// Each frame, before the sleepers are laid down.
        public void Tick()
        {
            float since = Time.time - EnemyKeeper.PlacedTime;
            if (Time.timeScale == 0f || !SleepAgain.Fresh(since, BodyTurns.WaitComes) || ReplayEnemies.Holding && !EnemyKeeper.Restoring) return;
            Camera eye = Camera.main;
            for (int i = 0; i < _all.Count; i++)
            {
                One o = _all[i];
                try
                {
                    if (!_isMember(o.Go, o.Spawner)) continue;
                    string state = State(o.Sleep);
                    if (SleepAgain.Meant(state)) { _all.RemoveAt(i--); continue; }
                    SleepAgain.Step step = SleepAgain.Next(state, State(o.Brain), o.Ours, o.Ordered);
                    if (step != SleepAgain.Step.None && !o.Counted)
                    {
                        o.Counted = true;
                        _woken++;
                        if (_first.Length == 0) _first = state.Length > 0 ? state : State(o.Brain);
                    }
                    if (step == SleepAgain.Step.Disable)
                    {
                        DeathSequence.Call(o.Sleep, "SendEvent", "toDisableFSM");
                        o.Ours = true;
                        _back++;
                        _down.Again(o.Go);
                    }
                    else if (step == SleepAgain.Step.Activate)
                    {
                        DeathSequence.Call(o.Sleep, "SendEvent", "toActivateFSM");
                        o.Ours = false;
                    }
                    else if (step == SleepAgain.Step.Order)
                    {
                        o.Ordered = true;
                        if (_order(o.Go, o.At)) _orders++;
                        _down.Again(o.Go);
                    }
                    if (o.Counted && state != "sleeping" &&
                        (eye == null || Vector3.Distance(eye.transform.position, o.Go.transform.position) <= SleepPoseHold.InView)) _busyFrame = Time.frameCount;
                }
                catch (Exception) { _bad++; _all.RemoveAt(i--); }
            }
        }

        /// For the restore's log line; "" when nobody woke.
        public string Note()
        {
            return (_woken > 0 ? ", " + _woken + " woken as they were placed (first seen in " + _first + "), put back " + _back + " time(s), " + _orders + " ordered to sleep" : "") +
                   (_bad > 0 ? ", " + _bad + " not watched (an error)" : "");
        }
    }
}
