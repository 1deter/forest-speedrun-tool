using System;
using System.Collections;
using System.IO;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // A run-spot category's Play with the run file alone (T-0638; author
    // 2026-12-12, decisions.md *A run-spot category starts from the quick
    // start's Play*; Data/SpotStart).
    //
    // Play (the page's button, Enter, the Start key, the bridge's newrun)
    // takes the copy kept in config/ForestOverlay/run-starts/ while it is
    // still the category's official save (a reset waits for no network),
    // else reads the category's run spot from the site
    // (/api/spots/<spot>/foseg) and keeps it - and
    // loads its game save through the game's own load (Ctx.RunStart, the
    // same path a run spot's Restart took: RunStartLoad), only when the
    // save's SHA-256 is the category's `starthash`. Once in game the run's
    // clock is armed on the spot's segment (its start, its checkpoints, the
    // category's end) and the attempt opens as a run spot's always did
    // (SpotRunStarting / SpotRunReady: the report, the chain's spot line).
    // During an attempt Play is a reset.
    // ------------------------------------------------------------------
    public sealed partial class RunModeModule
    {
        private bool _spotFetching;   // the official spot is being read from the site

        private bool PickedIsSpot { get { return SpotStart.HasRunSpot(Picked); } }

        private string SpotCachePath(RunCategory c)
        {
            return Path.Combine(Path.Combine(Ctx.ConfigDirectory, "run-starts"), SpotStart.CacheName(c));
        }

        /// Play on a run-spot category: read its official save, then load it.
        /// Null when the read began, else why not (the bridge answers with it).
        private string StartSpotCategory(string how)
        {
            RunCategory cat = Picked;
            if (!OfficialRunsAllowed)
            {
                Ctx.Log.LogInfo("Run mode: run spot start refused - the practice pack is loaded.");
                return "refused: the practice file is loaded (no official run)";
            }
            if (!SpotStart.HasRunSpot(cat)) return "refused: the category has no official run spot";
            if (Ctx.RunStart == null)
            {
                Ctx.Log.LogWarning("Run start error: no run start (its set-up failed at load; see the lines then).");
                Ctx.Notice.Show("Run not started - run starts did not set up in this game. Restart the game; if it stays, tell the author.", 7f);
                return "refused: run starts did not set up in this game";
            }
            if (Ctx.RunStart.Busy || _spotStarting || _spotFetching) return "refused: a start is already running";

            // The kept copy first: still the official save = no request.
            Segment keptSeg;
            string keptWhy;
            RunPreset kept = ReadKept(cat, out keptSeg, out keptWhy);
            if (kept != null)
            {
                Ctx.Log.LogInfo("Run mode: run spot start (" + how + ") - " + cat.Name + " v" + cat.Version + ", spot " + cat.Spot +
                                ", start state " + cat.StartHash + " from the kept copy.");
                LoadSpot(cat, keptSeg, kept);
                return null;
            }
            string site = _upload != null ? _upload.SiteUrl : null;
            Ctx.Log.LogInfo("Run mode: run spot start (" + how + ") - " + cat.Name + " v" + cat.Version + ", spot " + cat.Spot +
                            ", start state " + cat.StartHash + "; reading the spot from " + (string.IsNullOrEmpty(site) ? "the kept copy (no site address set)" : "the site") + ".");
            _spotFetching = true;
            if (string.IsNullOrEmpty(site)) SpotRead(cat, how, null, "no site address set (Settings)", keptWhy);
            else Ctx.Runner.StartCoroutine(FetchSpot(cat, how, SiteSpots.FileUrl(site, cat.Spot)));
            return null;
        }

        private IEnumerator FetchSpot(RunCategory cat, string how, string url)
        {
            long code = 0;
            string body = null, error = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", url, null, null, null, 20f,
                delegate(long c, string b, string e) { code = c; body = b; error = e; }));
            if (error == null && code != 200) error = "HTTP " + code;
            Segment ks;
            string keptWhy;
            ReadKept(cat, out ks, out keptWhy);
            SpotRead(cat, how, error == null ? body : null, error, keptWhy);
        }

        // The kept copy, if it is still the category's official save; else null and why.
        private RunPreset ReadKept(RunCategory cat, out Segment seg, out string why)
        {
            seg = null;
            why = "no kept copy";
            string text = null;
            try
            {
                string path = SpotCachePath(cat);
                if (File.Exists(path)) text = File.ReadAllText(path);
            }
            catch (Exception ex) { why = ex.Message; }
            return text != null ? SpotStart.Read(text, cat, out seg, out why) : null;
        }

        // The site's answer (or why there is none): its copy if it is the
        // official save (kept for the next start), then the load.
        private void SpotRead(RunCategory cat, string how, string siteText, string siteError, string keptWhy)
        {
            _spotFetching = false;
            Segment seg = null;
            string why = siteError;
            RunPreset preset = siteText != null ? SpotStart.Read(siteText, cat, out seg, out why) : null;
            if (preset == null)
            {
                Ctx.Log.LogWarning("Run mode: run spot start (" + how + ") - no official save: " + why + "; kept copy: " + keptWhy + ".");
                Ctx.Notice.Show("Run not started - " + why + ".", 7f);
                return;
            }
            try
            {
                string path = SpotCachePath(cat);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, siteText);
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Run mode: the run spot's copy was not kept - " + ex.Message); }
            LoadSpot(cat, seg, preset);
        }

        private void LoadSpot(RunCategory cat, Segment seg, RunPreset preset)
        {
            if (Ctx.RunStart == null || Ctx.RunStart.Busy || _spotStarting)
            {
                Ctx.Log.LogInfo("Run mode: run spot start - " + cat.Name + " not loaded: another start is already running.");
                Ctx.Notice.Show("Run not started - another start is already running.", 5f);
                return;
            }
            // The pick may have moved while the site answered: start what was asked.
            string menu = MenuClose.IfOpen();
            if (menu.Length > 0) Ctx.Log.LogInfo("Run mode: " + menu + ".");
            _newGame = null;
            _newGameMode = false;
            _lastPlayedCfg.Value = cat.Id;
            SpotRunStarting(seg);   // an open attempt ends here (a reset)
            Ctx.RunStart.Start(preset, delegate(string error) { SpotCategoryLoaded(seg, preset, cat, error); });
        }

        private void SpotCategoryLoaded(Segment seg, RunPreset preset, RunCategory cat, string error)
        {
            if (error == null)
            {
                if (Ctx.Timer != null) Ctx.Timer.ArmRunStart(seg, "run start", false);
                else Ctx.Log.LogWarning("Run mode: no run timer - the run spot's clock is not armed.");
                Ctx.Log.LogInfo("Run mode: the clock starts on the spot's start (" + TriggerText(seg.Start) +
                                ") and the run ends on the event " + cat.EndEvent + ".");
                if (seg.Start.Kind == TriggerKind.Event && seg.Start.EventName == TriggerParser.FirstInput) PrimeFirstInput();
            }
            else Ctx.Notice.Show("Run not started - " + error + ".", 7f);
            SpotRunReady(seg, preset, error);
        }

        private static string TriggerText(Trigger t)
        {
            return t.Kind == TriggerKind.Event ? "event " + t.EventName : t.Kind.ToString().ToLowerInvariant();
        }
    }
}
