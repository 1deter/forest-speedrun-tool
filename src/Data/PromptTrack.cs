using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// One key prompt the runner saw: which action, where, from when to when,
    /// and how its hold bar filled.
    public sealed class PromptTrack
    {
        /// The game's action ("Take", "Craft"), never the key: whoever watches sees their own.
        public string Action = "";
        /// The game's icon object it was drawn with (its prefab's name).
        public string Icon = "";
        public int Flags;          // PromptSet's
        public float From;
        /// When it went; float.MaxValue while it was there to the run's end.
        public float Until = float.MaxValue;
        public Vector3 P;
        /// Its places after the first; null = it stayed.
        public KeyList<PathKey> Way;
        /// How the game puts it on the screen: this far down along the
        /// camera's up, and no nearer / farther from the camera than this.
        public float Drop, Near = 1.45f, Far = 1000f;
        /// Of a few of the HUD's cards: that distance is for a screen this many lines high, and grows
        /// with the height, so that they do not (I-1197). 0 = the distance is as it is. Not recorded.
        public float Lines;
        /// Moved this much on the screen after that (in screens; z = depth).
        public Vector3 Screen;
        public float Size;         // of the icon in the prompt camera's world
        /// The picture it stands at (PromptSet.Pictures), -1 = none, and where that is from P.
        public int Picture = -1;
        public Vector3 PictureOff, PictureSize = new Vector3(1f, 1f, 1f);
        public Turn PictureTurn = Turn.None;
        internal float LastRead;
        public readonly KeyList<HoldKey> Holds = new KeyList<HoldKey>(4);

        /// The bar went evenly from nothing at From to V at To, then was gone.
        public struct HoldKey
        {
            public float From, To, V;
        }

        /// How far from its camera the game puts what is `depth` from the eyes, on a screen `lines` high.
        public float Distance(float depth, float lines)
        {
            float z = Math.Min(Math.Max(Near, Far), Math.Max(Near, depth));
            return Lines > 0f && lines > 0f ? z * lines / Lines : z;
        }

        public bool ShownAt(float t) { return t >= From && t < Until; }

        /// How full its bar is, 0 to 1.
        public float FillAt(float t)
        {
            for (int i = Holds.Count - 1; i >= 0; i--)
            {
                HoldKey h = Holds[i];
                if (t < h.From) continue;
                return t > h.To || h.To <= h.From ? 0f : h.V * (t - h.From) / (h.To - h.From);
            }
            return 0f;
        }

        public Vector3 At(float t)
        {
            if (Way == null || Way.Count == 0) return P;
            float t0 = From;
            Vector3 p0 = P;
            for (int i = 0; i < Way.Count; i++)
            {
                PathKey k = Way[i];
                if (t < k.T)
                {
                    float span = k.T - t0;
                    return span <= 0f ? k.P : p0 + (k.P - p0) * Math.Max(0f, (t - t0) / span);
                }
                t0 = k.T;
                p0 = k.P;
            }
            return p0;
        }
    }

    // ------------------------------------------------------------------
    // The key prompts a run's runner saw (T-1192; docs/decisions.md
    // *Replays: bombs, bodies, prompts and menus*). Own lines in the .run,
    // which older readers and the site skip:
    //
    //   q|<n>|<t>|<action>|<icon>|<flags>|<x>|<y>|<z>|<drop>|<near>|<far>|<size>|<sx>|<sy>|<sz>
    //   qp|<n>|<t>|<x>|<y>|<z>      it is there at t
    //   qf|<n>|<t0>|<t1>|<v>        its bar filled from 0 to v
    //   qz|<n>|<size>               its size when it had grown in (Data/ReplayLines)
    //   qe|<n>|<t>                  it went
    //   qm|<n>|<material>|<layer>|<corners>|<triangles>   a picture (PromptPicture), n from 0
    //   qi|<n>|<picture>|<x>|<y>|<z>|<qx>|<qy>|<qz>|<qw>|<sx>|<sy>|<sz>   the prompt stands at it, so far from its place
    // ------------------------------------------------------------------
    public sealed class PromptSet
    {
        // Safety stops, far above two hours of play.
        public const int MaxPrompts = 50000;
        public const int MaxWay = 100000;
        public const int MaxHolds = 50000;
        public const int MaxPictures = 500;

        public const int FillShown = 1, SideArrow = 2, MiddleArrow = 4;
        /// Only the picture, no key (the skull at a trap).
        public const int NoKey = 8;
        /// On a page of the open book (T-2260): its place is Book()'s, on the screen, not in the world.
        public const int InBook = 16;

        // As the cursor's: a place's centimetre is 0.05 % of a screen height.
        private const float BookScale = 20f;

        /// The place of a key in the book: screen heights from the middle, `z` from the book's camera.
        public static Vector3 Book(float x, float y, float z) { return new Vector3(x * BookScale, y * BookScale, z * BookScale); }

        /// And back.
        public static Vector3 OnBook(Vector3 p) { return new Vector3(p.x / BookScale, p.y / BookScale, p.z / BookScale); }

        private const float WayStep = 0.03f;

        public readonly KeyList<PromptTrack> Prompts = new KeyList<PromptTrack>(4);
        public readonly List<PromptPicture> Pictures = new List<PromptPicture>();
        internal readonly List<string> PictureLines = new List<string>();
        private int _way, _holds;

        public bool Empty { get { return Prompts.Count == 0; } }
        public int HoldCount { get { return _holds; } }

        // --- recording -----------------------------------------------------------

        /// A prompt came at t; null when the run holds no more.
        public PromptTrack Add(float t, string action, string icon, int flags, Vector3 p, float drop, float near, float far, Vector3 screen, float size)
        {
            if (Prompts.Count >= MaxPrompts) return null;
            PromptTrack q = new PromptTrack();
            q.Action = action ?? "";
            q.Icon = icon ?? "";
            q.Flags = flags;
            q.From = q.LastRead = ActorSet.KeyTime(t);
            q.P = Cm(p);
            q.Drop = ActorSet.Q(drop, 1000f);
            q.Near = ActorSet.Q(Math.Min(near, 1000f), 100f);
            q.Far = ActorSet.Q(Math.Min(far, 1000f), 100f);
            q.Screen = screen;
            q.Size = size;
            Prompts.Add(q);
            return q;
        }

        /// A picture's number; the same one has the same number. -1 when the run holds no more.
        public int Picture(PromptPicture p)
        {
            string line = p.Write();
            int n = PictureLines.IndexOf(line);
            if (n >= 0 || Pictures.Count >= MaxPictures) return n;
            Pictures.Add(p);
            PictureLines.Add(line);
            return Pictures.Count - 1;
        }

        public void Stand(PromptTrack q, int picture, Vector3 off, Turn turn, Vector3 size)
        {
            q.PictureOff = off;
            q.PictureTurn = turn;
            q.PictureSize = size;
            q.Picture = picture;
        }

        public void Move(PromptTrack q, float t, Vector3 p)
        {
            t = ActorSet.KeyTime(t);
            Vector3 last = q.Way != null ? q.Way[q.Way.Count - 1].P : q.P;
            float since = q.Way != null ? q.Way[q.Way.Count - 1].T : q.From, before = q.LastRead;
            q.LastRead = t;
            if (_way >= MaxWay || (p - last).sqrMagnitude < WayStep * WayStep) return;
            if (before > since) Key(q, before, last);   // it stayed until then
            Key(q, t, Cm(p));
        }

        private void Key(PromptTrack q, float t, Vector3 p)
        {
            if (q.Way == null) q.Way = new KeyList<PathKey>(4);
            PathKey k;
            k.T = t;
            k.P = p;
            k.R = Turn.None;
            q.Way.Add(k);
            _way++;
        }

        /// Its bar filled from nothing at `from` to v at `to`; said again with
        /// the same `from`, the hold goes on.
        public void Hold(PromptTrack q, float from, float to, float v)
        {
            PromptTrack.HoldKey h;
            // Never before the prompt: a rounded time rounded again can be 1 ms less, and the file's
            // reader drops a hold from before its prompt (T-1366).
            h.From = Math.Max(q.From, ActorSet.KeyTime(from));
            h.To = ActorSet.KeyTime(to);
            h.V = ActorSet.Q(Math.Min(1f, v), 100f);
            if (h.To <= h.From || h.V <= 0f) return;
            int last = q.Holds.Count - 1;
            if (last >= 0 && q.Holds[last].From == h.From) { q.Holds[last] = h; return; }
            if (_holds >= MaxHolds) return;
            q.Holds.Add(h);
            _holds++;
        }

        public void Gone(PromptTrack q, float t) { q.Until = ActorSet.KeyTime(t); }

        private static Vector3 Cm(Vector3 p)
        {
            return new Vector3(ActorSet.Q(p.x, 100f), ActorSet.Q(p.y, 100f), ActorSet.Q(p.z, 100f));
        }

        // --- playing back ------------------------------------------------------------

        /// The first prompt that comes after t (Prompts is in time order).
        public int FirstAfter(float t)
        {
            int lo = 0, hi = Prompts.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Prompts[mid].From <= t) lo = mid + 1; else hi = mid;
            }
            return lo;
        }

        private float _longest;                  // the longest any prompt with an end stood
        private int _firstOpen, _measured = -1;  // the first one without an end; how many were looked at

        /// The prompts up at t, the newest first, into `into`; how many.
        public int ShownAt(float t, int[] into)
        {
            if (_measured != Prompts.Count)
            {
                _measured = Prompts.Count;
                _longest = 0f;
                _firstOpen = int.MaxValue;
                for (int i = 0; i < Prompts.Count; i++)
                    if (Prompts[i].Until < float.MaxValue) _longest = Math.Max(_longest, Prompts[i].Until - Prompts[i].From);
                    else _firstOpen = Math.Min(_firstOpen, i);
            }
            int n = 0;
            // Back to where the longest could still stand and the first of those that stood to the run's end.
            for (int i = FirstAfter(t) - 1; i >= 0 && n < into.Length; i--)
            {
                if (Prompts[i].ShownAt(t)) into[n++] = i;
                else if (t - Prompts[i].From > _longest && i < _firstOpen) break;
            }
            return n;
        }

        // --- the lines -----------------------------------------------------------------

        public static bool IsLine(string first)
        {
            return first == "q" || first == "qp" || first == "qf" || first == "qz" || first == "qe" || first == "qm" || first == "qi";
        }

        /// One line of a file; a broken one, or one past the caps, is skipped
        /// (the lines of a prompt that was skipped name one that is not there).
        public void Parse(string[] p)
        {
            int n, flags;
            float t, a, b;
            Vector3 v;
            if (p[0] == "qm")
            {
                PromptPicture pic = p.Length >= 6 && I(p[1], out n) && n == Pictures.Count && n < MaxPictures ? PromptPicture.Read(p, 2) : null;
                if (pic == null) return;
                Pictures.Add(pic);
                PictureLines.Add(string.Join("|", p, 2, 4));
                return;
            }
            if (p.Length < 3 || !I(p[1], out n) || n < 0 || !N(p[2], out t)) return;
            if (p[0] == "q")
            {
                float drop, size;
                Vector3 screen;
                if (n != Prompts.Count || p.Length < 16 || n >= MaxPrompts || !I(p[5], out flags) || !V(p, 6, out v) || !N(p[9], out drop) ||
                    !N(p[10], out a) || !N(p[11], out b) || !N(p[12], out size) || !V(p, 13, out screen) || (n > 0 && t < Prompts[n - 1].From)) return;
                PromptTrack q = new PromptTrack();
                q.From = t;
                q.Action = p[3];
                q.Icon = p[4];
                q.Flags = flags;
                q.P = v;
                q.Drop = drop;
                q.Near = a;
                q.Far = b;
                q.Screen = screen;
                q.Size = size;
                Prompts.Add(q);
                return;
            }
            if (p[0] == "qz") { if (n < Prompts.Count) Prompts[n].Size = t; return; }
            if (n >= Prompts.Count) return;
            if (p[0] == "qi")
            {
                int picture;
                Vector3 size;
                float x, y, z, w;
                if (p.Length >= 13 && I(p[2], out picture) && picture >= 0 && picture < Pictures.Count && V(p, 3, out v) && N(p[6], out x) && N(p[7], out y) &&
                    N(p[8], out z) && N(p[9], out w) && V(p, 10, out size)) Stand(Prompts[n], picture, v, new Turn(x, y, z, w), size);
                return;
            }
            // Runs from before T-1366 hold that 1 ms.
            if (p[0] == "qf" && t < Prompts[n].From && t > Prompts[n].From - 0.0025f) t = Prompts[n].From;
            if (t < Prompts[n].From) return;
            PromptTrack to = Prompts[n];
            if (p[0] == "qe") { to.Until = t; return; }
            if (p[0] == "qf")
            {
                if (p.Length < 5 || _holds >= MaxHolds || !N(p[3], out a) || !N(p[4], out b) || a <= t ||
                    (to.Holds.Count > 0 && t < to.Holds[to.Holds.Count - 1].To)) return;
                PromptTrack.HoldKey h;
                h.From = t;
                h.To = a;
                h.V = b;
                to.Holds.Add(h);
                _holds++;
                return;
            }
            if (p[0] != "qp" || p.Length < 6 || _way >= MaxWay || !V(p, 3, out v)) return;
            if (to.Way == null || t >= to.Way[to.Way.Count - 1].T) Key(to, t, v);
        }

        private static bool I(string s, out int v)
        {
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
        }

        private static bool N(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }

        private static bool V(string[] p, int at, out Vector3 v)
        {
            v = Vector3.zero;
            float x, y, z;
            if (!N(p[at], out x) || !N(p[at + 1], out y) || !N(p[at + 2], out z)) return false;
            v = new Vector3(x, y, z);
            return true;
        }
    }
}
