using System;
using System.Collections.Generic;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Writes a run's lines (the format is described in Data/AttemptFormat),
    // all at once or a few at a time while the run is still being recorded
    // (T-1234): a cursor per list says how far it is written, and a pass
    // goes over the lists once, writing what each has that is new.
    //
    // This works because what is in an attempt's list stays as it is. What
    // does not is held back for the last pass: a building's logs (they come
    // some frames after it, and a blueprint's go once it is finished;
    // Game/BuildWatch) and the look an actor at its cap of looks keeps
    // replacing (ActorSet), an actor's last position key (a second long frame
    // gives it a new speed, ActorTrack), and the tracks of Whole below, whose
    // things end, move on and get a sound's or a bone's name later. A new list or field of a run must stay too, or be
    // held back, or be written in Header or Tail, which are made when the
    // run is over. (An actor's first look may come late: it then follows as
    // a change of look at the actor's first moment.)
    //
    // The order of the lines of different kinds means nothing to a reader,
    // but for a header line (anim, keys, xs, x) that stands before its own.
    // ------------------------------------------------------------------
    public sealed class AttemptLines
    {
        private struct Written
        {
            public bool Opened, LookOwed;
            public int Pos, Layers, Floats, Yaws, Marks, Looks;
            public float[] Size;    // the largest each float has been: angles are written coarser
            public int Keys { get { return Pos + Layers + Floats + Yaws + Marks + Looks; } }
        }

        private const int Sections = 13;
        /// What looking at an actor with nothing new counts for, in bytes: ten thousand of them are work too.
        private const int IdleCost = 2;
        private const float CoarseFrom = 20f;

        private readonly Attempt _a;
        private int _section;
        private int _samples, _states, _items, _events, _buildings, _looks;
        private bool _anim, _keysHead, _full;
        private int _layers, _floats, _yaws, _held, _keys, _slots;
        private int _shapes, _actor, _breaks, _whole;
        private Written[] _actors = new Written[0];

        public AttemptLines(Attempt attempt) { _a = attempt; }

        /// The position samples no pass has written yet.
        public int NewSamples { get { return _a.Samples.Count - _samples; } }

        /// Goes on with a pass for about `bytes`; true when the pass is through (the next call begins another).
        /// `last`: the run is over, nothing is held back.
        public bool Some(RunText to, int bytes, bool last)
        {
            int idle = 0;
            int until = to.Length + Math.Max(1, bytes);
            for (; _section < Sections; _section++)
                while (More(to, last, ref idle))
                    if (to.Length + idle * IdleCost >= until) return false;
            _section = 0;
            return true;
        }

        /// Everything there is, in one pass.
        public void All(RunText to) { Some(to, int.MaxValue / 2, true); }

        /// One line (or one actor's turn) of the section; false when it has nothing new.
        private bool More(RunText to, bool last, ref int idle)
        {
            AnimTrack an = _a.Anim != null && _a.Anim.HasPose ? _a.Anim : null;
            switch (_section)
            {
                case 0: return Sample(to);
                case 1: return State(to);
                case 2: return Items(to);
                case 3: return Event(to);
                case 4: return last && Building(to);
                case 5: return Look(to);
                case 6: return an != null && PlayerLayer(to, an);
                case 7: return an != null && PlayerFloats(to, an);
                case 8: return an != null && PlayerRest(to, an);
                case 9: return Input(to);
                case 10: return last && Whole(to, an);
                case 11: return _a.Actors != null && Actor(to, _a.Actors, last, ref idle);
                default: return _a.Actors != null && World(to, _a.Actors);
            }
        }

        // --- the run's own lines ------------------------------------------------

        private bool Sample(RunText to)
        {
            if (_samples >= _a.Samples.Count) return false;
            RunSample s = _a.Samples[_samples++];
            F(F(F(F(F(to.Append('s'), s.T), s.P.x), s.P.y), s.P.z), s.Speed).End();
            return true;
        }

        private bool State(RunText to)
        {
            if (_states >= _a.States.Count) return false;
            StateSample v = _a.States[_states++];
            F(to.Append('v'), v.T);
            if (v.Values != null) for (int c = 0; c < v.Values.Length; c++) F(to, v.Values[c]);
            to.End();
            return true;
        }

        /// Changes at the same time share a line.
        private bool Items(RunText to)
        {
            if (_items >= _a.Items.Count) return false;
            float t = _a.Items[_items].T;
            F(to.Append('i'), t);
            for (; _items < _a.Items.Count && _a.Items[_items].T == t; _items++)
                to.Append('|').Append(AttemptFormat.Clean(_a.Items[_items].Name)).Append(':').Whole(_a.Items[_items].Count);
            to.End();
            return true;
        }

        private bool Event(RunText to)
        {
            if (_events >= _a.Events.Count) return false;
            RunEvent e = _a.Events[_events++];
            F(to.Append('e'), e.T).Append('|').Append(AttemptFormat.Clean(e.Kind));
            V(to, e.P).Append('|').Append(AttemptFormat.Clean(e.Detail)).End();
            return true;
        }

        private bool Building(RunText to)
        {
            if (_buildings >= _a.Buildings.Count) return false;
            RunBuilding b = _a.Buildings[_buildings++];
            F(to.Append('b'), b.T).Append('|').Append(AttemptFormat.Clean(b.State)).Append('|').Append(AttemptFormat.Clean(b.Kind));
            V(V(V(V(to, b.P), b.Euler), b.Center), b.Size).End();
            if (b.Pieces != null)
            {
                StringBuilder sb = new StringBuilder();
                b.Pieces.Write(sb, "\n", AttemptFormat.Clean);
                to.Append(sb.ToString());
            }
            return true;
        }

        /// The tracks that write themselves, one a call, once the run is over.
        private bool Whole(RunText to, AnimTrack an)
        {
            if (an != null && !_anim) return false;   // their header line first: in the next pass
            StringBuilder sb = new StringBuilder();
            while (sb.Length == 0)
                switch (_whole++)
                {
                    case 0: if (an != null && an.Fx != null) an.Fx.Write(sb, "\n"); break;
                    case 1: if (an != null && an.Look != null) an.Look.Write(sb, "\n"); break;
                    case 2: if (_a.Screen != null) _a.Screen.Write(sb, "\n"); break;
                    case 3: if (_a.Props != null) _a.Props.Write(sb, '\n'); break;
                    case 4: if (_a.Sky != null) _a.Sky.Write(sb, '\n'); break;
                    case 5: if (_a.World != null) _a.World.Write(sb, '\n'); break;
                    case 6: if (_a.Parts != null) _a.Parts.Write(sb, '\n'); break;
                    case 7: if (_a.Sounds != null) _a.Sounds.Write(sb, '\n'); break;
                    case 8: if (_a.Bodies != null) _a.Bodies.Write(sb, '\n'); break;
                    case 9: if (_a.Prompts != null) _a.Prompts.Write(sb, '\n'); break;
                    case 10: if (_a.Menus != null) _a.Menus.Write(sb, '\n'); break;
                    case 11: if (_a.Bag != null) _a.Bag.Write(sb, '\n'); break;
                    case 12: if (an != null && an.Upgrades != null) an.Upgrades.Write(sb, "\n"); break;
                    default: _whole--; return false;
                }
            to.Append(sb.ToString());
            return true;
        }

        /// Two decimals: a hundredth of a degree / centimetre is plenty, and this is a line per position sample.
        private bool Look(RunText to)
        {
            if (_looks >= _a.Looks.Count) return false;
            LookSample l = _a.Looks[_looks++];
            F2(F2(F2(F(to.Append('l'), l.T), l.Yaw), l.Pitch), l.Eye).End();
            return true;
        }

        private bool PlayerLayer(RunText to, AnimTrack an)
        {
            if (!_anim)
            {
                _anim = true;
                to.Append("anim|").Whole(an.Layers);
                for (int i = 0; i < an.Floats.Length; i++) to.Append('|').Append(AttemptFormat.Clean(an.Floats[i]));
                to.End();
                return true;
            }
            if (_layers >= an.LayerKeys.Count) return false;
            AnimLayerKey k = an.LayerKeys[_layers++];
            LayerState(F(to.Append("ak"), k.T).Append('|').Whole(k.Layer).Append('|'), k.S);
            to.End();
            return true;
        }

        private bool PlayerFloats(RunText to, AnimTrack an)
        {
            if (_floats >= an.FloatKeys.Count) return false;
            float t = an.FloatKeys[_floats].T;
            F(to.Append("af"), t);
            for (; _floats < an.FloatKeys.Count && an.FloatKeys[_floats].T == t; _floats++)
            {
                AnimFloatKey k = an.FloatKeys[_floats];
                to.Append('|').Whole(k.Index).Append('=').Fixed(k.Value, 3).Append(':').Fixed(k.Rate, 3);
            }
            to.End();
            return true;
        }

        private bool PlayerRest(RunText to, AnimTrack an)
        {
            if (_yaws < an.YawKeys.Count)
            {
                AnimYawKey y = an.YawKeys[_yaws++];
                F(to.Append("ay"), y.T).Append('|').Fixed(y.Yaw, 1).Append('|').Fixed(y.Rate, 1).End();
                return true;
            }
            if (_held >= an.HeldChanges.Count) return false;
            AnimHeld h = an.HeldChanges[_held++];
            F(to.Append("ah"), h.T);
            for (int j = 0; j < h.Ids.Length; j++) to.Append('|').Whole(h.Ids[j]);
            to.End();
            return true;
        }

        private bool Input(RunText to)
        {
            KeyTrack keys = _a.Keys;
            if (keys != null && !_keysHead)
            {
                _keysHead = true;
                to.Append(KeyTrack.HeaderPrefix);
                for (int i = 0; i < keys.Names.Length; i++) to.Append('|').Append(KeyTrack.Clean(keys.Names[i]));
                to.End();
                return true;
            }
            if (keys != null && _keys < keys.Changes.Count)
            {
                float t = keys.Changes[_keys].T;
                to.Append(KeyTrack.ChangePrefix).Append('|').Short(t, 4);
                for (; _keys < keys.Changes.Count && keys.Changes[_keys].T == t; _keys++)
                    to.Append('|').Whole(keys.Changes[_keys].Index).Append('=').Append(keys.Changes[_keys].Down ? '1' : '0');
                to.End();
                return true;
            }
            if (_a.QuickSlots == null || _slots >= _a.QuickSlots.Samples.Count) return false;
            QuickSlotSample q = _a.QuickSlots.Samples[_slots++];
            to.Append(QuickSlotTrack.Prefix).Append('|').Short(q.T, 3).Append('|').Whole(q.S1).Append('|').Whole(q.S2)
              .Append('|').Whole(q.S3).Append('|').Whole(q.S4).End();
            return true;
        }

        // --- everyone else (Data/ActorTrack) --------------------------------------

        private bool Actor(RunText to, ActorSet set, bool last, ref int idle)
        {
            if (_shapes < set.Shapes.Count)
            {
                ActorShape sh = set.Shapes[_shapes];
                to.Append("xs|").Whole(_shapes++).Append('|').Whole(sh.Layers);
                for (int f = 0; f < sh.Floats.Length; f++) to.Append('|').Append(AttemptFormat.Clean(sh.Floats[f]));
                to.End();
                return true;
            }
            if (_actor >= set.Actors.Count) { _actor = 0; return false; }
            if (_actor >= _actors.Length) Array.Resize(ref _actors, Math.Max(set.Actors.Count, _actors.Length * 2));
            int slot = _actor;
            ActorTrack a = set.Actors[slot];
            Written w = _actors[slot];
            int waits = !last && w.Pos == a.Pos.Count - 1 ? 1 : 0;   // its last position key
            if (w.Opened && w.Keys + waits >= a.KeyCount && !(w.LookOwed && a.Look.Length > 0)) { idle++; _actor++; return true; }

            if (!w.Opened)
            {
                w.Opened = true;
                w.LookOwed = a.Look.Length == 0;
                w.Size = new float[a.Anim.Floats.Length];
                F(to.Append("x|").Whole(a.Id), a.From).Append('|').Append(AttemptFormat.Clean(a.Kind)).Append('|').Whole(a.Shape)
                  .Append('|').Append(AttemptFormat.Clean(a.Look)).End();
            }
            else if (w.LookOwed && a.Look.Length > 0)
            {
                w.LookOwed = false;
                Of(to, "xl|", a, a.From).Append('|').Append(AttemptFormat.Clean(a.Look)).End();
            }
            else if (w.Pos < (last ? a.Pos.Count : a.Pos.Count - 1))
            {
                ActorPosKey p = a.Pos[w.Pos++];
                F(F(F(Of(to, "xp|", a, p.T), p.P.x), p.P.y), p.P.z);
                F2(F2(F2(to, p.V.x), p.V.y), p.V.z).End();
            }
            else if (w.Layers < a.Anim.LayerKeys.Count)
            {
                AnimLayerKey k = a.Anim.LayerKeys[w.Layers++];
                LayerState(Of(to, "xk|", a, k.T).Append('|').Whole(k.Layer).Append('|'), k.S);
                to.End();
            }
            else if (w.Floats < a.Anim.FloatKeys.Count)
            {
                List<AnimFloatKey> keys = a.Anim.FloatKeys;
                float t = keys[w.Floats].T;
                Of(to, "xf|", a, t);
                for (; w.Floats < keys.Count && keys[w.Floats].T == t; w.Floats++) MixKey(to, keys[w.Floats], w.Size);
                to.End();
            }
            else if (w.Yaws < a.Anim.YawKeys.Count)
            {
                AnimYawKey y = a.Anim.YawKeys[w.Yaws++];
                Of(to, "xy|", a, y.T).Append('|').Fixed(y.Yaw, 1).Append('|').Fixed(y.Rate, 1).End();
            }
            else if (w.Marks < a.Marks.Count)
            {
                ActorMark m = a.Marks[w.Marks++];
                Of(to, "xe|", a, m.T).Append('|').Append(m.What);
                if (m.What == ActorMark.Health || m.What == ActorMark.Speed) to.Append('|').Whole(m.Value);
                to.End();
            }
            else if (w.Looks < (last ? a.Looks.Count : Math.Min(a.Looks.Count, set.LookLimit - 1)))
            {
                ActorLook l = a.Looks[w.Looks++];
                Of(to, "xl|", a, l.T).Append('|').Append(AttemptFormat.Clean(l.Look)).End();
            }
            else _actor++;
            _actors[slot] = w;
            return true;
        }

        private bool World(RunText to, ActorSet set)
        {
            if (!_full && set.FullAt >= 0f)
            {
                _full = true;
                F(to.Append("xfull"), set.FullAt).End();
                return true;
            }
            if (_breaks >= set.Breaks.Count) return false;
            WorldBreak b = set.Breaks[_breaks++];
            V(F(to.Append('w'), b.T).Append('|').Append(AttemptFormat.Clean(b.Kind)), b.P).Append('|').Whole(b.Index).Append('|');
            if (b.By == WorldBreak.ByPlayer) to.Append('p');
            else if (b.By == WorldBreak.ByUnknown) to.Append('-');
            else to.Whole(b.By);
            to.End();
            return true;
        }

        private static RunText Of(RunText to, string kind, ActorTrack a, float t) { return F(to.Append(kind).Whole(a.Id), t); }

        /// A key of an enemy's movement mix, the one thing of a run that is rounded (the author, 2026-12-22):
        /// two decimals, one once the float has been past CoarseFrom (an angle), where the player's own arms keep
        /// three. At most 0.7 % of a float's size off, a third of FloatTol, and a packed fight is an eighth smaller.
        private static void MixKey(RunText to, AnimFloatKey k, float[] size)
        {
            bool known = k.Index >= 0 && k.Index < size.Length;
            if (known) size[k.Index] = Math.Max(size[k.Index], Math.Abs(k.Value));
            int decimals = known && size[k.Index] > CoarseFrom ? 1 : 2;
            to.Append('|').Whole(k.Index).Append('=').Fixed(k.Value, decimals).Append(':').Fixed(k.Rate, decimals);
        }

        /// A layer's state: "-" = off, else hash, time, rate, weight, weight rate and, in a crossfade,
        /// the next state's five (AttemptFormat.ParseLayerState reads it).
        private static void LayerState(RunText to, AnimLayerState st)
        {
            if (st.Hash == 0) { to.Append('-'); return; }
            F(F(F(to.Whole(st.Hash), st.Time).Append('|').Fixed(st.Rate, 4), st.Weight), st.WeightRate);
            if (st.Next != 0)
                F(F(F(to.Append('|').Whole(st.Next), st.NextTime).Append('|').Fixed(st.NextRate, 4), st.P), st.PRate);
        }

        private static RunText F(RunText to, float v) { return to.Append('|').Fixed(v, 3); }
        private static RunText F2(RunText to, float v) { return to.Append('|').Fixed(v, 2); }
        private static RunText V(RunText to, UnityEngine.Vector3 v) { return F(F(F(to, v.x), v.y), v.z); }
    }
}
