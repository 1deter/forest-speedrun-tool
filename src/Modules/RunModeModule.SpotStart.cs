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
    // reads the category's official run spot from the site
    // (/api/spots/<spot>/foseg) - or the copy kept in
    // config/ForestOverlay/run-starts/ when the site cannot be read - and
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

            string site = _upload != null ? _upload.SiteUrl : null;
            Ctx.Log.LogInfo("Run mode: run spot start (" + how + ") - " + cat.Name + " v" + cat.Version + ", spot " + cat.Spot +
                            ", start state " + cat.StartHash + "; reading the spot from " + (string.IsNullOrEmpty(site) ? "the kept copy (no site address set)" : "the site") + ".");
            _spotFetching = true;
            if (string.IsNullOrEmpty(site)) SpotRead(cat, how, null, "no site address set (Settings)");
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
            SpotRead(cat, how, error == null ? body : null, error);
        }

        // The site's answer (or why there is none): its copy if it is the
        // official save, else the kept copy if that one is; then the load.
        private void SpotRead(RunCategory cat, string how, string siteText, string siteError)
        {
            _spotFetching = false;
            Segment seg = null;
            string why = siteError;
            RunPreset preset = null;
            if (siteText != null)
            {
                preset = SpotStart.Read(siteText, cat, out seg, out why);
                if (preset != null)
                {
                    try
                    {
                        string path = SpotCachePath(cat);
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        File.WriteAllText(path, siteText);
                    }
                    catch (Exception ex) { Ctx.Log.LogWarning("Run mode: the run spot's copy was not kept - " + ex.Message); }
                }
            }
            if (preset == null)
            {
                string path = SpotCachePath(cat);
                string kept = null, keptWhy = null;
                try { if (File.Exists(path)) kept = File.ReadAllText(path); }
                catch (Exception ex) { keptWhy = ex.Message; }
                Segment keptSeg = null;
                RunPreset fromKept = kept != null ? SpotStart.Read(kept, cat, out keptSeg, out keptWhy) : null;
                if (fromKept != null)
                {
                    Ctx.Log.LogInfo("Run mode: the site's run spot was not used (" + why + ") - the kept copy is the official save.");
                    preset = fromKept;
                    seg = keptSeg;
                }
                else
                {
                    Ctx.Log.LogWarning("Run mode: run spot start (" + how + ") - no official save: " + why +
                                       (keptWhy != null ? "; kept copy: " + keptWhy : "; no kept copy") + ".");
                    Ctx.Notice.Show("Run not started - " + why + ".", 7f);
                    return;
                }
            }
            if (Ctx.RunStart == null || Ctx.RunStart.Busy || _spotStarting) return;
            // The pick may have moved while the site answered: start what was asked.
            string menu = MenuClose.IfOpen();
            if (menu.Length > 0) Ctx.Log.LogInfo("Run mode: " + menu + ".");
            _newGame = null;
            _newGameMode = false;
            _lastPlayedCfg.Value = cat.Id;
            SpotRunStarting(seg);   // an open attempt ends here (a reset)
            Segment s = seg;
            RunPreset p = preset;
            Ctx.RunStart.Start(p, delegate(string error) { SpotCategoryLoaded(s, p, cat, error); });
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
