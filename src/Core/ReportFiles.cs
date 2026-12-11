using System;
using System.Collections.Generic;
using System.IO;
using ForestOverlay.Data;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Reading files into a report zip, shared by the QA tab's Write report
    // and the automatic problem reports (T-0549): logs are open for writing
    // by whoever holds them, so they are read with FileShare.ReadWrite; a
    // file is cut to its tail or skipped when too big; a file that cannot
    // be read is named in `skipped`, never thrown. No Unity API here: the
    // problem reports run it on a worker thread.
    // ------------------------------------------------------------------
    public delegate void ReportSink(string zipName, byte[] data, DateTime modified);

    public static class ReportFiles
    {
        /// The last `max` bytes of a file that may still be open for writing
        /// (the whole file when it is smaller, or `max` is 0).
        public static byte[] ReadTail(string path, long max)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                long len = fs.Length;
                long from = max > 0 && len > max ? len - max : 0;
                fs.Seek(from, SeekOrigin.Begin);
                byte[] data = new byte[len - from];
                int read = 0;
                while (read < data.Length)
                {
                    int n = fs.Read(data, read, data.Length - read);
                    if (n <= 0) break;
                    read += n;
                }
                if (read < data.Length) Array.Resize(ref data, read);
                return data;
            }
        }

        /// One file into the sink. `tail` > 0 keeps only that many last bytes;
        /// `skipOver` > 0 leaves a bigger file out (named in `skipped`).
        public static void AddFile(ReportSink sink, string path, string zipName, long tail, long skipOver, List<string> skipped)
        {
            try
            {
                if (!File.Exists(path)) return;
                FileInfo info = new FileInfo(path);
                if (skipOver > 0 && info.Length > skipOver) { skipped.Add(zipName + " (too big)"); return; }
                sink(zipName, ReadTail(path, tail), info.LastWriteTime);
            }
            catch (Exception ex)
            {
                skipped.Add(zipName + " (" + ex.Message + ")");
            }
        }

        /// The files of `dir` matching `pattern` (sorted) under `zipDir/`.
        public static void AddFolder(ReportSink sink, string dir, string zipDir, string pattern, bool recursive,
                                     long tail, long skipOver, List<string> skipped)
        {
            if (!Directory.Exists(dir)) return;
            string[] files = Directory.GetFiles(dir, pattern, recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            string root = dir.TrimEnd('\\', '/');
            for (int i = 0; i < files.Length; i++)
            {
                string relative = files[i].Substring(root.Length).TrimStart('\\', '/');
                AddFile(sink, files[i], zipDir + "/" + relative.Replace('\\', '/'), tail, skipOver, skipped);
            }
        }
    }
}
