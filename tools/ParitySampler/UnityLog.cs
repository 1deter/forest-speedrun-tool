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
    // Warnings and logs are only counted.
    // ------------------------------------------------------------------
    internal sealed class UnityLog
    {
        private readonly object _lock = new object();
        private readonly Dictionary<string, int> _fresh = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _total = new Dictionary<string, int>();
        private int _warnings, _logs;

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
                if (type == LogType.Log) { lock (_lock) _logs++; return; }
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

        private static string Cut(string s, int max)
        {
            return s.Length <= max ? s : s.Substring(0, max);
        }

        /// A new sample: its totals start at zero.
        public void NewSample()
        {
            lock (_lock) { _total.Clear(); _warnings = 0; _logs = 0; }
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
