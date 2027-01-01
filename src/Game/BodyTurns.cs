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
    // body came. Now its body is turned too, each frame for 1.2 s of game
    // time, about as long as the game's own routine holds the place it was
    // put on, and where a wait for the first move is coming until that has
    // stopped the world (WaitComes; late jobs and sleepers hold it up, by
    // 3 s at most for the sleepers). Then its AI has it.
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

        internal const float Longest = 5f;   // s of game time since the placement, for PlacesHeld too
        private const float For = 1.2f;   // s of game time since the placement

        /// The frame in which a wait for the first move last said that it is about to stop the world, or does.
        public static int WaitFrame = -10;
        internal static bool WaitComes { get { return Time.frameCount - WaitFrame <= 1 && Time.timeScale != 0f; } }

        // Who was given this object last: a restore soon after another must not turn it back.
        private static readonly Dictionary<int, BodyTurns> _owner = new Dictionary<int, BodyTurns>();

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
            if (o.Body == null) return;
            _all.Add(o);
            _owner[go.GetInstanceID()] = this;
        }

        public int Count { get { return _all.Count; } }

        public IEnumerator Keep()
        {
            float placed = Time.time;
            while (true)
            {
                bool frozen = ReplayEnemies.Holding && !EnemyKeeper.Restoring;   // a replay keeps them as they are
                for (int i = 0; i < _all.Count && !frozen; i++)
                {
                    One o = _all[i];
                    // Only while it is this family's: the pool hands the same objects on.
                    BodyTurns owner;
                    if (o.Body == null || o.Go == null || !_owner.TryGetValue(o.Go.GetInstanceID(), out owner) || owner != this || !o.Go.activeInHierarchy || !_isMember(o.Go, o.Spawner)) continue;
                    Vector3 e = o.Body.eulerAngles;
                    o.Body.rotation = Quaternion.Euler(e.x, o.Go.transform.eulerAngles.y + o.Turn, e.z);
                }
                // Asked after the turn: in the frame the wait stops the world the AI had its Update too.
                float since = Time.time - placed;
                if (since >= For && (since >= Longest || !WaitComes)) break;
                yield return null;
            }
            List<int> mine = new List<int>();
            foreach (KeyValuePair<int, BodyTurns> kv in _owner) if (kv.Value == this) mine.Add(kv.Key);
            for (int i = 0; i < mine.Count; i++) _owner.Remove(mine[i]);
        }
    }
}
