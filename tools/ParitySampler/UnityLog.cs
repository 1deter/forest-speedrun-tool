using System;
using System.Collections.Generic;
using UnityEngine;

namespace ParitySampler
{
    // ------------------------------------------------------------------
    // System 15: the exceptions / errors Unity logs, by message and site
    // (the first stack line). The plan said output_log.txt, but this
    // install writes none (BepInEx WriteUnityLog = false, gotcha 104), so
    // the sampler listens where Unity hands every message out:
    // Application.logMessageReceivedThreaded - an engine callback list,
    // not game code (BepInEx and ForestOverlay listen there too).
    // Warnings are only counted. Info lines (LogType.Log) are counted and,
    // since 0.3.1 (T-0615), kept by text and caller in errors_total.
    // log_lines, at most MaxLogLines different ones a sample, and the first
    // MaxLogFirst in the order they came in errors_total.log_first. The caller:
    // Unity's stack text when it gives one (up to three lines); this player
    // gives none for LogType.Log, so the sampler reads the managed stack of
    // its own callback (Unity calls it inside Debug.Log, on the logging
    // thread) - System.Diagnostics.StackTrace, a read of the stack, no
    // game code - and keeps the first four frames outside UnityEngine.
    // ------------------------------------------------------------------
    internal sealed class UnityLog
    {
        private readonly object _lock = new object();
        private readonly Dictionary<string, int> _fresh = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _total = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _logLines = new Dictionary<string, int>();
        private readonly List<string> _logFirst = new List<string>();
        private int _warnings, _logs;
        private const int MaxLogLines = 60;
        private const int MaxLogFirst = 20;

        public void Attach()
        {
            Application.logMessageReceivedThreaded += OnMessage;
        }

        public void Detach()
        {
            try { Application.logMessageReceivedThreaded -= OnMessage; } catch (Exception) { }
        }

        private void OnMessage(string condition, string stackTrace, LogType type)
        {
            try
            {
                if (type == LogType.Warning) { lock (_lock) _warnings++; return; }
                if (type == LogType.Log)
                {
                    string caller = Lines(stackTrace, 3);
                    if (caller.Length == 0) caller = ManagedCaller(4);
                    string line = Cut(FirstLine(condition), 200) + (caller.Length > 0 ? " @ " + Cut(caller, 420) : "");
                    lock (_lock)
                    {
                        _logs++;
                        if (_logFirst.Count < MaxLogFirst) _logFirst.Add(line);
                        int seen;
                        if (_logLines.TryGetValue(line, out seen)) _logLines[line] = seen + 1;
                        else if (_logLines.Count < MaxLogLines) _logLines[line] = 1;
                    }
                    return;
                }
                string site = FirstLine(stackTrace);
                string key = type + ": " + Cut(FirstLine(condition), 160) + (site.Length > 0 ? " @ " + Cut(site, 140) : "");
                lock (_lock)
                {
                    int n;
                    _fresh.TryGetValue(key, out n);
                    _fresh[key] = n + 1;
                    _total.TryGetValue(key, out n);
                    _total[key] = n + 1;
                }
            }
            catch (Exception) { }
        }

        private static string FirstLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int i = s.IndexOf('\n');
            return (i < 0 ? s : s.Substring(0, i)).Trim();
        }

        /// The first n non-empty lines of a stack trace, joined with " < " (the caller chain).
        private static string Lines(string s, int n)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string[] parts = s.Split('\n');
            string joined = "";
            int taken = 0;
            for (int i = 0; i < parts.Length && taken < n; i++)
            {
                string t = parts[i].Trim();
                if (t.Length == 0) continue;
                joined += (taken > 0 ? " < " : "") + t;
                taken++;
            }
            return joined;
        }

        /// "Type.Method (args) < Type.Method (args) ..." of the first n frames that are not Unity's
        /// or the sampler's own: who called Debug.Log. "" when the stack cannot be read. The
        /// frames are read from the trace's text (no reflection on a frame).
        private static string ManagedCaller(int n)
        {
            try
            {
                string[] frames = new System.Diagnostics.StackTrace(1, false).ToString().Split('\n');
                string joined = "";
                int taken = 0;
                for (int i = 0; i < frames.Length && taken < n; i++)
                {
                    string f = frames[i].Trim();
                    if (f.StartsWith("at ", StringComparison.Ordinal)) f = f.Substring(3);
                    if (f.Length == 0 || f.StartsWith("UnityEngine.", StringComparison.Ordinal) ||
                        f.StartsWith("ParitySampler.", StringComparison.Ordinal) ||
                        f.StartsWith("(wrapper ", StringComparison.Ordinal)) continue;
                    joined += (taken > 0 ? " < " : "") + f;
                    taken++;
                }
                return joined;
            }
            catch (Exception) { return ""; }
        }

        private static string Cut(string s, int max)
        {
            return s.Length <= max ? s : s.Substring(0, max);
        }

        /// A new sample: its totals start at zero.
        public void NewSample()
        {
            lock (_lock) { _total.Clear(); _logLines.Clear(); _logFirst.Clear(); _warnings = 0; _logs = 0; }
        }

        /// The errors since the last call (then cleared).
        public void WriteFresh(Json j)
        {
            lock (_lock)
            {
                Write(j, _fresh);
                _fresh.Clear();
            }
        }

        public void WriteTotal(Json j)
        {
            lock (_lock)
            {
                j.Obj().KV("warnings", _warnings).KV("logs", _logs).Key("errors");
                Write(j, _total);
                j.Key("log_lines");
                Write(j, _logLines);
                j.Key("log_first").Arr();
                for (int i = 0; i < _logFirst.Count; i++) j.Val(_logFirst[i]);
                j.EndArr();
                j.EndObj();
            }
        }

        private static void Write(Json j, Dictionary<string, int> d)
        {
            j.Obj();
            foreach (KeyValuePair<string, int> kv in d) j.KV(kv.Key, kv.Value);
            j.EndObj();
        }
    }
}
