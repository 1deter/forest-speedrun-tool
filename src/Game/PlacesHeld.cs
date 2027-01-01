using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Logging;
using ForestOverlay.Core;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A cannibal a restore put on its captured place is seen there from the
    // first frame (T-2280). The game's spawn holds each new body where it
    // rolled it for about a second (spawnMutants.fixMutantPosition, a
    // coroutine that sets the place every frame); EnemyKeeper.Place starts
    // the same routine with the captured place. Seen on the PC (2027-01-01):
    // after a load with no wait they stood at their camp for 0.7 to 0.9 s. Likely the spawn's routine is the last to write until it
    // ends; that is from the code, not read live.
    //
    // So the place is written once more in LateUpdate, after the frame's
    // scripts and coroutines and before it is drawn, about as long as
    // EnemyKeeper's own routine runs, and where a wait for the first move is
    // coming until that has stopped the world (T-2281: an awake one ran up to
    // 12 m off in the last 0.4 s before it). The log says how far off they were
    // (a cave's too: KeepPlaces' own line no longer counts the first second).
    // ------------------------------------------------------------------
    internal sealed class PlacesHeld : MonoBehaviour
    {
        private const float For = 1f;   // s of game time, as the game's routine

        private sealed class One
        {
            public Transform Body;
            public MonoBehaviour Spawner;
            public Vector3 At;
            public bool Over;
            public float From, Off, Until;   // Off: m, the most it was away when written; Until: s, the last time it was
        }

        private static PlacesHeld _it;
        private static Func<GameObject, MonoBehaviour, bool> _isMember;
        private readonly List<One> _all = new List<One>();
        private int _done, _were;
        private float _off, _until;

        internal static ManualLogSource Log;

        /// From now on, in the place of what was asked for it before.
        internal static void Hold(GameObject go, MonoBehaviour spawner, Vector3 at, Func<GameObject, MonoBehaviour, bool> isMember)
        {
            if (go == null) return;
            if (_it == null)
            {
                GameObject host = new GameObject("ForestOverlay_PlacesHeld");
                host.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(host);
                _it = host.AddComponent<PlacesHeld>();
            }
            _isMember = isMember;
            for (int i = _it._all.Count - 1; i >= 0; i--)
                if (_it._all[i].Body == go.transform) _it._all.RemoveAt(i);
            One o = new One();
            o.Body = go.transform;
            o.Spawner = spawner;
            o.At = at;
            o.From = Time.time;
            _it._all.Add(o);
            _it.enabled = true;
        }

        private void LateUpdate()
        {
            try
            {
                bool frozen = ReplayEnemies.Holding && !EnemyKeeper.Restoring;   // a replay keeps them as they are
                for (int i = _all.Count - 1; i >= 0; i--)
                {
                    One o = _all[i];
                    float since = Time.time - o.From;
                    // Only while it is this family's: the pool hands the same objects on.
                    if (o.Body == null || since < 0f || since >= BodyTurns.Longest || o.Over || !_isMember(o.Body.gameObject, o.Spawner))
                    {
                        _all.RemoveAt(i);
                        _done++;
                        if (o.Off > 0f) _were++;
                        _off = Mathf.Max(_off, o.Off);
                        _until = Mathf.Max(_until, o.Until);
                        continue;
                    }
                    if (frozen) continue;
                    float off = Vector3.Distance(o.Body.position, o.At);
                    if (off > 0.5f) { o.Off = Mathf.Max(o.Off, off); o.Until = since; }
                    o.Body.position = o.At;
                    // Asked after the write: in the frame the wait stops the world the AI had its Update too.
                    o.Over = since >= For && !BodyTurns.WaitComes;
                }
                if (_all.Count > 0) return;
                enabled = false;
                if (_were > 0 && Log != null)
                    Log.LogInfo("EnemyKeeper: " + _were + " of " + _done + " cannibal(s) were moved off their captured places just after they were put there and set back at once: " +
                                _off.ToString("0.0", CultureInfo.InvariantCulture) + " m at most, until " + _until.ToString("0.00", CultureInfo.InvariantCulture) + " s after.");
                _done = _were = 0;
                _off = _until = 0f;
            }
            catch (Exception ex) { _all.Clear(); enabled = false; Lifecycle.Fail("PlacesHeld.LateUpdate", ex); }
        }
    }
}
