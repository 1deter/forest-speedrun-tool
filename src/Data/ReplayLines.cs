using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The part of Data/AttemptLines that writes what a replay shows beside
    // the runner: things thrown, blasts, sounds, bodies, prompts, what was
    // open, the inventory screen and its cards, the icons over places. One line a call, with a cursor per list,
    // while the run is still recorded; the formats stand at the top of
    // PropTrack, SoundTrack, BodyTrack, PromptTrack, MenuTrack, BagTrack,
    // UiTrack, DrawTrack, SignTrack.
    //
    // Held back until it can no longer change: the bar of a prompt being
    // held, and a prompt's size when it is not the one it came with (it may
    // grow in). An end (oe, ye, ce, qe) is written once everything before it is.
    // A thing that is over and written is not looked at again.
    // ------------------------------------------------------------------
    internal sealed class ReplayLines
    {
        internal const int Sections = 10;

        // How far one thing is written.
        internal struct Item
        {
            public bool Opened, Bones, Done;
            public int A, B, C, D;
            public float Size;           // a prompt's, as last written
            public Vector3[] Placed;     // a body's bones as last written; null = none yet
            public bool[] Seen;
        }

        // The things of one kind: those before First are all written.
        internal sealed class Kind
        {
            public Item[] Items = new Item[0];
            public int First, At;

            /// The next thing that may have a line, from where the pass is; false at its end.
            public bool Next(int count)
            {
                if (count > Items.Length) Array.Resize(ref Items, Math.Max(count, Items.Length * 2));
                while (First < count && Items[First].Done) First++;
                if (At < First) At = First;
                while (At < count && Items[At].Done) At++;
                if (At < count) return true;
                At = 0;
                return false;
            }
        }

        private readonly Attempt _a;
        private readonly Kind _props = new Kind(), _bodies = new Kind(), _prompts = new Kind(), _parts = new Kind(), _signs = new Kind();
        private readonly List<int> _running = new List<int>();   // sounds that run on and are not over
        private readonly List<int> _way = new List<int>();       // how many places of each are written
        private int _blasts, _names, _sounds, _run, _menus, _mats, _pieces, _states, _changes, _moves, _pictures, _told, _kinds, _looks, _marks, _frames;
        private bool _signsSaid;
        private readonly int[] _menuNext = new int[MenuTrack.Kinds];

        internal ReplayLines(Attempt attempt) { _a = attempt; }

        /// One line (or one thing's turn) of the section; false when it has nothing new.
        internal bool More(RunText to, int section, bool last, ref int idle)
        {
            switch (section)
            {
                case 0: return _a.Props != null && Prop(to, _a.Props, ref idle);
                case 1: return _a.Props != null && Blast(to, _a.Props);
                case 2: return _a.Sounds != null && Sound(to, _a.Sounds, ref idle);
                case 3: return _a.Bodies != null && Body(to, _a.Bodies, ref idle);
                case 4: return _a.Prompts != null && Prompt(to, _a.Prompts, last, ref idle);
                case 5: return _a.Menus != null && _a.Menus.Line(to, ref _menus, _menuNext);
                case 6: return _a.Bag != null && Bag(to, _a.Bag, ref idle);
                case 7: return _a.Ui != null && Ui(to, _a.Ui);
                case 8: return _a.Drawn != null && _a.Drawn.Line(to, ref _marks, ref _frames);
                default: return _a.Signs != null && Sign(to, _a.Signs, ref idle);
            }
        }

        private bool Prop(RunText to, PropSet set, ref int idle)
        {
            if (!_props.Next(set.Props.Count)) return false;
            PropTrack o = set.Props[_props.At];
            Item w = _props.Items[_props.At];
            if (!w.Opened)
            {
                w.Opened = true;
                F(to.Append("o|").Whole(o.Id), o.From).Append('|').Append(AttemptFormat.Clean(o.Kind)).End();
            }
            else if (w.A < o.Path.Keys.Count)
            {
                PathKey p = o.Path.Keys[w.A++];
                R(V(F(to.Append("op|").Whole(o.Id), p.T), p.P), p.R).End();
            }
            else if (w.B < o.States.Count)
            {
                PropState s = o.States[w.B++];
                Hex(F(to.Append("os|").Whole(o.Id), s.T).Append('|').Whole(o.Parts).Append('|'), s.Seen).End();
            }
            else if (o.Until < float.MaxValue)
            {
                w.Done = true;
                F(to.Append("oe|").Whole(o.Id), o.Until).Append('|').Append(AttemptFormat.Clean(o.How)).End();
            }
            else { idle++; _props.At++; return true; }
            _props.Items[_props.At] = w;
            return true;
        }

        private bool Blast(RunText to, PropSet set)
        {
            if (_blasts >= set.Blasts.Count) return false;
            RunBlast b = set.Blasts[_blasts++];
            V(F(to.Append("ob"), b.T).Append('|').Append(AttemptFormat.Clean(b.Kind)), b.P).Append('|').Whole(b.By).End();
            return true;
        }

        private bool Sound(RunText to, SoundSet set, ref int idle)
        {
            if (_names < set.Names.Count)   // before every sound: one may have come in the middle of a pass
            {
                to.Append("yn|").Append(AttemptFormat.Clean(set.Names[_names])).Append('|').Append(set.RunsOn(_names) ? '1' : '0').End();
                _names++;
                return true;
            }
            if (_sounds < set.Sounds.Count)
            {
                RunSound s = set.Sounds[_sounds];
                Tenths(F(to.Append('y'), s.T).Append('|').Whole(s.Name), s.P).End();
                if (s.Runs) { _running.Add(_sounds); _way.Add(0); }
                _sounds++;
                return true;
            }
            if (_run >= _running.Count) { _run = 0; return false; }
            int n = _running[_run];
            RunSound on = set.Sounds[n];
            if (on.Way != null && _way[_run] < on.Way.Count)
            {
                PathKey k = on.Way[_way[_run]++];
                Tenths(F(to.Append("yp|").Whole(n), k.T), k.P).End();
            }
            else if (on.Until < float.MaxValue)
            {
                F(to.Append("ye|").Whole(n), on.Until).End();
                int end = _running.Count - 1;
                _running[_run] = _running[end];
                _way[_run] = _way[end];
                _running.RemoveAt(end);
                _way.RemoveAt(end);
            }
            else { idle++; _run++; }
            return true;
        }

        private bool Body(RunText to, BodySet set, ref int idle)
        {
            if (!_bodies.Next(set.Bodies.Count)) return false;
            BodyTrack b = set.Bodies[_bodies.At];
            Item w = _bodies.Items[_bodies.At];
            if (!w.Opened)
            {
                w.Opened = true;
                F(to.Append("c|").Whole(b.Id), b.From).Append('|').Append(AttemptFormat.Clean(b.Kind)).End();
            }
            else if (!w.Bones)
            {
                w.Bones = true;
                w.Placed = new Vector3[b.Bones.Length];
                w.Seen = new bool[b.Bones.Length];
                to.Append("cn|").Whole(b.Id).Append('|');
                for (int k = 0; k < b.Bones.Length; k++) { if (k > 0) to.Append(','); to.Append(b.Bones[k]); }
                to.End();
            }
            else if (w.A < b.Times.Count) Pose(to, b, w.A++, w);
            else if (w.B < b.Looks.Count)
            {
                BodyTrack.LookKey l = b.Looks[w.B++];
                F(to.Append("cl|").Whole(b.Id), l.T).Append('|').Append(AttemptFormat.Clean(l.Look)).End();
            }
            else if (w.C < b.Blood.Count)
            {
                BodyTrack.BloodKey d = b.Blood[w.C++];
                R(F(to.Append("cd|").Whole(b.Id), d.T), d.Damage).End();
            }
            else if (w.D < b.FireMarks.Count)
            {
                BodyTrack.FireMark m = b.FireMarks[w.D++];
                F(to.Append("cf|").Whole(b.Id), m.T).Append('|').Whole(m.Slot);
                if (m.On)
                {
                    BodyTrack.Fire f = b.Fires[m.Slot];
                    to.Append('|').Whole(f.Bone).Append('|').Append(f.InWorld ? BodyTrack.World : "").Append(AttemptFormat.Clean(f.Prefab));
                    R(V(to, f.P), f.R);
                }
                to.End();
            }
            else if (b.Until < float.MaxValue)
            {
                w.Done = true;
                w.Placed = null;
                w.Seen = null;
                F(to.Append("ce|").Whole(b.Id), b.Until).End();
            }
            else { idle++; _bodies.At++; return true; }
            _bodies.Items[_bodies.At] = w;
            return true;
        }

        private static void Pose(RunText to, BodyTrack b, int at, Item w)
        {
            float t = b.Times[at];
            F(to.Append("cb|").Whole(b.Id), t);
            int[] moved = b.Moved[at];
            for (int m = 0; m < moved.Length; m++)
            {
                int bone = moved[m];
                PathKey key = b.KeyAt(bone, t);
                to.Append('|').Whole(bone).Append('=').Fixed(key.R.X, 3).Append(':').Fixed(key.R.Y, 3).Append(':').Fixed(key.R.Z, 3).Append(':').Fixed(key.R.W, 3);
                if (!w.Seen[bone] || (w.Placed[bone] - key.P).sqrMagnitude > 0f)
                    to.Append(':').Fixed(key.P.x, 3).Append(':').Fixed(key.P.y, 3).Append(':').Fixed(key.P.z, 3);
                w.Seen[bone] = true;
                w.Placed[bone] = key.P;
            }
            to.End();
        }

        private bool Prompt(RunText to, PromptSet set, bool last, ref int idle)
        {
            if (_pictures < set.PictureLines.Count)
            {
                to.Append("qm|").Whole(_pictures).Append('|').Append(set.PictureLines[_pictures]).End();
                _pictures++;
                return true;
            }
            if (!_prompts.Next(set.Prompts.Count)) return false;
            int n = _prompts.At;
            PromptTrack q = set.Prompts[n];
            Item w = _prompts.Items[n];
            bool gone = q.Until < float.MaxValue;
            if (!w.Opened)
            {
                w.Opened = true;
                w.Size = q.Size;
                F(to.Append("q|").Whole(n), q.From).Append('|').Append(AttemptFormat.Clean(q.Action)).Append('|').Append(AttemptFormat.Clean(q.Icon))
                  .Append('|').Whole(q.Flags);
                F(F(F(V(to, q.P), q.Drop), q.Near), q.Far).Append('|').Short(q.Size, 6);
                V(to, q.Screen).End();
            }
            else if (q.Picture >= 0 && w.C == 0)
            {
                w.C = 1;
                V(R(V(to.Append("qi|").Whole(n).Append('|').Whole(q.Picture), q.PictureOff), q.PictureTurn), q.PictureSize).End();
            }
            else if (q.Way != null && w.A < q.Way.Count)
            {
                PathKey k = q.Way[w.A++];
                V(F(to.Append("qp|").Whole(n), k.T), k.P).End();
            }
            else if (w.B < (gone || last ? q.Holds.Count : q.Holds.Count - 1))   // the last one may still go on
            {
                PromptTrack.HoldKey h = q.Holds[w.B++];
                F(F(F(to.Append("qf|").Whole(n), h.From), h.To), h.V).End();
            }
            else if ((gone || last) && w.Size != q.Size)
            {
                w.Size = q.Size;
                to.Append("qz|").Whole(n).Append('|').Short(q.Size, 6).End();
            }
            else if (gone)
            {
                w.Done = true;
                F(to.Append("qe|").Whole(n), q.Until).End();
            }
            else { idle++; _prompts.At++; return true; }
            _prompts.Items[n] = w;
            return true;
        }

        private bool Bag(RunText to, BagTrack set, ref int idle)
        {
            if (_mats < set.Names.Count)
            {
                to.Append("gm|").Whole(_mats).Append('|').Append(set.Names[_mats]).End();
                _mats++;
                return true;
            }
            if (!_parts.Next(set.Parts.Count)) return false;
            BagPart p = set.Parts[_parts.At];
            Item w = _parts.Items[_parts.At];
            if (!w.Opened)
            {
                w.Opened = true;
                Hex(to.Append("gn|").Whole(p.Id).Append('|'), p.Path).Append('|').Append(p.Mesh).End();
            }
            else if (w.A < p.Looks.Count)
            {
                BagPart.Look l = p.Looks[w.A++];
                F(to.Append('g'), l.T).Append('|').Whole(p.Id).Append('|').Append(l.Mats).End();
            }
            else if (w.B < p.Poses.Count)
            {
                BagPart.Pose q = p.Poses[w.B++];
                V(R(V(F(to.Append("gp"), q.T).Append('|').Whole(p.Id), q.P), q.R), q.S).End();
            }
            else { idle++; _parts.At++; return true; }
            _parts.Items[_parts.At] = w;
            return true;
        }

        private bool Ui(RunText to, UiTrack set)
        {
            // A piece and a state before what speaks of them: they may have come in the middle of a pass.
            if (_told < set.Told.Count)
            {
                int card = set.Told[_told++];
                to.Append("uc|").Whole(card).Append('|').Append(UiState.Line(set.WhereOf(card))).End();
            }
            else if (_kinds < set.Kinds.Count) to.Append("ul|").Append(UiState.Line(set.Kinds[_kinds++])).End();
            else if (_pieces < set.Widgets.Count)
            {
                UiTrack.Widget w = set.Widgets[_pieces];
                Hex(to.Append("uw|").Whole(_pieces++).Append('|').Whole(w.Card).Append('|'), w.Path).End();
            }
            else if (_states < set.StateLines.Count)
            {
                to.Append("us|").Whole(_states).Append('|').Append(set.StateLines[_states]).End();
                _states++;
            }
            else if (_changes < set.Changes.Count)
            {
                UiTrack.Change c = set.Changes[_changes++];
                F(to.Append('u'), c.T).Append('|').Whole(c.Of).Append('|');
                if (c.State >= 0) to.Whole(c.State);
                to.End();
            }
            else if (_moves < set.Moves.Count)
            {
                UiTrack.Change c = set.Moves[_moves++];
                F(to.Append("up"), c.T).Append('|').Whole(c.Of).Append('|').Fixed(c.P.x, 4).Append('|').Fixed(c.P.y, 4).Append('|').Fixed(c.P.z, 3).End();
            }
            else return false;
            return true;
        }

        private bool Sign(RunText to, SignSet set, ref int idle)
        {
            if (!_signsSaid) { _signsSaid = true; to.Append("mv|1").End(); return true; }
            if (_looks < set.LookLines.Count)   // before an icon that has it
            {
                to.Append("ml|").Whole(_looks).Append('|').Append(set.LookLines[_looks]).End();
                _looks++;
                return true;
            }
            if (!_signs.Next(set.Signs.Count)) return false;
            int n = _signs.At;
            SignTrack s = set.Signs[n];
            Item w = _signs.Items[n];
            if (!w.Opened)
            {
                w.Opened = true;
                Cm(F(to.Append("mk|").Whole(n), s.From).Append('|').Whole(s.Look), s.P).End();
            }
            else if (s.Way != null && w.A < s.Way.Count)
            {
                PathKey k = s.Way[w.A++];
                Cm(F(to.Append("mp|").Whole(n), k.T), k.P).End();
            }
            else if (s.Until < float.MaxValue)
            {
                w.Done = true;
                F(to.Append("me|").Whole(n), s.Until).End();
            }
            else { idle++; _signs.At++; return true; }
            _signs.Items[n] = w;
            return true;
        }

        private static RunText Cm(RunText to, Vector3 v) { return to.Append('|').Fixed(v.x, 2).Append('|').Fixed(v.y, 2).Append('|').Fixed(v.z, 2); }

        // Three decimals, zeros too: a packed column of one shape is a third smaller than one without them.
        private static RunText F(RunText to, float v) { return to.Append('|').Fixed(v, 3); }
        private static RunText V(RunText to, Vector3 v) { return F(F(F(to, v.x), v.y), v.z); }
        private static RunText Tenths(RunText to, Vector3 v) { return to.Append('|').Fixed(v.x, 1).Append('|').Fixed(v.y, 1).Append('|').Fixed(v.z, 1); }
        private static RunText R(RunText to, Turn r) { return F(F(F(F(to, r.X), r.Y), r.Z), r.W); }

        private static RunText Hex(RunText to, ulong v)
        {
            int at = 60;
            while (at > 0 && (v >> at) == 0) at -= 4;
            for (; at >= 0; at -= 4) to.Append("0123456789abcdef"[(int)((v >> at) & 15)]);
            return to;
        }
    }
}
