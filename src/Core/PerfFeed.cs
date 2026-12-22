using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // Feeds the performance samplers (Data/PerfSampler, T-0953) once a
    // frame from ModuleHost, right after PerfMonitor.Frame, and builds a
    // summary with the PC and the settings that matter when a run ends.
    // The run timer and run mode each own a sampler (their clocks start at
    // different moments); a frame is read once and handed to every active
    // one. Read-only: it reads the engine's frame time, GC count, the
    // load / endgame flags and the player's place; it writes nothing and
    // allocates nothing per frame (FastField reads, fixed arrays, a cause
    // is a name looked up in a table).
    //
    // Causes of a slow frame, from what the run file can see between two
    // frames and without a new patch: a scene loaded / unloaded (the
    // SceneManager events), GC.CollectionCount(0) moved, the game's load
    // flag was down, and - when Game/LoadTiming is installed (the practice
    // file's Debug view) - the game's UnloadUnusedAssets / GC.Collect calls.
    // ------------------------------------------------------------------
    public sealed class PerfFeed
    {
        /// The hitch rule a summary uses (config Site.PerfHitchRatio / PerfHitchMinMs, bound by the upload module).
        public float HitchRatio = PerfSummary.DefaultHitchRatio, HitchMinMs = PerfSummary.DefaultHitchMinMs;

        private readonly List<PerfSampler> _samplers = new List<PerfSampler>();
        private bool _installed;
        private int _gcLast, _sceneLoads, _sceneUnloads, _assetUnloads, _forcedGcs;
        private bool _wasLoad;
        private int _causesPrev, _deathsAtLoad, _loadHint;

        /// A run clock or run mode attempt is being sampled now.
        public bool AnyActive
        {
            get
            {
                for (int i = 0; i < _samplers.Count; i++) if (_samplers[i].Active) return true;
                return false;
            }
        }

        public PerfSampler Create()
        {
            PerfSampler s = new PerfSampler();
            _samplers.Add(s);
            return s;
        }

        /// Starts `s` with `splitRows` split rows (the run's checkpoints + 1).
        public void Start(PerfSampler s, int splitRows)
        {
            if (!_installed) Install();
            s.Begin(splitRows, HitchRatio, HitchMinMs, HeapKb(), SafeGc());
        }

        /// The summary so far, with the PC and settings; does not stop `s`.
        public PerfSummary Build(PerfSampler s, ConfigFile config)
        {
            PerfSummary r = s.Snapshot(HeapKb(), SafeGc());
            try { Sys(r); } catch (Exception) { }
            try { Settings(r, config); } catch (Exception) { }
            return r;
        }

        private void Install()
        {
            _installed = true;
            PerfReads.Install();
            _gcLast = SafeGc();
            _sceneLoads = PerfReads.SceneLoads; _sceneUnloads = PerfReads.SceneUnloads;
            _assetUnloads = PerfReads.AssetUnloads; _forcedGcs = PerfReads.ForcedGcs;
            _deathsAtLoad = PerfReads.Deaths;
        }

        /// Once a frame, after the modules ticked.
        public void Frame(ModuleContext ctx)
        {
            if (!_installed) Install();
            int causes = 0;
            int gc = SafeGc();
            if (gc != _gcLast) { causes |= PerfSampler.CauseGc; _gcLast = gc; }
            if (PerfReads.SceneLoads != _sceneLoads) { causes |= PerfSampler.CauseSceneLoad; _sceneLoads = PerfReads.SceneLoads; }
            if (PerfReads.SceneUnloads != _sceneUnloads) { causes |= PerfSampler.CauseSceneUnload; _sceneUnloads = PerfReads.SceneUnloads; }
            if (PerfReads.AssetUnloads != _assetUnloads) { causes |= PerfSampler.CauseUnloadAssets; _assetUnloads = PerfReads.AssetUnloads; }
            if (PerfReads.ForcedGcs != _forcedGcs) { causes |= PerfSampler.CauseForcedGc; _forcedGcs = PerfReads.ForcedGcs; }

            // The engine's frame time read in an update is the previous frame's length: what
            // happened in that frame's tail was seen in this update, its head in the last one,
            // so a frame gets both sets of causes.
            int own = causes;
            causes |= _causesPrev;
            _causesPrev = own;

            // Which kind of load a flag-down stretch is, told where it starts (also while no
            // sampler runs: a sampler that starts inside the load takes the same answer).
            bool load = PerfReads.InLoad();
            if (load && !_wasLoad)
            {
                int deaths = PerfReads.Deaths;
                if (deaths != _deathsAtLoad) _loadHint = PerfSampler.LoadRestart;
                else if (ctx.RunStart != null && ctx.RunStart.Busy) _loadHint = PerfSampler.LoadNewGame;
                else _loadHint = PerfSampler.LoadSave;
                _deathsAtLoad = deaths;
            }
            bool prevLoad = _wasLoad;
            _wasLoad = load;

            bool any = false;
            for (int i = 0; i < _samplers.Count; i++) if (_samplers[i].Active) { any = true; break; }
            if (!any) return;

            if (load || prevLoad) causes |= PerfSampler.CauseLoad;

            PerfFrame f = new PerfFrame();
            f.DtMs = Time.unscaledDeltaTime * 1000f;
            f.Causes = causes;
            f.InLoad = load;
            f.GcCount = gc;
            f.LoadHint = load ? _loadHint : PerfSampler.LoadPlain;
            int cave = ctx.WorldEvents != null ? ctx.WorldEvents.CurrentCaveIndex : -1;
            f.Area = PerfReads.InEndgame() ? PerfSampler.AreaEndgame : cave >= 0 ? PerfSampler.AreaCave + cave : PerfSampler.AreaSurface;
            // The frame DtMs is the length of: the last finished frame's work plus the present
            // wait after it (this frame's, so its start is marked first: FrameTimer.MarkFrameStart).
            FrameTimer.MarkFrameStart();
            float pw, pp, ps, pr; bool pstep;
            if (FrameTimer.Timeline.LastPhases(System.Diagnostics.Stopwatch.Frequency, out pw, out pp, out ps, out pr, out pstep))
            {
                f.HasPhases = true; f.PhysicsStep = pstep;
                f.WaitMs = pw; f.PhysicsMs = pp; f.ScriptsMs = ps; f.RenderMs = pr;
            }
            Transform t = ctx.Player != null ? ctx.Player.Transform : null;
            if (t != null)
            {
                Vector3 p = t.position;
                f.X = p.x; f.Y = p.y; f.Z = p.z;
            }
            for (int i = 0; i < _samplers.Count; i++) _samplers[i].Frame(ref f);
        }

        // --- the PC and the settings (once a run) ------------------------------

        private static void Sys(PerfSummary r)
        {
            r.HasSys = true;
            r.Cpu = SystemInfo.processorType;
            r.Threads = SystemInfo.processorCount;
            r.RamMb = SystemInfo.systemMemorySize;
            r.Gpu = SystemInfo.graphicsDeviceName;
            r.VramMb = SystemInfo.graphicsMemorySize;
            r.GfxApi = SystemInfo.graphicsDeviceType.ToString();
            r.Width = Screen.width; r.Height = Screen.height; r.Fullscreen = Screen.fullScreen;
            r.Vsync = QualitySettings.vSyncCount;
            r.FpsCap = Application.targetFrameRate;
            int q = QualitySettings.GetQualityLevel();
            string[] names = QualitySettings.names;
            r.Quality = q >= 0 && q < names.Length ? names[q] : q.ToString(CultureInfo.InvariantCulture);
        }

        private static void Settings(PerfSummary r, ConfigFile config)
        {
            List<KeyValuePair<string, string>> s = r.Settings;
            s.Add(new KeyValuePair<string, string>("plugin", OverlayPlugin.PluginVersion));
            // The core limit and every performance fix's switch (the [Fixes] and [Performance] sections).
            if (config != null)
                foreach (ConfigDefinition d in config.Keys)
                {
                    if (d.Section != "Fixes" && d.Section != "Performance") continue;
                    s.Add(new KeyValuePair<string, string>(d.Key, config[d].GetSerializedValue()));
                }
            s.Add(new KeyValuePair<string, string>("coresUsable", ProcessCores.Usable.ToString(CultureInfo.InvariantCulture)));
            s.Add(new KeyValuePair<string, string>("coresLimited", ProcessCores.Limited ? "True" : "False"));
            // The engine's quality values.
            s.Add(new KeyValuePair<string, string>("shadows", QualitySettings.shadows.ToString()));
            s.Add(new KeyValuePair<string, string>("shadowDistance", QualitySettings.shadowDistance.ToString("0", CultureInfo.InvariantCulture)));
            s.Add(new KeyValuePair<string, string>("shadowCascades", QualitySettings.shadowCascades.ToString(CultureInfo.InvariantCulture)));
            s.Add(new KeyValuePair<string, string>("shadowResolution", QualitySettings.shadowResolution.ToString()));
            s.Add(new KeyValuePair<string, string>("lodBias", QualitySettings.lodBias.ToString("0.##", CultureInfo.InvariantCulture)));
            s.Add(new KeyValuePair<string, string>("pixelLights", QualitySettings.pixelLightCount.ToString(CultureInfo.InvariantCulture)));
            s.Add(new KeyValuePair<string, string>("textureLimit", QualitySettings.masterTextureLimit.ToString(CultureInfo.InvariantCulture)));
            s.Add(new KeyValuePair<string, string>("antiAliasing", QualitySettings.antiAliasing.ToString(CultureInfo.InvariantCulture)));
            // The game's own options menu.
            List<KeyValuePair<string, string>> game = new List<KeyValuePair<string, string>>();
            if (PerfReads.GameOptions(game))
                for (int i = 0; i < game.Count; i++) s.Add(new KeyValuePair<string, string>("game." + game[i].Key, game[i].Value));
        }

        private static long HeapKb()
        {
            try { return GC.GetTotalMemory(false) / 1024; }
            catch (Exception) { return 0; }
        }

        private static int SafeGc()
        {
            try { return GC.CollectionCount(0); }
            catch (Exception) { return 0; }
        }
    }
}
