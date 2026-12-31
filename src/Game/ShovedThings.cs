using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Suitcases that stand elsewhere here than where the run opened them
    // (T-2850): they lie loose, and the runner can push one before opening
    // it. Which one it is: Data/ShovedPick. While a replay shows it, the
    // whole thing (the parent of its script, which has the Rigidbody) lies
    // where the run had it, still, its solid colliders off so that it moves
    // nothing of the watcher's. Then all of it is as it was found.
    //
    // THE POOL: one that is switched off, or was put elsewhere by the game,
    // can be another thing by now. It is let go, moved back only from where
    // this put it, and Lost says whose parts to look for again.
    // ------------------------------------------------------------------
    internal sealed class ShovedThings
    {
        private sealed class Held
        {
            public Component Owner;
            public Transform Root, Parent;
            public Vector3 Place, Put;        // Place, Turned: local, as found
            public Quaternion Turned, Lay;
            public Rigidbody Body;
            public bool Kinematic, Slept;
            public readonly List<Collider> Solid = new List<Collider>();
        }

        private sealed class Guess
        {
            public Vector3 P;
            public Component Is;
            public float Since;
        }

        private readonly List<Held> _held = new List<Held>();
        private readonly List<Guess> _guesses = new List<Guess>();
        private readonly List<Component> _near = new List<Component>();
        private readonly List<float> _away = new List<float>();
        private readonly Collider[] _hits = new Collider[256];

        /// The body it lies on the ground with; null = none.
        private static Transform RootOf(Component owner)
        {
            Transform root = owner.transform.parent;
            return root != null && root.GetComponent<Rigidbody>() != null ? root : null;
        }

        /// The one the run opened at p, its recorded path `path`, once it is sure; null otherwise.
        /// `taken`: it is another one of the run's.
        public Component Find(Type type, string path, Vector3 p, Predicate<Component> taken)
        {
            string kind = KindIn(path);
            if (kind == null) return null;
            // A little further: its body reaches there before its script's place does.
            int hits = Physics.OverlapSphereNonAlloc(p, ShovedPick.Most + 1f, _hits, ~0, QueryTriggerInteraction.Ignore);
            _near.Clear();
            _away.Clear();
            for (int i = 0; i < hits; i++)
            {
                Rigidbody body = _hits[i].attachedRigidbody;
                _hits[i] = null;
                if (body == null || PropSet.KindOf(body.name) != kind) continue;
                // An open one's script is switched off; it counts too.
                Component c = body.GetComponentInChildren(type, true);
                if (c == null || RootOf(c) != body.transform || _near.Contains(c) || taken(c)) continue;
                _near.Add(c);
                _away.Add((c.transform.position - p).magnitude);
            }
            // More about than were told of: the nearest may be missing.
            int at = hits < _hits.Length ? ShovedPick.Of(_away) : -1;
            Component found = at >= 0 ? _near[at] : null;
            _near.Clear();
            return Sure(p, found) ? found : null;
        }

        // `.../SuitCaseSpawnBlue(Clone)001/trigger`: the thing is the script's parent.
        private static string KindIn(string path)
        {
            string[] names = path.Split('/');
            return names.Length > 1 ? PropSet.KindOf(names[names.Length - 2]) : null;
        }

        private bool Sure(Vector3 p, Component found)
        {
            Guess g = null;
            for (int i = 0; i < _guesses.Count && g == null; i++) if ((_guesses[i].P - p).sqrMagnitude < 0.0025f) g = _guesses[i];
            if (g == null) _guesses.Add(g = new Guess { P = p });
            float now = Time.realtimeSinceStartup;
            if (!ReferenceEquals(g.Is, found)) { g.Is = found; g.Since = now; }
            return found != null && now - g.Since >= ShovedPick.Wait;
        }

        /// It lies so that its script stands at p, turned r.
        public void Take(Component owner, Vector3 p, Quaternion r)
        {
            Transform root = RootOf(owner);
            if (root == null) return;
            for (int i = 0; i < _held.Count; i++) if (_held[i].Root == root) return;
            Held h = new Held();
            h.Owner = owner;
            h.Root = root;
            h.Parent = root.parent;
            h.Place = root.localPosition;
            h.Turned = root.localRotation;
            h.Body = root.GetComponent<Rigidbody>();
            h.Kinematic = h.Body.isKinematic;
            h.Slept = h.Body.IsSleeping();
            _held.Add(h);
            Collider[] all = root.GetComponentsInChildren<Collider>(false);
            for (int i = 0; i < all.Length; i++)
                if (all[i].enabled && !all[i].isTrigger) { h.Solid.Add(all[i]); all[i].enabled = false; }
            h.Body.isKinematic = true;
            Quaternion turn = r * Quaternion.Inverse(owner.transform.rotation);
            h.Put = p + turn * (root.position - owner.transform.position);
            root.rotation = h.Lay = turn * root.rotation;
            root.position = h.Put;
        }

        /// The owner of one the game has taken for something else since, let go; null = none.
        public Component Lost()
        {
            for (int i = _held.Count - 1; i >= 0; i--)
            {
                Held h = _held[i];
                if (h.Root != null && h.Root.gameObject.activeInHierarchy && Lies(h))
                {
                    // Let loose, nudged or turned by a script of the game's: held as it was put.
                    if (h.Body != null && !h.Body.isKinematic) h.Body.isKinematic = true;
                    if ((h.Root.position - h.Put).sqrMagnitude > 0.0001f || Quaternion.Angle(h.Root.rotation, h.Lay) > 1f) { h.Root.position = h.Put; h.Root.rotation = h.Lay; }
                    continue;
                }
                Let(h);
                _held.RemoveAt(i);
                _guesses.Clear();   // the same one may stand for another when it comes again
                // Gone for good (its scene went): there is nothing to look for again, its parts see that by themselves.
                if (h.Owner != null) return h.Owner;
            }
            return null;
        }

        /// Everything as it was found.
        public void Clear()
        {
            for (int i = _held.Count - 1; i >= 0; i--) Let(_held[i]);
            _held.Clear();
            _guesses.Clear();
        }

        // About where this put it: the pool has not put it up elsewhere since.
        private static bool Lies(Held h) { return h.Root.parent == h.Parent && (h.Root.position - h.Put).sqrMagnitude < 0.25f; }

        /// The thing of this script is up, and about where the run had it.
        public static bool Stands(Component owner, Vector3 p)
        {
            Transform root = RootOf(owner);
            return root == null || root.gameObject.activeInHierarchy && (owner.transform.position - p).sqrMagnitude < 1f;
        }

        private static void Let(Held h)
        {
            if (h.Root == null) return;
            bool back = Lies(h);
            if (back)
            {
                h.Root.localPosition = h.Place;
                h.Root.localRotation = h.Turned;
            }
            for (int i = 0; i < h.Solid.Count; i++) if (h.Solid[i] != null) h.Solid[i].enabled = true;
            if (h.Body == null) return;
            if (back)
            {
                h.Body.position = h.Root.position;
                h.Body.rotation = h.Root.rotation;
            }
            h.Body.isKinematic = h.Kinematic;
            if (back && h.Slept && h.Root.gameObject.activeInHierarchy) h.Body.Sleep();
        }
    }
}
