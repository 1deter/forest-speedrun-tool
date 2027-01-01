using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    /// What the runner's own screen showed at a moment. All zero = a clear
    /// screen and a still camera.
    public struct ScreenFxState
    {
        /// Blood on the screen and frost at its edges, 0..1 as the game counts them.
        public float Blood, Frost;
        /// The picture gone grey (low health); the eyes under a lake's water.
        public bool Grey, InWater;
        /// That water's surface (world height); 0 while not in it.
        public float WaterLevel;
        /// The camera's lean in degrees, and how far it was from its resting
        /// place at the head, in its own frame (a hit, a blast).
        public float Roll;
        public Vector3 Shake;
        /// The lamp a dive switches on at the camera, 0..1 of its full brightness.
        public float Lamp;
        /// The camera's field of view in degrees; 0 = not known (an older run).
        public float View;
        /// The rebreather's mouthpiece, on the camera, was there; the lamp hangs on it.
        public bool Mouthpiece;
    }

    public struct ScreenFxKey
    {
        public float T;
        public ScreenFxState S;
    }

    // ------------------------------------------------------------------
    // The effects on the runner's own screen in a run (T-1185, author
    // 2026-12-22: "we want to preserve all of the relevant sound, visual and
    // animation effects"): blood, frost, the grey of low health, the look
    // under a lake's water, a dive's lamp, and the camera's shake. The shake's turn is in the
    // look (`l|`); its lean and its shift from the head are here.
    //
    // Read with each position (30 Hz), written only when something moved; a
    // reading lies on the straight line between two keys. Nothing yet = clear.
    //
    // Own lines in the .run, skipped by older readers and the site; what is
    // zero at a line's end is left out:
    //   sx|<t>|<flags: 1 grey, 2 in water, 4 mouthpiece>|<blood>|<frost>|<water level>|<roll>|<x>|<y>|<z>|<lamp>|<view>
    //
    // THE FIELD OF VIEW (T-1344) is the camera's own, whatever set it: the
    // open book narrows it (95 to 70 on the PC, 2026-12-22), and the game may
    // change the player's setting itself for that, so the setting is not
    // recorded beside it: the runner's normal one is what the run held longest outside the book.
    // ------------------------------------------------------------------
    public sealed class ScreenFxTrack
    {
        public const string Prefix = "sx";

        /// Smaller moves are not written; the way back to nothing always is.
        public const float LevelThreshold = 0.02f, WaterThreshold = 0.05f, RollThreshold = 0.25f, ShakeThreshold = 0.01f, ViewThreshold = 0.25f;

        /// The camera's place from the head joint while nothing shakes it, in
        /// its own frame (camFollowHead.offsetZ; measured live, T-0387).
        public static readonly Vector3 Rest = new Vector3(0f, 0f, -0.05f);

        public readonly KeyList<ScreenFxKey> Keys = new KeyList<ScreenFxKey>();

        private ScreenFxState _last;      // as written
        private float _lastRead = -1f;

        // --- recording -------------------------------------------------------

        /// True when a key was written.
        public bool Add(float t, ScreenFxState s)
        {
            if (!s.InWater) s.WaterLevel = 0f;
            s.Blood = Level(s.Blood, _last.Blood, LevelThreshold);
            s.Frost = Level(s.Frost, _last.Frost, LevelThreshold);
            s.WaterLevel = Level(s.WaterLevel, _last.WaterLevel, WaterThreshold);
            s.Roll = Level(s.Roll, _last.Roll, RollThreshold);
            s.Lamp = Level(s.Lamp, _last.Lamp, LevelThreshold);
            s.View = s.View > 1f && s.View < 179f ? Level(s.View, _last.View, ViewThreshold) : _last.View;
            // One place: all three when one moved.
            float moved = (s.Shake - _last.Shake).sqrMagnitude;
            if (float.IsNaN(moved) || float.IsInfinity(moved) || moved < ShakeThreshold * ShakeThreshold) s.Shake = _last.Shake;
            if (s.Shake.sqrMagnitude < ShakeThreshold * ShakeThreshold) s.Shake = Vector3.zero;

            float before = _lastRead;
            _lastRead = t;
            if (Same(s, _last)) return false;
            // It stood still until the reading before: the change starts there, not at the last key.
            if (before >= 0f && (Keys.Count == 0 || Keys[Keys.Count - 1].T < before)) Put(before, _last);
            _last = s;
            Put(t, s);
            return true;
        }

        // `now`, or `last` while it has not moved enough. Next to nothing is nothing.
        private static float Level(float now, float last, float threshold)
        {
            if (float.IsNaN(now) || float.IsInfinity(now)) return last;
            if (Math.Abs(now) < threshold * 0.5f) return 0f;
            return Math.Abs(now - last) < threshold ? last : now;
        }

        private static bool Same(ScreenFxState a, ScreenFxState b)
        {
            return a.Grey == b.Grey && a.InWater == b.InWater && a.Mouthpiece == b.Mouthpiece && a.Blood == b.Blood && a.Frost == b.Frost &&
                   a.WaterLevel == b.WaterLevel && a.Roll == b.Roll && a.Lamp == b.Lamp && a.View == b.View &&
                   a.Shake.x == b.Shake.x && a.Shake.y == b.Shake.y && a.Shake.z == b.Shake.z;
        }

        private void Put(float t, ScreenFxState s)
        {
            ScreenFxKey k;
            k.T = t;
            k.S = s;
            Keys.Add(k);
        }

        // --- playback ----------------------------------------------------------

        /// The screen at `t`; clear before the first key (but for the run's first frame, see
        /// AnimTrack.FirstReading), the last one's after it.
        public ScreenFxState At(float t)
        {
            int lo = 0, hi = Keys.Count;      // the first key after t
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (Keys[mid].T <= t) lo = mid + 1; else hi = mid;
            }
            if (lo == 0) return Keys.Count > 0 && Keys[0].T <= AnimTrack.FirstReading ? Keys[0].S : default(ScreenFxState);
            ScreenFxState a = Keys[lo - 1].S;
            if (lo == Keys.Count) return a;
            ScreenFxState b = Keys[lo].S;
            float f = (t - Keys[lo - 1].T) / (Keys[lo].T - Keys[lo - 1].T);
            a.Blood += (b.Blood - a.Blood) * f;
            a.Frost += (b.Frost - a.Frost) * f;
            a.Roll = ReplayCamera.Wrap180(ReplayCamera.LerpAngle(a.Roll, b.Roll, f));
            a.Shake += (b.Shake - a.Shake) * f;
            a.Lamp += (b.Lamp - a.Lamp) * f;
            a.View = a.View > 0f && b.View > 0f ? a.View + (b.View - a.View) * f : a.View > 0f ? a.View : b.View;
            if (a.InWater && b.InWater) a.WaterLevel += (b.WaterLevel - a.WaterLevel) * f;
            return a;
        }

        /// The field of view the run held longest outside the book, `end` being its length; 0 when it
        /// has none. A run that never left the book: the one it held longest in it.
        public float NormalView(float end, MenuTrack menus)
        {
            float v = menus != null ? Longest(end, menus) : 0f;
            return v > 0f ? v : Longest(end, null);
        }

        private float Longest(float end, MenuTrack menus)
        {
            List<float> views = new List<float>(), held = new List<float>();
            for (int i = 0; i < Keys.Count; i++)
            {
                float v = Keys[i].S.View, until = i + 1 < Keys.Count ? Keys[i + 1].T : Math.Max(end, Keys[i].T);
                if (v <= 0f || (i + 1 < Keys.Count && Math.Abs(Keys[i + 1].S.View - v) >= ViewThreshold)) continue;   // on its way
                float time = until - Keys[i].T - (menus != null ? menus.TimeIn("Book", Keys[i].T, until) : 0f);
                if (menus != null && time < 0.05f) continue;
                int at = 0;
                while (at < views.Count && Math.Abs(views[at] - v) >= ViewThreshold) at++;
                if (at == views.Count) { views.Add(v); held.Add(0f); }
                held[at] += time;
            }
            int most = -1;
            for (int i = 0; i < views.Count; i++) if (most < 0 || held[i] > held[most]) most = i;
            return most < 0 ? 0f : views[most];
        }

        /// What the game's blood effect draws of `blood` once it has caught up with it (game-notes, *The blood
        /// overlay*): `lowest` is its least amount, `clear` to `full` the strength it goes between.
        public static float BloodDrawn(float blood, float lowest, float clear, float full)
        {
            float b = Math.Min(1f, Math.Max(0f, blood));
            b = lowest + b * (1f - lowest);
            return Math.Min(1f, Math.Max(0f, clear + b * (full - clear)));
        }

        /// The game's one view for its open book, whatever the setting (live: 70 at 95 and at 75).
        public const float BookView = 70f;
        private const float BookCloses = 2f;   // s: long past its way back

        private static bool AsTheBook(float normal) { return Math.Abs(normal - BookView) < 1f; }

        /// The book is open at `t`, or was just closed and the view not yet back at `normal`.
        public bool AboutBook(float t, float normal, MenuTrack menus)
        {
            if (menus == null) return false;
            KeyList<MenuTrack.Change> views = menus.Of(MenuTrack.View);
            int at = menus.At(MenuTrack.View, t);
            if (at >= 0 && views[at].Value == "Book") return true;
            while (at > 0 && t - views[at].T < BookCloses && views[at - 1].Value != "Book") at--;
            if (at <= 0 || t - views[at].T >= BookCloses) return false;
            float closed = views[at].T;
            if (Math.Abs(At(closed).View - normal) < ViewThreshold) return false;
            for (int i = Keys.Count - 1; i >= 0 && Keys[i].T > closed; i--)
                if (Keys[i].T <= t && Math.Abs(Keys[i].S.View - normal) < ViewThreshold) return false;
            return true;
        }

        /// The field of view for a watcher whose own is `own`, where the runner's was `view` and
        /// normally `normal`. The runner's zoom is kept, not their setting: twice as large there is
        /// twice as large here. The open book is the exception: the game shows it at a view of its own
        /// (BookView), and the recorded cursor fits its page only there. `book` (AboutBook): it is open, opens or
        /// closes, so the way from the watcher's own to that view is as far gone as the runner's was, and
        /// never past either end (I-1727). `menu` 0..1, eased by the clock, stands in for it where the
        /// runner's own view was the book's, which then shows no way. 0 = leave it as it is.
        public static float ViewFor(float own, float normal, float view, bool book, float menu)
        {
            if (view <= 0f || normal <= 0f || own <= 0f) return 0f;
            if (!AsTheBook(normal))
            {
                menu = 0f;
                if (book)
                {
                    float gone = (normal - view) / (normal - BookView);
                    return gone >= 1f ? view : own + (BookView - own) * Math.Max(0f, gone);
                }
            }
            const float Half = (float)(Math.PI / 360.0);
            float v = Math.Abs(view - normal) < ViewThreshold ? own
                    : (float)(Math.Atan(Math.Tan(own * Half) * Math.Tan(view * Half) / Math.Tan(normal * Half)) / Half);
            return v + (view - v) * Math.Min(1f, Math.Max(0f, menu));
        }

        // --- the file ------------------------------------------------------------

        /// A line of the file, split at '|'. A broken one, or one out of order, is left out.
        public void Read(string[] p)
        {
            float t;
            int flags;
            if (p.Length < 3 || !Number(p[1], out t) || !int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out flags)) return;
            if (Keys.Count > 0 && t <= Keys[Keys.Count - 1].T) return;
            float[] v = new float[9];
            for (int i = 0; i < v.Length && i + 3 < p.Length; i++) if (!Number(p[i + 3], out v[i])) return;
            ScreenFxState s;
            s.Grey = (flags & 1) != 0;
            s.InWater = (flags & 2) != 0;
            s.Mouthpiece = (flags & 4) != 0;
            s.Blood = Math.Min(1f, Math.Max(0f, v[0]));
            s.Frost = Math.Min(1f, Math.Max(0f, v[1]));
            s.WaterLevel = v[2];
            s.Roll = v[3];
            s.Shake = new Vector3(v[4], v[5], v[6]);
            s.Lamp = Math.Min(1f, Math.Max(0f, v[7]));
            s.View = v[8] > 1f && v[8] < 179f ? v[8] : 0f;
            Put(t, s);
        }

        private static bool Number(string s, out float v)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
