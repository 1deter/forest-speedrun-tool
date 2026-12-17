using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Segment block text <-> objects.
    //
    // Pure, and separate from SegmentLibrary for the same reason
    // TriggerParser is: the library does file IO and BepInEx logging and
    // cannot be linked into the tests - but THIS is the code that can
    // silently corrupt a shared route file. The editor writes segments
    // back out as text, so write and parse have to agree exactly, and
    // that agreement is worth a test rather than a hope.
    // ------------------------------------------------------------------
    public static class SegmentFormat
    {
        /// The group of a spot saved with none: a cleared group lands here too, so it
        /// reads the same before and after a reload (T-0774).
        public const string DefaultGroup = "Segments";

        /// The group a file's `category` line names, as the list shows it: none lands
        /// in DefaultGroup, and the old new-spot group "My spots" reads as DefaultGroup
        /// too - nothing on screen says my / your (T-0773).
        public static string GroupFromFile(string value)
        {
            if (value == null || value.Length == 0) return DefaultGroup;
            if (string.Equals(value, "My spots", StringComparison.OrdinalIgnoreCase)) return DefaultGroup;
            return value;
        }

        /// Applies one `key = value` line. Returns null on success, or a
        /// human-readable reason so the caller decides how to report it.
        public static string ApplyKey(Segment s, string key, string value)
        {
            switch (key)
            {
                case "id": s.Id = value; return null;
                case "name": s.Name = value; return null;
                case "category": s.Category = GroupFromFile(value); return null;
                case "notes": s.Notes = value; return null;

                case "restore":
                    if (value == "load") { s.StartRestoreWithLoad = true; return null; }
                    if (value == "in-place") { s.StartRestoreWithLoad = false; return null; }
                    return "bad restore (in-place or load): " + value;

                case "keep":
                    if (value == "loaded") { s.KeepLoaded = true; return null; }
                    if (value == "no") { s.KeepLoaded = false; return null; }
                    return "bad keep (loaded or no): " + value;

                case "startstate": s.StartState = value; return null;
                case "run": s.RunCategory = value; return null;
                case "copyof": s.CopyOfRun = value; return null;
                case "newgame":
                    {
                        string d, m;
                        string why = PlaneSites.ParseNewGame(value, out d, out m);
                        if (why != null) return why;
                        s.NewGameDifficulty = d;
                        s.NewGameSpawn = m;
                        // A new-game run starts its clock on the first input
                        // (author, 2026-12-09) and its spot needs a spawn (Go,
                        // the map, Restart): both default when the spot gives
                        // none - a `start` / `spawn` line after this one wins.
                        if (!s.Start.IsSet) TriggerParser.Parse("event " + TriggerParser.FirstInput, out s.Start);
                        float x, y, z, yaw;
                        if (!s.HasSpawn && PlaneSites.DefaultSpawn(m, out x, out y, out z, out yaw))
                        {
                            s.SpawnPosition = new Vector3(x, y, z);
                            s.SpawnYaw = yaw;
                            s.SpawnPitch = 0f;
                            s.HasSpawn = true;
                        }
                        return null;
                    }
                case "cave": s.Cave = value.ToLowerInvariant(); return null;

                case "autosplit":
                    SetAutoSplit(s, value);
                    return null;

                case "spawn":
                    {
                        string[] p = TriggerParser.Split(value);
                        float x, y, z;
                        if (p.Length < 3 || !TriggerParser.F(p[0], out x) ||
                            !TriggerParser.F(p[1], out y) || !TriggerParser.F(p[2], out z))
                            return "bad spawn: " + value;

                        s.SpawnPosition = new Vector3(x, y, z);
                        s.HasSpawn = true;
                        if (p.Length > 3) TriggerParser.F(p[3], out s.SpawnYaw);
                        if (p.Length > 4) TriggerParser.F(p[4], out s.SpawnPitch);
                        return null;
                    }

                case "start":
                    return TriggerParser.Parse(value, out s.Start) ? null : "bad start: " + value;

                case "end":
                    s.ParseNameTarget = Segment.EndNameTarget;
                    return TriggerParser.Parse(value, out s.End) ? null : "bad end: " + value;

                // Names the checkpoint (or end) written just before it.
                case "split":
                    if (s.ParseNameTarget == Segment.EndNameTarget) { s.EndName = value; return null; }
                    if (s.ParseNameTarget >= 0) { s.SetCheckpointName(s.ParseNameTarget, value); return null; }
                    return "split name before any checkpoint or end: " + value;

                // Hides the checkpoint written just before it during runs
                // (display only, not part of the route).
                case "hide":
                    {
                        if (s.ParseNameTarget < 0 || s.ParseNameTarget == Segment.EndNameTarget)
                            return "hide before any checkpoint: " + value;
                        string v = value.ToLowerInvariant();
                        if (v == "yes" || v == "true" || v == "1") { s.SetCheckpointHidden(s.ParseNameTarget, true); return null; }
                        if (v == "no" || v == "false" || v == "0") { s.SetCheckpointHidden(s.ParseNameTarget, false); return null; }
                        return "bad hide (yes or no): " + value;
                    }

                case "check":
                case "checkpoint":
                    {
                        Trigger t;
                        if (!TriggerParser.Parse(value, out t)) return "bad checkpoint: " + value;
                        s.Checkpoints.Add(t);
                        s.ParseNameTarget = s.Checkpoints.Count - 1;
                        return null;
                    }

                default:
                    return "unknown key: " + key;
            }
        }

        public static void WriteSegment(StringBuilder sb, Segment s, string nl)
        {
            sb.Append(nl).Append("[segment]").Append(nl);
            sb.Append("id       = ").Append(s.Id).Append(nl);
            sb.Append("name     = ").Append(s.Name).Append(nl);
            sb.Append("category = ").Append(s.Category).Append(nl);

            if (s.HasSpawn)
            {
                sb.Append("spawn    = ")
                  .Append(TriggerParser.Num(s.SpawnPosition.x)).Append(' ')
                  .Append(TriggerParser.Num(s.SpawnPosition.y)).Append(' ')
                  .Append(TriggerParser.Num(s.SpawnPosition.z)).Append(' ')
                  .Append(TriggerParser.Num(s.SpawnYaw)).Append(' ')
                  .Append(TriggerParser.Num(s.SpawnPitch)).Append(nl);
                if (!string.IsNullOrEmpty(s.Cave)) sb.Append("cave     = ").Append(s.Cave).Append(nl);
            }

            // Unset triggers are OMITTED, not written.
            //
            // TriggerParser.Write falls through to "manual" for an unset
            // trigger, so emitting them unconditionally turned every
            // spawn-only entry into a timed segment with manual start and
            // end the moment it was saved and reloaded. A spot must stay a
            // spot across a round trip.
            if (s.Start.IsSet) sb.Append("start    = ").Append(TriggerParser.Write(s.Start)).Append(nl);

            for (int i = 0; i < s.Checkpoints.Count; i++)
            {
                if (!s.Checkpoints[i].IsSet) continue;
                sb.Append("check    = ").Append(TriggerParser.Write(s.Checkpoints[i])).Append(nl);
                string name = i < s.CheckpointNames.Count ? s.CheckpointNames[i] : "";
                if (!string.IsNullOrEmpty(name)) sb.Append("split    = ").Append(name).Append(nl);
                if (s.IsCheckpointHidden(i)) sb.Append("hide     = yes").Append(nl);
            }

            if (s.End.IsSet)
            {
                sb.Append("end      = ").Append(TriggerParser.Write(s.End)).Append(nl);
                if (!string.IsNullOrEmpty(s.EndName)) sb.Append("split    = ").Append(s.EndName).Append(nl);
            }

            if (s.StartRestoreWithLoad) sb.Append("restore  = load").Append(nl);
            if (s.KeepLoaded) sb.Append("keep     = loaded").Append(nl);
            if (!string.IsNullOrEmpty(s.StartState)) sb.Append("startstate = ").Append(s.StartState).Append(nl);
            if (!string.IsNullOrEmpty(s.RunCategory)) sb.Append("run      = ").Append(s.RunCategory).Append(nl);
            if (!string.IsNullOrEmpty(s.CopyOfRun)) sb.Append("copyof   = ").Append(s.CopyOfRun).Append(nl);
            if (s.IsNewGameStart) sb.Append("newgame  = ").Append(PlaneSites.FormatNewGame(s.NewGameDifficulty, s.NewGameSpawn)).Append(nl);
            if (s.AutoSplit.Count > 0) sb.Append("autosplit = ").Append(AutoSplitText(s)).Append(nl);

            if (!string.IsNullOrEmpty(s.Notes)) sb.Append("notes    = ").Append(s.Notes).Append(nl);
        }

        /// The autosplit list from text: names separated by spaces or
        /// commas, lower case, no repeats, in the order given.
        public static void SetAutoSplit(Segment s, string value)
        {
            s.AutoSplit.Clear();
            if (string.IsNullOrEmpty(value)) return;
            string[] p = value.Split(new[] { ' ', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < p.Length; i++)
            {
                string e = p[i].Trim().ToLowerInvariant();
                if (e.Length > 0 && !s.AutoSplit.Contains(e)) s.AutoSplit.Add(e);
            }
        }

        public static string AutoSplitText(Segment s)
        {
            return string.Join(" ", s.AutoSplit.ToArray());
        }

        /// Parses whole-file text into segments. Malformed lines are
        /// reported through `onWarning` rather than thrown, so one bad line
        /// cannot lose an entire shared route set.
        public static List<Segment> ParseAll(string[] lines, Action<int, string> onWarning)
        {
            List<Segment> found = new List<Segment>();
            Segment current = null;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') continue;

                if (line[0] == '[')
                {
                    if (current != null) found.Add(current);
                    current = new Segment();
                    continue;
                }

                if (current == null) continue;   // stray line before any header

                int eq = line.IndexOf('=');
                if (eq < 0)
                {
                    if (onWarning != null) onWarning(i + 1, "ignored (no separator): " + line);
                    continue;
                }

                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                string value = line.Substring(eq + 1).Trim();

                string error = ApplyKey(current, key, value);
                if (error != null && onWarning != null) onWarning(i + 1, error);
            }

            if (current != null) found.Add(current);
            return found;
        }
    }
}
