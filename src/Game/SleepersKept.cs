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
    //
    // Back to sleep the game's own way: the sleeping FSM off (toDisableFSM),
    // then mutantDayCycle.initWakeUp, which for a sleeping family sets the
    // brain's sleepBool and restarts its choice of mood; 0.2 s later that
    // ends in "sleeping". The restore calls it for every sleeper anyway.
    // ------------------------------------------------------------------
    public sealed class SleepersKept
    {
        private sealed class One
        {
            public GameObject Go;
            public MonoBehaviour Spawner;
            public Component Sleep, Brain;
            public int Tries;
            public float Last = -10f;    // game time of the last one
        }

        private readonly List<One> _all = new List<One>();
        private readonly Func<GameObject, MonoBehaviour, bool> _isMember;
        private readonly Action<GameObject> _sleep;
        private readonly SleepersDown _down;
        private int _woken, _back, _bad;
        private string _first = "";

        private static PropertyInfo _stateName;
        private static int _busyFrame = -10;

        /// One near by is on its way back to sleep: a wait for the first move lets the world run for it (at most 3 s).
        public static bool Busy { get { return Time.frameCount - _busyFrame <= 1; } }

        public SleepersKept(Func<GameObject, MonoBehaviour, bool> isMember, Action<GameObject> sleep, SleepersDown down)
        {
            _isMember = isMember;
            _sleep = sleep;
            _down = down;
        }

        public void Add(GameObject go, MonoBehaviour spawner, Component sleep, Component brain)
        {
            if (go == null || sleep == null) return;
            One o = new One();
            o.Go = go;
            o.Spawner = spawner;
            o.Sleep = sleep;
            o.Brain = brain;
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
            if (!SleepAgain.Fresh(since, Time.frameCount - BodyTurns.WaitFrame <= 1) || ReplayEnemies.Holding && !EnemyKeeper.Restoring) return;
            Camera eye = Camera.main;
            for (int i = 0; i < _all.Count; i++)
            {
                One o = _all[i];
                try
                {
                    if (!_isMember(o.Go, o.Spawner)) continue;
                    string state = State(o.Sleep);
                    if (SleepAgain.Meant(state)) { _all.RemoveAt(i--); continue; }
                    string brain = State(o.Brain);
                    if (SleepAgain.Woke(state, brain) && o.Tries < SleepAgain.Most && Time.time - o.Last >= SleepAgain.Every)
                    {
                        if (o.Tries++ == 0) _woken++;
                        if (_first.Length == 0) _first = state + " / " + brain;
                        o.Last = Time.time;
                        _back++;
                        DeathSequence.Call(o.Sleep, "SendEvent", "toDisableFSM");
                        _sleep(o.Go);
                        _down.Again(o.Go);
                    }
                    if (o.Tries > 0 && (state != "sleeping" || Time.time == o.Last) &&
                        (eye == null || Vector3.Distance(eye.transform.position, o.Go.transform.position) <= SleepPoseHold.InView)) _busyFrame = Time.frameCount;
                }
                catch (Exception) { _bad++; _all.RemoveAt(i--); }
            }
        }

        /// For the restore's log line; "" when nobody woke.
        public string Note()
        {
            return (_woken > 0 ? ", " + _woken + " woken as they were placed (first seen in " + _first + "), put back " + _back + " time(s)" : "") +
                   (_bad > 0 ? ", " + _bad + " not watched (an error)" : "");
        }
    }
}
