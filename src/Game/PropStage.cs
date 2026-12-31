using System.Collections.Generic;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // What a run threw and what blew up, on stage in its replay (T-1190):
    // hands each recorded thing and blast a copy (Game/PropReplica) while
    // it is there and moves it on with the replay's clock (Data/PropPlay).
    // The copies a replay needs are made at its start; a kind the game has
    // no prefab for is said once and left out.
    // ------------------------------------------------------------------
    public sealed class PropStage
    {
        /// The game takes an explosion away after this long (Explode.CleanUp).
        private const float BlastLife = 7f;
        private const int MaxCopies = 48;   // of one kind

        private readonly List<PropReplica> _things = new List<PropReplica>();
        private readonly List<PropReplica> _blasts = new List<PropReplica>();
        // Which copy shows an entry now.
        private PropReplica[] _thingOf = new PropReplica[0];
        private PropReplica[] _blastOf = new PropReplica[0];
        private readonly List<string> _failed = new List<string>();
        private PropSet _set;
        private ManualLogSource _log;
        private float _prev;

        public void Set(PropSet set, ManualLogSource log)
        {
            Clear();
            if (set == null || set.Empty) return;
            _set = set;
            _log = log;
            _prev = -1f;
            _thingOf = new PropReplica[set.Props.Count];
            _blastOf = new PropReplica[set.Blasts.Count];
            int things = 0, blasts = 0;
            for (int i = 0; i < set.Props.Count; i++)
            {
                string kind = set.Props[i].Kind;
                if (Elsewhere(kind)) continue;
                if (First(set.Props, i)) things += Make(_things, kind, false, PropPlay.Most(set.Props, kind));
            }
            List<string> kinds = new List<string>();   // each counted once: 400 explosions took seconds (T-1368)
            for (int i = 0; i < set.Blasts.Count; i++)
            {
                string kind = set.Blasts[i].Kind;
                if (kinds.Contains(kind)) continue;
                kinds.Add(kind);
                blasts += Make(_blasts, kind, true, PropPlay.MostBlasts(set.Blasts, kind, BlastLife));
            }
            log.LogInfo("Replay props: " + set.Props.Count + " thrown thing(s) and " + set.Blasts.Count + " explosion(s) recorded; made " +
                        things + " and " + blasts + " copies.");
        }

        // The trunk of a felled tree goes by "tree:<id>" and Game/WorldStage shows it (T-1210).
        private static bool Elsewhere(string kind) { return kind.StartsWith(TreeLook.TrunkKind, System.StringComparison.Ordinal); }

        private static bool First(List<PropTrack> props, int at)
        {
            for (int i = 0; i < at; i++) if (props[i].Kind == props[at].Kind) return false;
            return true;
        }

        private int Make(List<PropReplica> pool, string kind, bool blast, int most)
        {
            string key = (blast ? "b" : "o") + kind;
            if (most > MaxCopies) _log.LogInfo("Replay props: " + most + " of '" + kind + "' are there at once, the newest " + MaxCopies + " are shown.");
            if (_failed.Contains(key)) return 0;
            int made = 0;
            for (int i = 0; i < most && i < MaxCopies; i++)
            {
                string why;
                PropReplica r = PropReplica.Build(kind, blast, out why);
                if (r == null)
                {
                    _failed.Add(key);
                    _log.LogWarning("Replay props: " + (blast ? "the explosion of '" : "'") + kind + "' is not shown, " + why + ".");
                    break;
                }
                if (made == 0 && !blast) CheckParts(r);
                if (made == 0) _log.LogInfo("Replay props: copy made, " + r.Report + ".");
                pool.Add(r);
                made++;
            }
            return made;
        }

        // The recording counts a thing's parts, and the copy's prefab may have others (a part added as it was thrown).
        private void CheckParts(PropReplica r)
        {
            for (int i = 0; i < _set.Props.Count; i++)
            {
                PropTrack o = _set.Props[i];
                if (o.Kind != r.Kind || o.States.Count == 0 || o.Parts == r.Parts) continue;
                _log.LogWarning("Replay props: '" + r.Kind + "' had " + o.Parts + " part(s) in the run and its copy has " + r.Parts + ": shown as the prefab is, not as it changed.");
                return;
            }
        }

        /// Everything as it was at t; `played`: how far the clock ran by itself this frame.
        public void Show(float t, float played)
        {
            if (_set == null) return;
            float prev = _prev;
            _prev = t;
            for (int i = _set.Props.Count - 1; i >= 0; i--)   // the newest first: see Of
            {
                PropTrack o = _set.Props[i];
                if (Elsewhere(o.Kind)) continue;
                PropReplica r = Of(_things, _thingOf, o.Kind, i, o.ShownAt(t));
                if (r == null) continue;
                Vector3 p;
                Turn q;
                float by;
                EffectMove move = o.Path.At(t, out p, out q) ? PropPlay.Effect(o.From, o.Until - o.From, r.On, prev, t, played, out by) : Off(out by);
                if (move != EffectMove.Off) r.Place(p, new Quaternion(q.X, q.Y, q.Z, q.W), true);
                ulong seen;
                // Before Show: it sets each part's age.
                if (move != EffectMove.Off)
                {
                    if (r.Parts == o.Parts && o.SeenAt(t, out seen)) r.See(seen);
                    else r.SeePlain();
                }
                r.Show(move, by, o.From, false, o, t);
                // A fuse is silent while the replay stands still or jumps. Standing, it is held with
                // all other sounds (Game/WorldPace) and goes on from its place; a jump ends it.
                if (move != EffectMove.Hold || !WorldPace.Silent) r.Sound(move == EffectMove.Advance);
                if (move == EffectMove.Off) Free(_thingOf, i);
            }
            for (int i = _set.Blasts.Count - 1; i >= 0; i--)
            {
                RunBlast b = _set.Blasts[i];
                float by;
                PropReplica r = Of(_blasts, _blastOf, b.Kind, i, t >= b.T && t < b.T + BlastLife);
                if (r == null) continue;
                EffectMove move = PropPlay.Effect(b.T, BlastLife, r.On, prev, t, played, out by);
                if (move != EffectMove.Off) r.Place(b.P, Quaternion.identity, false);
                r.Show(move, by, b.T, true, null, t);
                // Heard only when the replay plays over its start; then to its end, through a pause.
                if (PropPlay.Crossed(b.T, prev, t, played)) r.Sound(true);
                else if (move == EffectMove.Jump) r.Sound(false);
                if (move == EffectMove.Off) Free(_blastOf, i);
            }
        }

        /// The replay is about to end: no fuse and no blast is heard from here on.
        public void Hush()
        {
            for (int i = 0; i < _things.Count; i++) _things[i].Sound(false);
            for (int i = 0; i < _blasts.Count; i++) _blasts[i].Sound(false);
        }

        /// One of the copies has this sound on itself.
        public bool Plays(string path)
        {
            for (int i = 0; i < _things.Count; i++) if (_things[i].Plays(path)) return true;
            for (int i = 0; i < _blasts.Count; i++) if (_blasts[i].Plays(path)) return true;
            return false;
        }

        private static EffectMove Off(out float by)
        {
            by = 0f;
            return EffectMove.Off;
        }

        /// The copy that shows entry `user`; a free one when it is due and has none.
        /// When all are taken it gets the oldest entry's: what flies now is seen, the first of many arrows is not.
        private static PropReplica Of(List<PropReplica> pool, PropReplica[] of, string kind, int user, bool due)
        {
            PropReplica r = of[user];
            if (r != null)
            {
                if (r.Alive) return r;
                Free(of, user);
            }
            if (!due) return null;
            PropReplica take = null;
            for (int i = 0; i < pool.Count; i++)
            {
                r = pool[i];
                if (r.Kind != kind || !r.Alive || r.User > user) continue;
                if (take == null || r.User < take.User) take = r;   // a free one has -1
            }
            if (take == null) return null;
            if (take.User >= 0) Free(of, take.User);
            take.User = user;
            take.On = false;   // set afresh
            of[user] = take;
            return take;
        }

        private static void Free(PropReplica[] of, int user)
        {
            of[user].User = -1;
            of[user] = null;
        }

        public void Clear()
        {
            for (int i = 0; i < _things.Count; i++) _things[i].Destroy();
            for (int i = 0; i < _blasts.Count; i++) _blasts[i].Destroy();
            _things.Clear();
            _blasts.Clear();
            _failed.Clear();
            _set = null;
            _thingOf = _blastOf = new PropReplica[0];
            PropReplica.Forget();
        }
    }
}
