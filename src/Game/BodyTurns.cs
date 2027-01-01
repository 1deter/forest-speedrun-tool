using System;
using System.Collections;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Captured cannibals face as they did (T-2278). Only the object with
    // the Animator turns (`..._BASE`), the root does not (PC, 2027-01-01);
    // a restore set the root alone, so an awake one faced the way its new
    // body came. Now its body is turned too, each frame for as long as
    // EnemyKeeper.Clearing: about as long as the game's own routine holds
    // the place it was put on, and up to the frame a wait for the first
    // move may stop the world. Then its AI has it.
    //
    // A coroutine, so it comes after the AI's Update. Sleepers with a pose
    // are turned by SleepersDown.
    // ------------------------------------------------------------------
    public sealed class BodyTurns
    {
        private sealed class One
        {
            public GameObject Go;
            public MonoBehaviour Spawner;
            public Transform Body;
            public float Turn;
        }

        private readonly List<One> _all = new List<One>();
        private readonly Func<GameObject, MonoBehaviour, bool> _isMember;

        public BodyTurns(Func<GameObject, MonoBehaviour, bool> isMember) { _isMember = isMember; }

        private static Transform BodyOf(GameObject go)
        {
            Animator a = go != null ? go.GetComponentInChildren<Animator>(true) : null;
            return a != null && a.transform != go.transform ? a.transform : null;
        }

        /// Null when it has no body of its own.
        public static float? Read(GameObject go)
        {
            Transform body = BodyOf(go);
            return body != null ? (float?)BodyTurn.Of(body.eulerAngles.y, go.transform.eulerAngles.y) : null;
        }

        public void Add(GameObject go, MonoBehaviour spawner, float turn)
        {
            One o = new One();
            o.Go = go;
            o.Spawner = spawner;
            o.Body = BodyOf(go);
            o.Turn = turn;
            if (o.Body != null) _all.Add(o);
        }

        public int Count { get { return _all.Count; } }

        /// Until the placement's despawns are through, or a later placement began.
        public IEnumerator Keep()
        {
            float placed = EnemyKeeper.PlacedTime;
            while (EnemyKeeper.Clearing && EnemyKeeper.PlacedTime == placed)
            {
                bool frozen = ReplayEnemies.Holding && !EnemyKeeper.Restoring;   // a replay keeps them as they are
                for (int i = 0; i < _all.Count && !frozen; i++)
                {
                    One o = _all[i];
                    // Only while it is this family's: the pool hands the same objects on.
                    if (o.Body == null || o.Go == null || !o.Go.activeInHierarchy || !_isMember(o.Go, o.Spawner)) continue;
                    Vector3 e = o.Body.eulerAngles;
                    o.Body.rotation = Quaternion.Euler(e.x, o.Go.transform.eulerAngles.y + o.Turn, e.z);
                }
                yield return null;
            }
        }
    }
}
