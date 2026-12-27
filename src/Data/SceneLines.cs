using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The part of Data/AttemptLines that writes how the runner and the world
    // looked (T-1292): what the held things did, clothes and wounds, weapon
    // upgrades, what a held thing shows, the screen's effects, clock and weather, what changed in the
    // world and its moving parts. One line a call with a cursor per list,
    // while the run is still recorded, as Data/ReplayLines does; the formats
    // stand at the top of HeldFxTrack, BodyLookTrack, HeldUpgradeTrack, HeldViewTrack,
    // ScreenFxTrack, SkyTrack, WorldSet, PartSet, SceneSet.
    //
    // All of these lists only grow, and a key in them stays as it is (a
    // SkyLine's and a MovePath's open readings are not in the list yet).
    // A part's end (we) is written once everything before it is: nothing is
    // added to a part that has one (Game/PartWatch: a thing that is there
    // again is a new part).
    // ------------------------------------------------------------------
    internal sealed class SceneLines
    {
        internal const int Sections = 10;

        private readonly Attempt _a;
        private readonly ReplayLines.Kind _parts = new ReplayLines.Kind();
        private readonly List<int> _sky = new List<int>();   // per value of the sky, its keys written
        private int _fxParts, _fxKeys, _names, _lookParts, _looks, _skin, _upgrades, _screen, _lag, _skyLine, _weather, _marks, _partKeys, _maps, _films, _clip;
        private readonly List<int> _clips = new List<int>();   // per held animator, its keys written

        private int _sMeshes, _sLooks, _sThings, _sGroups, _sLevels, _sPieces, _sKeys, _sWay, _sLoose, _sEnds;
        private readonly List<int> _sWays = new List<int>();   // per building, its places written; -1 once its end is
        private readonly List<bool> _sWhole = new List<bool>();

        internal SceneLines(Attempt attempt) { _a = attempt; }

        /// One line (or one part's turn) of the section; false when it has nothing new.
        /// `an`: the arms, null while their header line is not written.
        internal bool More(RunText to, int section, AnimTrack an, ref int idle)
        {
            switch (section)
            {
                case 0: return an != null && an.Fx != null && Held(to, an.Fx);
                case 1: return an != null && an.Look != null && Look(to, an.Look);
                case 2: return an != null && an.Upgrades != null && Upgrade(to, an.Upgrades);
                case 3: return _a.Screen != null && Screen(to, _a.Screen);
                case 4: return _a.Sky != null && Sky(to, _a.Sky);
                case 5: return _a.World != null && Mark(to, _a.World);
                case 6: return an != null && an.View != null && View(to, an.View);
                case 7: return _a.Parts != null && Part(to, _a.Parts, ref idle);
                case 8: return _a.BodyLag != null && Lag(to, _a.BodyLag);
                default: return _a.Scene != null && Building(to, _a.Scene);
            }
        }

        // --- the runner -------------------------------------------------------------

        private bool Held(RunText to, HeldFxTrack fx)
        {
            if (_fxParts < fx.Parts.Count)   // before every state: one may have come in the middle of a pass
            {
                to.Append(HeldFxTrack.PartPrefix).Append('|').Whole(_fxParts).Append('|').Append(Name(fx.Parts[_fxParts])).End();
                _fxParts++;
                return true;
            }
            if (_fxKeys >= fx.Keys.Count) return false;
            float t = fx.Keys[_fxKeys].T;
            F(to.Append(HeldFxTrack.StatePrefix), t);
            for (; _fxKeys < fx.Keys.Count && fx.Keys[_fxKeys].T == t; _fxKeys++)
            {
                HeldFxKey k = fx.Keys[_fxKeys];
                to.Append('|').Whole(k.Part).Append('=').Whole(k.State);
                if (k.Level >= 0f) to.Append(':').Fixed(k.Level, 2);
            }
            to.End();
            return true;
        }

        private bool Look(RunText to, BodyLookTrack look)
        {
            // The names before every look, as above.
            if (_names < look.Names.Count)
            {
                to.Append("la|").Whole(_names).Append('|').Append(BodyLookTrack.CleanName(look.Names[_names])).End();
                _names++;
            }
            else if (_lookParts < look.Parts.Count)
            {
                to.Append("lp|").Whole(_lookParts).Append('|').Append(Name(look.Parts[_lookParts])).End();
                _lookParts++;
            }
            else if (_looks < look.Keys.Count)
            {
                float t = look.Keys[_looks].T;
                F(to.Append("lk"), t);
                for (; _looks < look.Keys.Count && look.Keys[_looks].T == t; _looks++)
                {
                    BodyLookKey k = look.Keys[_looks];
                    to.Append('|').Whole(k.Part).Append('=');
                    if (k.Mesh < 0) { to.Append('-'); continue; }
                    to.Whole(k.Mesh);
                    for (int m = 0; k.Materials != null && m < k.Materials.Length; m++) to.Append(',').Whole(k.Materials[m]);
                }
                to.End();
            }
            else if (_skin < look.Skin.Count)
            {
                SkinKey k = look.Skin[_skin++];
                F(to.Append("ls"), k.T).Append('|').Whole(k.Part);
                for (int v = 0; v < BodyLookTrack.SkinValues; v++) to.Append('|').Fixed(k.Values[v], 2);
                to.End();
            }
            else return false;
            return true;
        }

        private bool Upgrade(RunText to, HeldUpgradeTrack track)
        {
            KeyList<HeldUpgradeTrack.Entry> all = track.Entries;
            if (_upgrades >= all.Count) return false;
            HeldUpgradeTrack.Entry e = all[_upgrades];
            F(to.Append(e.Piece == null ? "hc" : "hu"), e.T).Append('|').Append(Name(e.Holder));
            if (e.Piece == null) _upgrades++;
            else
            {
                to.Append('|').Append(Name(e.Piece.Name));
                // One kind that came at once shares a line.
                for (; _upgrades < all.Count && Together(all[_upgrades], e); _upgrades++)
                    for (int v = 0; v < UpgradePiece.PoseValues; v++)
                        to.Append(v == 0 ? '|' : ',').Short(all[_upgrades].Piece.Pose[v], 5);
            }
            to.End();
            return true;
        }

        private static bool Together(HeldUpgradeTrack.Entry a, HeldUpgradeTrack.Entry b)
        {
            return a.T == b.T && a.Piece != null && string.Equals(a.Holder, b.Holder) && string.Equals(a.Piece.Name, b.Piece.Name);
        }

        private bool View(RunText to, HeldViewTrack view)
        {
            if (_maps < view.Maps.Count)
            {
                HeldMap m = view.Maps[_maps++];
                V(F(F(to.Append("hm"), m.T), m.Z), m.Place).Append('|');
                for (int i = 0; i < m.Drawn.Length; i++)
                    for (int b = 28; b >= 0; b -= 4) to.Append("0123456789abcdef"[(int)(m.Drawn[i] >> b & 15)]);
                to.End();
                return true;
            }
            if (_films < view.Films.Count)
            {
                HeldFilm f = view.Films[_films++];
                F(to.Append("hv"), f.T).Append('|').Append(Name(f.Path)).End();
                return true;
            }
            while (_clips.Count < view.Clips.Count) _clips.Add(0);
            for (; _clip < view.Clips.Count; _clip++)
            {
                HeldClips c = view.Clips[_clip];
                if (_clips[_clip] >= c.Track.Keys) continue;
                ClipKey k = c.Track.Clips[_clips[_clip]++];
                F(F(to.Append("ha"), k.T).Append('|').Append(Name(c.Key)).Append('|').Append(Name(k.State)), k.At).Append('|').Fixed(k.Rate, 5).End();
                return true;
            }
            _clip = 0;
            return false;
        }

        private bool Lag(RunText to, BodyLagTrack track)
        {
            if (_lag >= track.Keys.Count) return false;
            BodyLagKey k = track.Keys[_lag++];
            F(F(F(F(to.Append(BodyLagTrack.Prefix), k.T), k.D.x), k.D.y), k.D.z).End();
            return true;
        }

        private bool Screen(RunText to, ScreenFxTrack track)
        {
            if (_screen >= track.Keys.Count) return false;
            ScreenFxKey k = track.Keys[_screen++];
            F(to.Append(ScreenFxTrack.Prefix), k.T).Append('|').Whole((k.S.Grey ? 1 : 0) + (k.S.InWater ? 2 : 0) + (k.S.Mouthpiece ? 4 : 0));
            int end = to.Length;   // after the last value that is not nothing: the rest is left out
            Value(to, k.S.Blood, ref end);
            Value(to, k.S.Frost, ref end);
            Value(to, k.S.WaterLevel, ref end);
            Value(to, k.S.Roll, ref end);
            Value(to, k.S.Shake.x, ref end);
            Value(to, k.S.Shake.y, ref end);
            Value(to, k.S.Shake.z, ref end);
            Value(to, k.S.Lamp, ref end);
            Value(to, k.S.View, ref end);
            to.Length = end;
            to.End();
            return true;
        }

        private static void Value(RunText to, float v, ref int end)
        {
            F(to, v);
            if (v >= 0.0005f || v <= -0.0005f) end = to.Length;
        }

        // --- the world --------------------------------------------------------------

        private bool Sky(RunText to, SkyTrack sky)
        {
            while (_sky.Count < sky.Lines.Count) _sky.Add(0);
            for (; _skyLine < sky.Lines.Count; _skyLine++)
            {
                SkyLine l = sky.Lines[_skyLine];
                if (_sky[_skyLine] >= l.Keys.Count) continue;
                SkyKey k = l.Keys[_sky[_skyLine]++];
                F(F(to.Append("wc|").Append(l.Name), k.T), k.V).End();
                return true;
            }
            if (_weather >= sky.Changes.Count) { _skyLine = 0; return false; }
            SkyChange c = sky.Changes[_weather++];
            F(to.Append("ww|").Append(AttemptFormat.Clean(c.State)).Append('|').Append(AttemptFormat.Clean(c.Type)), c.T).End();
            return true;
        }

        private bool Mark(RunText to, WorldSet world)
        {
            if (_marks >= world.Marks.Count) return false;
            WorldMark m = world.Marks[_marks++];
            V(F(to.Append("wm|").Append(m.Kind).Append('|').Append(m.Name).Append('|').Append(m.Value), m.T), m.P).End();
            return true;
        }

        private bool Part(RunText to, PartSet set, ref int idle)
        {
            if (!_parts.Next(set.Parts.Count)) return false;
            PartTrack n = set.Parts[_parts.At];
            ReplayLines.Item w = _parts.Items[_parts.At];
            if (!w.Opened)
            {
                w.Opened = true;
                to.Append("wp|").Whole(n.Id).Append('|').Append(n.Sort).Append('|').Append(n.Owner).Append('|').Append(n.Key).Append('|').Append(n.Path);
                R(V(F(to, n.From), n.P), n.R).End();
            }
            else if (w.A < n.Keys && _partKeys < PartSet.MaxKeys)
            {
                int k = w.A++;
                _partKeys++;
                to.Append("wk|").Whole(n.Id);
                if (n.Way != null)
                {
                    PathKey p = n.Way.Keys[k];
                    R(V(F(to, p.T), p.P), p.R).End();
                }
                else if (n.Clips != null)
                {
                    ClipKey c = n.Clips[k];
                    F(F(to, c.T).Append('|').Append(AttemptFormat.Clean(c.State)), c.At).Append('|').Fixed(c.Rate, 5).End();
                }
                else
                {
                    SkyKey s = n.Line != null ? n.Line.Keys[k] : n.Steps[k];
                    F(F(to, s.T), s.V).End();
                }
            }
            else if (n.Until < float.MaxValue)
            {
                w.Done = true;
                F(to.Append("we|").Whole(n.Id), n.Until).End();
            }
            else { idle++; _parts.At++; return true; }
            _parts.Items[_parts.At] = w;
            return true;
        }

        // --- the buildings (Data/SceneSet) ---------------------------------------------

        private bool Building(RunText to, SceneSet set)
        {
            // What a line speaks of stands before it: one may have come in the middle of a pass.
            if (_sMeshes < set.Meshes.Count)
            {
                SceneMesh m = set.Meshes[_sMeshes];
                V(to.Append("nm|").Whole(_sMeshes).Append('|').Append(m.Name).Append('|').Whole(m.Vertices), m.Size).End();
                _sMeshes++;
            }
            else if (_sLooks < set.Looks.Count)
            {
                SceneLook l = set.Looks[_sLooks];
                to.Append("nl|").Whole(_sLooks).Append('|');
                for (int i = 0; i < l.Materials.Length; i++) { if (i > 0) to.Append('+'); to.Append(l.Materials[i]); }
                to.Append('|').Whole(l.Layer).Append('|').Whole(l.Shadow).Append(l.Receives ? "|1" : "|0").End();
                _sLooks++;
            }
            else if (_sThings < set.Things.Count)
            {
                SceneThing n = set.Things[_sThings++];
                _sWays.Add(0);
                _sWhole.Add(false);
                R(V(F(to.Append("nt|").Whole(n.Id).Append('|').Append(n.Name).Append(n.New ? "|1" : "|0"), n.From), n.P), n.R).End();
            }
            else if (_sGroups < set.Groups.Count)
            {
                SceneGroup g = set.Groups[_sGroups];
                V(to.Append("ng|").Whole(_sGroups).Append('|').Whole(g.Thing), g.P).Append('|');
                for (int i = 0; i < g.Far.Length; i++) { if (i > 0) to.Append('+'); to.Short(g.Far[i], 2); }
                to.End();
                _sGroups++;
            }
            else if (_sLevels < set.Levels.Count)
            {
                LevelKey k = set.Levels[_sLevels++];
                F(to.Append("nv|").Whole(k.Group), k.T).Append('|').Whole(k.Level).End();
            }
            else if (_sPieces < set.Pieces.Count)
            {
                ScenePiece p = set.Pieces[_sPieces];
                to.Append("np|").Whole(_sPieces).Append('|').Whole(p.Thing).Append('|').Whole(p.Mesh).Append('|').Whole(p.Group).Append('|').Whole(p.Level).End();
                _sPieces++;
            }
            else if (_sKeys < set.Keys.Count) SceneKeyLine(to, set.Keys[_sKeys++]);
            else if (_sLoose < set.Loose.Things.Count)
            {
                LooseThing n = set.Loose.Things[_sLoose];
                F(to.Append("ns|").Whole(_sLoose).Append('|').Whole(n.Mesh).Append('|').Whole(n.Look), n.From);
                Sized(Turned(V(to, n.P), n.R), n.S).End();
                _sLoose++;
            }
            else if (_sEnds < set.Loose.Ends.Count)
            {
                LooseEnd e = set.Loose.Ends[_sEnds++];
                F(to.Append("nx|").Whole(e.Id), e.T).End();
            }
            else
            {
                for (; _sWay < set.Things.Count; _sWay++)
                {
                    SceneThing n = set.Things[_sWay];
                    int at = _sWays[_sWay];
                    if (at < 0) continue;
                    if (at < n.Way.Keys.Count)
                    {
                        PathKey k = n.Way.Keys[at];
                        _sWays[_sWay]++;
                        R(V(F(to.Append("nw|").Whole(n.Id), k.T), k.P), k.R).End();
                        return true;
                    }
                    if (n.Whole && !_sWhole[_sWay])
                    {
                        _sWhole[_sWay] = true;
                        to.Append("nf|").Whole(n.Id).Append("|1").End();
                        return true;
                    }
                    if (n.Until == float.MaxValue) continue;
                    _sWays[_sWay] = -1;
                    F(to.Append("ne|").Whole(n.Id), n.Until).End();
                    return true;
                }
                _sWay = 0;
                return false;
            }
            return true;
        }

        private static void SceneKeyLine(RunText to, SceneKey k)
        {
            F(to.Append("nk|").Whole(k.Piece), k.T).Append('|').Whole(k.Look);
            if (k.Look >= 0)
            {
                Sized(Turned(V(to, k.P), k.R), k.S);
                for (int i = 0; k.Bones != null && i < k.Bones.Length; i++)
                {
                    to.Append(i == 0 ? '|' : '+');
                    Three(to, k.Bones[i].P, 3).Append(' ');
                    Three(to, k.Bones[i].Euler, 1).Append(' ');
                    Three(to, k.Bones[i].Scale, 4);
                }
            }
            to.End();
        }

        private static RunText Sized(RunText to, Vector3 s)
        {
            to.Append('|').Short(s.x, 4);
            if (Mathf.Abs(s.x - s.y) > 0.00005f || Mathf.Abs(s.x - s.z) > 0.00005f) to.Append('+').Short(s.y, 4).Append('+').Short(s.z, 4);
            return to;
        }

        // The largest of the four is left out and always meant positive: a tenth of a degree at worst.
        private static RunText Turned(RunText to, Turn r)
        {
            int n = SceneSet.Largest(r);
            float sign = (n == 0 ? r.X : n == 1 ? r.Y : n == 2 ? r.Z : r.W) < 0f ? -1f : 1f;
            to.Append('|').Whole(n);
            if (n != 0) F(to, sign * r.X);
            if (n != 1) F(to, sign * r.Y);
            if (n != 2) F(to, sign * r.Z);
            return n != 3 ? F(to, sign * r.W) : to;
        }

        private static RunText Three(RunText to, Vector3 v, int decimals) { return to.Short(v.x, decimals).Append(' ').Short(v.y, decimals).Append(' ').Short(v.z, decimals); }

        /// A name of the game's as it can stand in a line, its spaces kept: it is looked up again by it.
        private static string Name(string s) { return s.Replace('|', ' ').Replace('\n', ' ').Replace('\r', ' '); }

        private static RunText F(RunText to, float v) { return to.Append('|').Fixed(v, 3); }
        private static RunText V(RunText to, Vector3 v) { return F(F(F(to, v.x), v.y), v.z); }
        private static RunText R(RunText to, Turn r) { return F(F(F(F(to, r.X), r.Y), r.Z), r.W); }
    }
}
