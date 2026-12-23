using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Every place the plugin starts managed code off the main thread
    // (T-0766, for T-0612). The native crash in Unity's asset GC is a race
    // between its mark walk and a Boehm collection on another managed
    // thread, so a new background thread, pool item or threaded callback
    // is a stability question, not a detail: it goes into the inventory in
    // tasks/notes/T-0612.md *Off the main thread* (what runs, when, can it
    // run inside a scene load, its switch) and into Known below. The source
    // is read as text, as ModuleKindTests does.
    // ------------------------------------------------------------------
    public class OffMainThreadTests
    {
        // file (under src/, forward slashes) + the kind of entry point.
        private static readonly string[] Known =
        {
            "Core/StallWatch.cs thread",
            "Core/UnityErrorLog.cs threaded-log",
            "Data/AttemptStore.cs pool",
            "Game/MapRelief.cs thread",
            "Game/RunIntegrity.cs pool",
            "Modules/OwnRunsReader.cs pool",
            "Modules/ProblemReportModule.cs thread",
            "Modules/ProblemReportModule.cs log-listener",
            "Modules/QaModule.cs log-listener",
            "Modules/SavestateModule.cs pool",
        };

        private static readonly KeyValuePair<string, Regex>[] Kinds =
        {
            new KeyValuePair<string, Regex>("thread", new Regex(@"new\s+(System\.Threading\.)?Thread\s*\(")),
            new KeyValuePair<string, Regex>("pool", new Regex(@"ThreadPool\s*\.\s*(Unsafe)?QueueUserWorkItem")),
            new KeyValuePair<string, Regex>("threaded-log", new Regex(@"logMessageReceivedThreaded\s*\+=")),
            new KeyValuePair<string, Regex>("log-listener", new Regex(@":\s*([\w.]+\s*,\s*)*ILogListener\b")),
            new KeyValuePair<string, Regex>("timer", new Regex(@"new\s+(System\.Threading\.|System\.Timers\.)?Timer\s*\(")),
            new KeyValuePair<string, Regex>("watcher", new Regex(@"new\s+(System\.IO\.)?FileSystemWatcher\s*\(")),
            new KeyValuePair<string, Regex>("begin-invoke", new Regex(@"\.\s*BeginInvoke\s*\(")),
            new KeyValuePair<string, Regex>("async-io", new Regex(@"\.\s*Begin(Read|Write|GetResponse|GetRequestStream)\s*\(")),
        };

        private static string Src()
        {
            string dir = Directory.GetCurrentDirectory();
            while (dir != null)
            {
                string c = Path.Combine(dir, "src", "Modules");
                if (Directory.Exists(c)) return Path.Combine(dir, "src");
                dir = Path.GetDirectoryName(dir);
            }
            return null;
        }

        // Code only: a line comment is dropped (the comments name these APIs
        // to say why they are not used, e.g. FolderStamp).
        private static string Code(string line)
        {
            int c = line.IndexOf("//", System.StringComparison.Ordinal);
            return c >= 0 ? line.Substring(0, c) : line;
        }

        internal static List<string> Found(string src)
        {
            List<string> found = new List<string>();
            foreach (string f in Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories))
            {
                string rel = f.Substring(src.Length + 1).Replace('\\', '/');
                if (rel.StartsWith("obj/") || rel.Contains("/obj/") || rel.Contains("/bin/")) continue;
                foreach (string raw in File.ReadAllLines(f))
                {
                    string line = Code(raw);
                    foreach (KeyValuePair<string, Regex> k in Kinds)
                    {
                        if (!k.Value.IsMatch(line)) continue;
                        string entry = rel + " " + k.Key;
                        if (!found.Contains(entry)) found.Add(entry);
                    }
                }
            }
            found.Sort(System.StringComparer.Ordinal);
            return found;
        }

        [Fact]
        public void EveryOffMainThreadEntryIsInTheInventory()
        {
            string src = Src();
            Assert.NotNull(src);
            List<string> found = Found(src);
            List<string> known = new List<string>(Known);
            List<string> added = new List<string>();
            foreach (string e in found) if (!known.Contains(e)) added.Add(e);
            List<string> gone = new List<string>();
            foreach (string e in known) if (!found.Contains(e)) gone.Add(e);
            Assert.True(added.Count == 0,
                "New code off the main thread: " + string.Join("; ", added.ToArray()) +
                ". Add it to tasks/notes/T-0612.md *Off the main thread* (when it runs, whether it can run inside a scene load, its switch) and to Known here.");
            Assert.True(gone.Count == 0,
                "No longer in the source: " + string.Join("; ", gone.ToArray()) +
                ". Take it out of Known here and out of the inventory in tasks/notes/T-0612.md.");
        }

        [Fact]
        public void TheScanSeesAnEntryAndSkipsAComment()
        {
            string dir = Path.Combine(Path.GetTempPath(), "offmain-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(dir, "Game"));
            try
            {
                File.WriteAllText(Path.Combine(dir, "Game", "A.cs"),
                    "class A {\n  void Go() { var t = new System.Threading.Thread(Run); }\n" +
                    "  // a comment about ThreadPool.QueueUserWorkItem is not code\n}\n");
                File.WriteAllText(Path.Combine(dir, "Game", "B.cs"),
                    "class B : IDisposable, ILogListener { }\n");
                List<string> found = Found(dir);
                Assert.Equal(new[] { "Game/A.cs thread", "Game/B.cs log-listener" }, found.ToArray());
            }
            finally { Directory.Delete(dir, true); }
        }
    }
}
