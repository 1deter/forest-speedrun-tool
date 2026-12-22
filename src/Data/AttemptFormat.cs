using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // One attempt's .run text <-> an Attempt. Pure (was inside AttemptStore
    // until v0.24.146): the format is shared - a .foseg carries .run files
    // verbatim, and the website will read them - so write and parse are
    // tested together.
    //
    //   anchor|<label>
    //   recorded|<utc iso>
    //   duration|<seconds>
    //   route|<fingerprint>                 which version of the route
    //   splits|<t1>|<t2>|...                each checkpoint's time (v0.24.146)
    //   loads|<n>|<seconds>|<s1>|<s2>|...   load-removed time: the loads the
    //                                       timer counted, their seconds, and
    //                                       their seconds before each
    //                                       checkpoint (Data/LoadTimes; none
    //                                       listed = none before any).
    //                                       No line = an attempt from before
    //                                       loads were tracked (no loads).
    //   runner|<id>|<name>                  who ran it (v0.24.146; older
    //                                       ones get it on export / upload)
    //   plane|<x>|<y>|<z>|<yaw>             the save's plane crash site (v0.24.163)
    //   flags|<flag>|...                    labels on the run; today only
    //                                       "ModAPI Detected" (T-0295), the
    //                                       board marks the run. No line = none.
    //   channels|Health|Stamina|Energy|...
    //   s|<t>|<x>|<y>|<z>|<speed>          position, 30 Hz
    //   v|<t>|<v0>|<v1>|...                state,    5 Hz
    //   i|<t>|<item>:<count>|...           item counts that changed (v0.24.161)
    //   marks|<timer ms>:<n>:<name>|...     run marks (T-0644, Data/RunMarks): each named game
    //                                       event of an official run, the n-th time, with
    //                                       the timer at its frame. No line = none.
    //   e|<t>|<kind>|<x>|<y>|<z>|<detail>  what the runner did (replays;
    //                                       kinds from Data/RunAudit)
    //   b|<t>|<state>|<kind>|<x>|<y>|<z>|<rx>|<ry>|<rz>|<cx>|<cy>|<cz>|<sx>|<sy>|<sz>
    //                                       a structure placed / built: its
    //                                       place, rotation and local box
    //   l|<t>|<yaw>|<pitch>|<eye>          where the runner looked, 30 Hz
    //                                       (the replay camera; eye = the
    //                                       camera's height above s's point)
    //   sx|<t>|<flags>|<blood>|<frost>|<water>|<roll>|<x>|<y>|<z>   the runner's screen: blood,
    //                                       frost, grey, under water, the camera's shake (T-1185,
    //                                       Data/ScreenFxTrack), when something changes
    //   anim|<layers>|<float name>|...      the arms (T-0387; Data/AnimTrack): header
    //   ak|<t>|<layer>|<hash>|<time>|<rate>|<weight>|<wrate>[|<next>|<ntime>|<nrate>|<p>|<prate>]
    //                                       a layer's state from t on (changes only:
    //                                       the playback advances it by the rates);
    //                                       next.. = a crossfade; "ak|<t>|<layer>|-" = off
    //   af|<t>|<index>=<value>:<rate>|...   float parameters from t on
    //   ay|<t>|<yaw>|<rate>                 the body's yaw from t on
    //   ah|<t>|<id>|<id>|...                the equipment slot ids when they changed
    //   hp|<index>|<item id>/<path>         a part of a held thing (T-1183, Data/HeldFxTrack)
    //   hs|<t>|<index>=<state>[:<level>]|... its switches from t on: on, drawn, lit, burning
    //   la / lp / lk / ls                   how the runner looked: clothes, armour, blood
    //                                       (T-1184, Data/BodyLookTrack holds the lines)
    //   keys|<end>|<end>|...                the game's action ends (T-0344, Data/InputTracks):
    //   kc|<t>|<i>=<0|1>|...                the ends that went down (1) / up (0) at t
    //   qs|<t>|<id1>|<id2>|<id3>|<id4>      the backpack's 1-4 hotkey items when they changed
    //   xs / x / xp / xk / xf / xy / xe / xl / xfull   everyone but the player (T-1074; Data/ActorTrack
    //                                       holds the lines): the cannibals near the runner and
    //                                       the boss, as changes. None = none recorded.
    //   w|<t>|<kind>|<x>|<y>|<z>|<index>|<by>   a breakable broke (a cave panel)
    //   o / op / oe / ob                   what was thrown and what blew up (T-1190; Data/PropTrack
    //                                       holds the lines). None = none recorded.
    //   yn / y / yp / ye                   the sounds near the runner (T-1196; Data/SoundTrack
    //                                       holds the lines). None = none recorded.
    //   c / cn / cb / cl / cd / ce         the bodies near the runner (T-1191; Data/BodyTrack
    //                                       holds the lines). None = none recorded.
    //   wp / wk / we                       doors, lifts, what broke: the parts that moved (T-1211; Data/PartSet).
    //   wc / ww                            the clock, weather and wind (T-1212; Data/SkyTrack).
    //   wm|<kind>|<name>|<state>|<t>|<x>|<y>|<z>   what the runner changed in the world: a
    //                                       pickup taken, a bush cut, a tree chopped (T-1210;
    //                                       Data/WorldSet). None = none recorded.
    //   perf|1|<ms> ...                    the run's performance summary (T-0953; Data/PerfSummary
    //                                       holds the lines: perf, perf.sys, perf.set, perf.area,
    //                                       perf.split, perf.hist, perf.hitch, perf.lost, perf.load,
    //                                       perf.gc). Last in the file; none = none taken.
    //
    // Older readers skip lines they do not know, so e / b / l lines never
    // break an older plugin or the site.
    //
    // Numbers use InvariantCulture: a comma-decimal machine would otherwise
    // silently reject them.
    // ------------------------------------------------------------------
    public static class AttemptFormat
    {
        private const char NL = (char)10;

        /// The one flag a .run carries today (the same words as the run mode report's).
        public const string ModApiFlag = "ModAPI Detected";

        /// T-0308: other mods; the same prefix as Data/ExternalMods (this file
        /// is linked alone by the site).
        public const string ModsFlagPrefix = "Mods Detected: ";

        /// The file name an attempt is saved under (Data/AttemptStore):
        /// "20261019_140312_83.457.run" - its UTC start and its length.
        public static string FileName(Attempt attempt)
        {
            return attempt.RecordedUtc.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + "_" +
                   attempt.Duration.ToString("F3", CultureInfo.InvariantCulture) + ".run";
        }

        /// The start (UTC) and length read back from a FileName (a path's
        /// folders are ignored): a list shows them without parsing the file
        /// (T-0344). False for any other name.
        public static bool TryParseFileName(string name, out DateTime utc, out float duration)
        {
            utc = default(DateTime);
            duration = 0f;
            if (string.IsNullOrEmpty(name)) return false;
            int slash = Math.Max(name.LastIndexOf('/'), name.LastIndexOf('\\'));
            if (slash >= 0) name = name.Substring(slash + 1);
            if (!name.EndsWith(".run", StringComparison.OrdinalIgnoreCase) || name.Length < 21 || name[15] != '_') return false;
            if (!DateTime.TryParseExact(name.Substring(0, 15), "yyyyMMdd_HHmmss", CultureInfo.InvariantCulture,
                                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out utc)) return false;
            return float.TryParse(name.Substring(16, name.Length - 20), NumberStyles.Float, CultureInfo.InvariantCulture, out duration);
        }

        public static string Write(Attempt attempt)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("anchor|").Append(attempt.AnchorLabel).Append(NL);
            sb.Append("recorded|").Append(attempt.RecordedUtc.ToString("o")).Append(NL);
            sb.Append("duration|").Append(F(attempt.Duration)).Append(NL);

            // Which version of the route this was run on. Without it,
            // moving a start zone would leave old times silently
            // competing with new ones under the same segment id.
            if (!string.IsNullOrEmpty(attempt.Route))
                sb.Append("route|").Append(attempt.Route).Append(NL);

            if (attempt.Splits != null && attempt.Splits.Length > 0)
            {
                sb.Append("splits");
                for (int i = 0; i < attempt.Splits.Length; i++) sb.Append('|').Append(F(attempt.Splits[i]));
                sb.Append(NL);
            }

            // Load-removed time: written for every attempt that tracked
            // loads, none included, so "no loads" reads apart from "older".
            if (attempt.HasLoads)
            {
                sb.Append("loads|").Append(Math.Max(0, attempt.Loads).ToString(CultureInfo.InvariantCulture))
                  .Append('|').Append(F(attempt.LoadTime));
                if (attempt.Loads > 0 && attempt.SplitLoads != null)
                    for (int i = 0; i < attempt.SplitLoads.Length; i++) sb.Append('|').Append(F(attempt.SplitLoads[i]));
                sb.Append(NL);
            }

            if (!string.IsNullOrEmpty(attempt.RunnerId))
                sb.Append("runner|").Append(Clean(attempt.RunnerId)).Append('|').Append(Clean(attempt.RunnerName)).Append(NL);

            bool mods = !string.IsNullOrEmpty(attempt.Mods);
            if (attempt.ModApi || mods)
            {
                sb.Append("flags");
                if (attempt.ModApi) sb.Append('|').Append(ModApiFlag);
                if (mods) sb.Append('|').Append(ModsFlagPrefix).Append(Clean(attempt.Mods));
                sb.Append(NL);
            }

            if (attempt.HasPlane)
                sb.Append("plane|").Append(F(attempt.Plane.x)).Append('|').Append(F(attempt.Plane.y)).Append('|')
                  .Append(F(attempt.Plane.z)).Append('|').Append(F(attempt.PlaneYaw)).Append(NL);

            if (attempt.Channels != null && attempt.Channels.Length > 0)
            {
                sb.Append("channels");
                for (int i = 0; i < attempt.Channels.Length; i++)
                    sb.Append('|').Append(attempt.Channels[i]);
                sb.Append(NL);
            }

            for (int i = 0; i < attempt.Samples.Count; i++)
            {
                RunSample s = attempt.Samples[i];
                sb.Append("s|").Append(F(s.T)).Append('|')
                  .Append(F(s.P.x)).Append('|').Append(F(s.P.y)).Append('|').Append(F(s.P.z))
                  .Append('|').Append(F(s.Speed)).Append(NL);
            }

            for (int i = 0; i < attempt.States.Count; i++)
            {
                StateSample v = attempt.States[i];
                sb.Append("v|").Append(F(v.T));
                if (v.Values != null)
                    for (int c = 0; c < v.Values.Length; c++)
                        sb.Append('|').Append(F(v.Values[c]));
                sb.Append(NL);
            }

            // Changes at the same time share a line.
            for (int i = 0; i < attempt.Items.Count; )
            {
                float t = attempt.Items[i].T;
                sb.Append("i|").Append(F(t));
                for (; i < attempt.Items.Count && attempt.Items[i].T == t; i++)
                    sb.Append('|').Append(Clean(attempt.Items[i].Name)).Append(':')
                      .Append(attempt.Items[i].Count.ToString(CultureInfo.InvariantCulture));
                sb.Append(NL);
            }

            if (attempt.Marks.Count > 0)
            {
                sb.Append("marks");
                for (int i = 0; i < attempt.Marks.Count; i++)
                    sb.Append('|').Append(attempt.Marks[i].TimerMs.ToString(CultureInfo.InvariantCulture)).Append(':')
                      .Append(attempt.Marks[i].N.ToString(CultureInfo.InvariantCulture)).Append(':').Append(Clean(attempt.Marks[i].Name));
                sb.Append(NL);
            }

            for (int i = 0; i < attempt.Events.Count; i++)
            {
                RunEvent e = attempt.Events[i];
                sb.Append("e|").Append(F(e.T)).Append('|').Append(Clean(e.Kind)).Append('|')
                  .Append(F(e.P.x)).Append('|').Append(F(e.P.y)).Append('|').Append(F(e.P.z)).Append('|')
                  .Append(Clean(e.Detail)).Append(NL);
            }

            for (int i = 0; i < attempt.Buildings.Count; i++)
            {
                RunBuilding b = attempt.Buildings[i];
                sb.Append("b|").Append(F(b.T)).Append('|').Append(Clean(b.State)).Append('|').Append(Clean(b.Kind));
                V(sb, b.P); V(sb, b.Euler); V(sb, b.Center); V(sb, b.Size);
                sb.Append(NL);
                if (b.Pieces != null) b.Pieces.Write(sb, NL.ToString(), Clean);
            }

            // Two decimals: a hundredth of a degree / centimetre is plenty,
            // and this is a line per position sample.
            for (int i = 0; i < attempt.Looks.Count; i++)
            {
                LookSample l = attempt.Looks[i];
                sb.Append("l|").Append(F(l.T)).Append('|').Append(F2(l.Yaw)).Append('|')
                  .Append(F2(l.Pitch)).Append('|').Append(F2(l.Eye)).Append(NL);
            }

            if (attempt.Screen != null) attempt.Screen.Write(sb, NL.ToString());

            AnimTrack an = attempt.Anim;
            if (an != null && an.HasPose)
            {
                sb.Append("anim|").Append(an.Layers.ToString(CultureInfo.InvariantCulture));
                for (int i = 0; i < an.Floats.Length; i++) sb.Append('|').Append(Clean(an.Floats[i]));
                sb.Append(NL);
                for (int i = 0; i < an.LayerKeys.Count; i++)
                {
                    AnimLayerKey k = an.LayerKeys[i];
                    AnimLayerState st = k.S;
                    sb.Append("ak|").Append(F(k.T)).Append('|').Append(k.Layer.ToString(CultureInfo.InvariantCulture)).Append('|');
                    AppendLayerState(sb, st);
                    sb.Append(NL);
                }
                for (int i = 0; i < an.FloatKeys.Count; )
                {
                    float t = an.FloatKeys[i].T;
                    sb.Append("af|").Append(F(t));
                    for (; i < an.FloatKeys.Count && an.FloatKeys[i].T == t; i++) AppendFloatKey(sb, an.FloatKeys[i]);
                    sb.Append(NL);
                }
                for (int i = 0; i < an.YawKeys.Count; i++)
                    sb.Append("ay|").Append(F(an.YawKeys[i].T)).Append('|').Append(F1(an.YawKeys[i].Yaw))
                      .Append('|').Append(F1(an.YawKeys[i].Rate)).Append(NL);
                for (int i = 0; i < an.HeldChanges.Count; i++)
                {
                    sb.Append("ah|").Append(F(an.HeldChanges[i].T));
                    for (int j = 0; j < an.HeldChanges[i].Ids.Length; j++)
                        sb.Append('|').Append(an.HeldChanges[i].Ids[j].ToString(CultureInfo.InvariantCulture));
                    sb.Append(NL);
                }
                if (an.Fx != null) an.Fx.Write(sb, NL.ToString());
                if (an.Look != null) an.Look.Write(sb, NL.ToString());
            }

            if (attempt.Keys != null) attempt.Keys.Write(sb, NL);
            if (attempt.QuickSlots != null) attempt.QuickSlots.Write(sb, NL);
            if (attempt.Actors != null && !attempt.Actors.Empty) attempt.Actors.Write(sb, NL);
            if (attempt.Props != null && !attempt.Props.Empty) attempt.Props.Write(sb, NL);
            if (attempt.Sky != null && !attempt.Sky.Empty) attempt.Sky.Write(sb, NL);
            if (attempt.World != null && !attempt.World.Empty) attempt.World.Write(sb, NL);
            if (attempt.Parts != null && !attempt.Parts.Empty) attempt.Parts.Write(sb, NL);
            if (attempt.Sounds != null && !attempt.Sounds.Empty) attempt.Sounds.Write(sb, NL);
            if (attempt.Bodies != null && !attempt.Bodies.Empty) attempt.Bodies.Write(sb, NL);
            if (attempt.Prompts != null && !attempt.Prompts.Empty) attempt.Prompts.Write(sb, NL);
            if (attempt.Menus != null && !attempt.Menus.Empty) attempt.Menus.Write(sb, NL);
            if (attempt.Perf != null) sb.Append(attempt.Perf.Write().Replace("\n", NL.ToString()));

            return sb.ToString();
        }

        /// A layer's state as the fields after `ak|<t>|<layer>|` (the
        /// actors' `xk` lines carry the same): "-" = off, else hash, time,
        /// rate, weight, weight rate and, in a crossfade, the next state's five.
        internal static void AppendLayerState(StringBuilder sb, AnimLayerState st)
        {
            if (st.Hash == 0) { sb.Append('-'); return; }
            sb.Append(st.Hash.ToString(CultureInfo.InvariantCulture)).Append('|').Append(F(st.Time)).Append('|')
              .Append(F4(st.Rate)).Append('|').Append(F(st.Weight)).Append('|').Append(F(st.WeightRate));
            if (st.Next != 0)
                sb.Append('|').Append(st.Next.ToString(CultureInfo.InvariantCulture)).Append('|').Append(F(st.NextTime))
                  .Append('|').Append(F4(st.NextRate)).Append('|').Append(F(st.P)).Append('|').Append(F(st.PRate));
        }

        /// One float key as `|<index>=<value>:<rate>`.
        internal static void AppendFloatKey(StringBuilder sb, AnimFloatKey k)
        {
            sb.Append('|').Append(k.Index.ToString(CultureInfo.InvariantCulture))
              .Append('=').Append(F(k.Value)).Append(':').Append(F(k.Rate));
        }

        /// The layer state whose fields start at p[at] (AppendLayerState's).
        /// Off ("-") or too few fields = the off state.
        internal static AnimLayerState ParseLayerState(string[] p, int at)
        {
            AnimLayerState s = new AnimLayerState();
            int h;
            if (p.Length < at + 5 || p[at] == "-" || !int.TryParse(p[at], NumberStyles.Integer, CultureInfo.InvariantCulture, out h)) return s;
            s.Hash = h;
            s.Time = P(p[at + 1]); s.Rate = P(p[at + 2]); s.Weight = P(p[at + 3]); s.WeightRate = P(p[at + 4]);
            int nx;
            if (p.Length >= at + 10 && int.TryParse(p[at + 5], NumberStyles.Integer, CultureInfo.InvariantCulture, out nx))
            {
                s.Next = nx;
                s.NextTime = P(p[at + 6]); s.NextRate = P(p[at + 7]); s.P = P(p[at + 8]); s.PRate = P(p[at + 9]);
            }
            return s;
        }

        /// The float keys from p[from] on (AppendFloatKey's), all at time t.
        internal static void ParseFloatKeys(string[] p, int from, float t, AnimTrack into)
        {
            for (int c = from; c < p.Length; c++)
            {
                int eq = p[c].IndexOf('=');
                int idx;
                if (eq <= 0 || !int.TryParse(p[c].Substring(0, eq), NumberStyles.Integer, CultureInfo.InvariantCulture, out idx)) continue;
                if (idx < 0 || idx >= into.Floats.Length) continue;
                string v = p[c].Substring(eq + 1);
                int colon = v.IndexOf(':');
                AnimFloatKey fk;
                fk.T = t; fk.Index = idx;
                fk.Value = P(colon < 0 ? v : v.Substring(0, colon));
                fk.Rate = colon < 0 ? 0f : P(v.Substring(colon + 1));
                into.AddFloatKey(fk);
            }
        }

        private static void V(StringBuilder sb, Vector3 v)
        {
            sb.Append('|').Append(F(v.x)).Append('|').Append(F(v.y)).Append('|').Append(F(v.z));
        }

        /// Null when the text has no position samples (not an attempt).
        public static Attempt Parse(string[] lines)
        {
            Attempt a = new Attempt();
            List<string> perf = null;
            for (int i = 0; i < lines.Length; i++) ParseLine(a, lines[i], ref perf);
            return Finish(a, perf);
        }

        /// After the last line: null when there was no position sample.
        internal static Attempt Finish(Attempt a, List<string> perf)
        {
            if (a.Samples.Count == 0) return null;
            if (perf != null) a.Perf = PerfSummary.Parse(perf);
            a.Completed = true;
            return a;
        }

        /// One line of any kind into the run. Data/AttemptReader reads the number lines without a string.
        internal static void ParseLine(Attempt a, string line, ref List<string> perf)
        {
            line = line.Trim();
            if (line.Length == 0 || line[0] == '#') return;
            if (PerfSummary.IsPerfLine(line))
            {
                if (perf == null) perf = new List<string>();
                perf.Add(line);
                return;
            }

            string[] p = line.Split('|');

            if (p[0] == "anchor" && p.Length > 1) a.AnchorLabel = p[1];
            else if (p[0] == "recorded" && p.Length > 1)
            {
                DateTime dt;
                if (DateTime.TryParse(p[1], CultureInfo.InvariantCulture,
                                      DateTimeStyles.RoundtripKind, out dt))
                    a.RecordedUtc = dt;
            }
            else if (p[0] == "duration" && p.Length > 1) a.Duration = P(p[1]);
            else if (p[0] == "route" && p.Length > 1) a.Route = p[1];
            else if (p[0] == "splits")
            {
                float[] splits = new float[p.Length - 1];
                for (int c = 1; c < p.Length; c++) splits[c - 1] = P(p[c]);
                a.Splits = splits;
            }
            else if (p[0] == "loads" && p.Length >= 3)
            {
                int n;
                if (int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n >= 0)
                {
                    a.HasLoads = true;
                    a.Loads = n;
                    a.LoadTime = Math.Max(0f, P(p[2]));
                    float[] at = new float[p.Length - 3];
                    for (int c = 3; c < p.Length; c++) at[c - 3] = Math.Max(0f, P(p[c]));
                    a.SplitLoads = at;
                }
            }
            else if (p[0] == "runner" && p.Length > 1)
            {
                a.RunnerId = p[1];
                a.RunnerName = p.Length > 2 ? p[2] : "";
            }
            else if (p[0] == "flags")
            {
                for (int c = 1; c < p.Length; c++)
                {
                    if (p[c] == ModApiFlag) a.ModApi = true;
                    else if (p[c].StartsWith(ModsFlagPrefix, StringComparison.Ordinal)) a.Mods = p[c].Substring(ModsFlagPrefix.Length);
                }
            }
            else if (p[0] == "plane" && p.Length >= 5)
            {
                a.HasPlane = true;
                a.Plane = new Vector3(P(p[1]), P(p[2]), P(p[3]));
                a.PlaneYaw = P(p[4]);
            }
            else if (p[0] == "channels" && p.Length > 1)
            {
                string[] names = new string[p.Length - 1];
                for (int c = 1; c < p.Length; c++) names[c - 1] = p[c];
                a.Channels = names;
            }
            else if (p[0] == "v" && p.Length >= 2)
            {
                StateSample v;
                v.T = P(p[1]);
                v.Values = new float[p.Length - 2];
                for (int c = 2; c < p.Length; c++) v.Values[c - 2] = P(p[c]);
                a.States.Add(v);
            }
            else if (p[0] == "i" && p.Length >= 3)
            {
                float t = P(p[1]);
                for (int c = 2; c < p.Length; c++)
                {
                    // The last colon: the count never has one, a name might.
                    int at = p[c].LastIndexOf(':');
                    int n;
                    if (at <= 0 || !int.TryParse(p[c].Substring(at + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) continue;
                    ItemChange ic;
                    ic.T = t;
                    ic.Name = p[c].Substring(0, at);
                    ic.Count = n;
                    a.Items.Add(ic);
                }
            }
            else if (p[0] == "marks")
            {
                for (int c = 1; c < p.Length; c++)
                {
                    string[] f = p[c].Split(new[] { ':' }, 3);
                    long t; int n;
                    if (f.Length != 3 || f[2].Length == 0 ||
                        !long.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out t) || t < 0 ||
                        !int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1) continue;
                    RunMark m;
                    m.RealMs = -1; m.TimerMs = t; m.Name = f[2]; m.N = n;
                    a.Marks.Add(m);
                }
            }
            else if (p[0] == "e" && p.Length >= 6)
            {
                RunEvent e;
                e.T = P(p[1]);
                e.Kind = p[2];
                e.P = new Vector3(P(p[3]), P(p[4]), P(p[5]));
                e.Detail = p.Length > 6 ? p[6] : "";
                if (e.Kind.Length > 0) a.Events.Add(e);
            }
            else if (p[0] == "b" && p.Length >= 16)
            {
                RunBuilding b;
                b.T = P(p[1]);
                b.State = p[2];
                b.Kind = p[3];
                b.P = new Vector3(P(p[4]), P(p[5]), P(p[6]));
                b.Euler = new Vector3(P(p[7]), P(p[8]), P(p[9]));
                b.Center = new Vector3(P(p[10]), P(p[11]), P(p[12]));
                b.Size = new Vector3(P(p[13]), P(p[14]), P(p[15]));
                b.Pieces = null;
                a.Buildings.Add(b);
            }
            else if (p[0] == "bp" && a.Buildings.Count > 0)
            {
                // The pieces of the building just read.
                RunBuilding b = a.Buildings[a.Buildings.Count - 1];
                if (b.Pieces == null) { b.Pieces = new BuildingPieces(); a.Buildings[a.Buildings.Count - 1] = b; }
                b.Pieces.Read(p);
            }
            else if (p[0] == "l" && p.Length >= 5)
            {
                LookSample l;
                l.T = P(p[1]);
                l.Yaw = P(p[2]);
                l.Pitch = P(p[3]);
                l.Eye = P(p[4]);
                a.Looks.Add(l);
            }
            else if (p[0] == "anim" && p.Length >= 2)
            {
                int layers;
                if (int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out layers) && layers > 0 && layers < 64)
                {
                    string[] names = new string[p.Length - 2];
                    for (int c = 2; c < p.Length; c++) names[c - 2] = p[c];
                    a.Anim = new AnimTrack(layers, names);
                }
            }
            else if (p[0] == "ak" && p.Length >= 4 && a.Anim != null)
            {
                int layer;
                if (int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out layer) && layer >= 0 && layer < a.Anim.Layers)
                {
                    AnimLayerKey k = new AnimLayerKey();
                    k.T = P(p[1]);
                    k.Layer = layer;
                    k.S = ParseLayerState(p, 3);
                    a.Anim.AddLayerKey(k);
                }
            }
            else if (p[0] == "af" && p.Length >= 3 && a.Anim != null)
            {
                ParseFloatKeys(p, 2, P(p[1]), a.Anim);
            }
            else if (p[0] == "ay" && p.Length >= 3 && a.Anim != null)
            {
                AnimYawKey y;
                y.T = P(p[1]); y.Yaw = P(p[2]); y.Rate = p.Length > 3 ? P(p[3]) : 0f;
                a.Anim.AddYawKey(y);
            }
            else if (p[0] == "ah" && p.Length >= 2 && a.Anim != null)
            {
                int[] ids = new int[p.Length - 2];
                for (int c = 2; c < p.Length; c++)
                {
                    int id;
                    int.TryParse(p[c], NumberStyles.Integer, CultureInfo.InvariantCulture, out id);
                    ids[c - 2] = id;
                }
                a.Anim.AddHeld(P(p[1]), ids);
            }
            else if (HeldFxTrack.IsLine(p[0]) && a.Anim != null)
            {
                if (a.Anim.Fx == null) a.Anim.Fx = new HeldFxTrack();
                a.Anim.Fx.Read(p);
            }
            else if (p[0] == KeyTrack.HeaderPrefix) a.Keys = KeyTrack.FromHeader(p);
            else if (p[0] == KeyTrack.ChangePrefix && a.Keys != null) a.Keys.ParseChange(p);
            else if (p[0] == QuickSlotTrack.Prefix)
            {
                if (a.QuickSlots == null) a.QuickSlots = new QuickSlotTrack();
                a.QuickSlots.Parse(p);
            }
            else if (ActorSet.IsLine(p[0]))
            {
                if (a.Actors == null) a.Actors = new ActorSet();
                a.Actors.Parse(p);
            }
            else if (PropSet.IsLine(p[0]))
            {
                if (a.Props == null) a.Props = new PropSet();
                a.Props.Parse(p);
            }
            else if (SkyTrack.IsLine(p[0]))
            {
                if (a.Sky == null) a.Sky = new SkyTrack();
                a.Sky.Parse(p);
            }
            else if (SoundSet.IsLine(p[0]))
            {
                if (a.Sounds == null) a.Sounds = new SoundSet();
                a.Sounds.Parse(p);
            }
            else if (BodySet.IsLine(p[0]))
            {
                if (a.Bodies == null) a.Bodies = new BodySet();
                a.Bodies.Parse(p);
            }
            else if (p[0] == ScreenFxTrack.Prefix)
            {
                if (a.Screen == null) a.Screen = new ScreenFxTrack();
                a.Screen.Read(p);
            }
            else if (BodyLookTrack.IsLine(p[0]) && a.Anim != null)
            {
                if (a.Anim.Look == null) a.Anim.Look = new BodyLookTrack();
                a.Anim.Look.Read(p);
            }
            else if (PromptSet.IsLine(p[0]))
            {
                if (a.Prompts == null) a.Prompts = new PromptSet();
                a.Prompts.Parse(p);
            }
            else if (MenuTrack.IsLine(p[0]))
            {
                if (a.Menus == null) a.Menus = new MenuTrack();
                a.Menus.Parse(p);
            }
            else if (WorldSet.IsLine(p[0]))
            {
                if (a.World == null) a.World = new WorldSet();
                a.World.Parse(p);
            }
            else if (PartSet.IsLine(p[0]))
            {
                if (a.Parts == null) a.Parts = new PartSet();
                a.Parts.Parse(p);
            }
            else if (p[0] == "s" && p.Length >= 6)
            {
                RunSample s;
                s.T = P(p[1]);
                s.P = new Vector3(P(p[2]), P(p[3]), P(p[4]));
                s.Speed = P(p[5]);
                a.Samples.Add(s);
            }
        }

        /// The .run text with a runner line: unchanged when it has one
        /// already (anywhere - Parse reads any order) or `id` is empty,
        /// else `runner|<id>|<name>` goes into the header, before the
        /// first channels / sample line, in the text's own line endings.
        /// Attempts recorded before v0.24.146 have no runner line; by
        /// AttemptOwners' rule they are their holder's own, so an export
        /// or upload names that runner (they read as the importer's own
        /// otherwise). `id` is the runner's random id (T-0478), never Steam's.
        public static string WithRunner(string runText, string id, string name)
        {
            string cleanId = Clean(id);
            if (string.IsNullOrEmpty(runText) || cleanId.Length == 0) return runText;

            int insert = -1;
            int at = 0;
            while (at < runText.Length)
            {
                int end = runText.IndexOf('\n', at);
                int next = end < 0 ? runText.Length : end + 1;
                int s = at;
                while (s < next && (runText[s] == ' ' || runText[s] == '\t' || runText[s] == '\uFEFF')) s++;
                if (StartsAt(runText, s, "runner|")) return runText;
                if (insert < 0 && (StartsAt(runText, s, "channels") || StartsAt(runText, s, "s|") ||
                                   StartsAt(runText, s, "v|") || StartsAt(runText, s, "i|") ||
                                   StartsAt(runText, s, "e|") || StartsAt(runText, s, "b|") || StartsAt(runText, s, BuildingPieces.LineStart) ||
                                   StartsAt(runText, s, "l|") || StartsAt(runText, s, "sx|") || StartsAt(runText, s, "anim") ||
                                   StartsAt(runText, s, "ak|") || StartsAt(runText, s, "af|") ||
                                   StartsAt(runText, s, "ay|") || StartsAt(runText, s, "ah|") ||
                                   StartsAt(runText, s, "hp|") || StartsAt(runText, s, "hs|") ||
                                   StartsAt(runText, s, "la|") || StartsAt(runText, s, "lp|") ||
                                   StartsAt(runText, s, "lk|") || StartsAt(runText, s, "ls|") ||
                                   StartsAt(runText, s, "keys|") || StartsAt(runText, s, "kc|") ||
                                   StartsAt(runText, s, "qs|")))
                    insert = at;
                at = next;
            }

            string nl = runText.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
            string line = "runner|" + cleanId + "|" + Clean(name) + nl;
            if (insert >= 0) return runText.Substring(0, insert) + line + runText.Substring(insert);
            return runText.EndsWith("\n") ? runText + line : runText + nl + line;
        }

        private static bool StartsAt(string text, int at, string prefix)
        {
            return at + prefix.Length <= text.Length && string.CompareOrdinal(text, at, prefix, 0, prefix.Length) == 0;
        }

        /// A name or id as one field: no separators or line breaks.
        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                sb.Append(c == '|' || c < ' ' ? ' ' : c);
            }
            return sb.ToString().Trim();
        }

        private static string F(float v)
        {
            return v.ToString("F3", CultureInfo.InvariantCulture);
        }

        private static string F4(float v)
        {
            return v.ToString("F4", CultureInfo.InvariantCulture);
        }

        private static string F1(float v)
        {
            return v.ToString("F1", CultureInfo.InvariantCulture);
        }

        private static string F2(float v)
        {
            return v.ToString("F2", CultureInfo.InvariantCulture);
        }

        /// A number of a line, as float.TryParse reads it (0 for none). The plain "-12.345" the files are
        /// full of is read here, several times faster: its digits as a whole number over a power of ten is
        /// one exact step in a double, and with this few digits rounding that to a float gives the same float
        /// (tested against TryParse). Anything else goes to TryParse.
        public static float P(string s)
        {
            int n = s != null ? s.Length : 0;
            int i = n > 0 && s[0] == '-' ? 1 : 0;
            if (n > i && n - i <= 13)
            {
                long digits = 0;
                int dot = -1, k = i;
                for (; k < n; k++)
                {
                    char c = s[k];
                    if (c >= '0' && c <= '9') digits = digits * 10 + (c - '0');
                    else if (c == '.' && dot < 0 && k > i) dot = k;
                    else break;
                }
                int dec = dot < 0 ? 0 : n - dot - 1;
                if (k == n && dec < Tens.Length && (dot < 0 || dec > 0))
                {
                    float f = (float)(digits / Tens[dec]);
                    return i == 1 ? -f : f;
                }
            }
            float v;
            float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
            return v;
        }

        internal static readonly double[] Tens = { 1d, 10d, 100d, 1000d, 10000d, 100000d, 1000000d };
    }
}
