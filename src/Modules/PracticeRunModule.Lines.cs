using BepInEx.Configuration;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Run line options (Runs -> Run options, under Run lines; QA Discord 2026-09-26,
    // v0.24.191): the lines' opacity (sxczurass: at full they hid what was
    // behind them) and showing only the next few seconds of the comparison
    // line (author), so a long route is not one tangle. The colours already
    // differ: the comparison blue, the current run yellow, the ghost pink.
    //
    // One feature, its own settings (T-0253; decisions.md *Easy to learn*):
    // the run lines' options act on the run lines only and show only while
    // they are on; the ghost has its own switch and, with the replay, its
    // own opacity (Runs -> Ghost and replay). Both new settings start from
    // the old shared ones, so nothing a runner set changes.
    //
    // Sliders hold their value and write the config once it settles
    // (gotcha 60: a write saves the whole file).
    // ------------------------------------------------------------------
    public sealed partial class PracticeRunModule
    {
        private ConfigEntry<float> _lineOpacity, _lineAhead, _replayOpacity, _lineWidth;
        private ConfigEntry<bool> _lineAheadOn, _keepFailedCfg, _ghostCfg;
        private ConfigEntry<string> _lineBehindCfg;
        private ConfigEntry<bool> _lineBySpeedCfg;
        private ConfigEntry<string> _markFieldsCfg;   // what the checkpoint markers show (T-0388)
        private static readonly GUIContent TipLineColour = new GUIContent(
            "The comparison line's colour: one colour, or along its length by the speed it was run at (green fast, amber, red slow).");
        private readonly GUIContent _speedLegend = new GUIContent("");
        private float _legendMin = -1f, _legendMax = -1f;
        // The by-speed colour range of the comparison line (SpeedRamp.Range),
        // worked out when the line changes.
        private float _speedLo, _speedHi;
        private int _speedCount = -1;
        private object _speedSource;
        private static readonly string[] BehindNames = { "Hidden", "Faint", "Through" };
        private static readonly GUIContent TipLineBehind = new GUIContent(
            "What the run lines do behind plants, rocks and the ground: hidden by them, faint through them, or drawn fully through.");

        /// 0 hidden, 1 faint, 2 drawn through (RunLineBehaviour.Behind).
        private int LineBehind
        {
            get
            {
                string v = _lineBehindCfg == null ? null : _lineBehindCfg.Value;
                for (int i = 0; i < BehindNames.Length; i++)
                    if (string.Equals(v, BehindNames[i], System.StringComparison.OrdinalIgnoreCase)) return i;
                return 1;   // an unknown value: the default, Faint (T-1149)
            }
        }

        private float _lineOpacityNow = -1f, _lineAheadNow = -1f, _replayOpacityNow = -1f, _lineWidthNow = -1f;   // < 0 = the config's value
        private float _lineWriteAt;

        private static readonly GUIContent TipGhost = new GUIContent(
            "Where the comparison run was at this run's time. The replay camera always shows it.");
        private static readonly GUIContent TipReplayOpacity = new GUIContent(
            "The marker ghost, placed blueprints, event markers and the run's line. The figure and finished buildings are always solid.");
        private static readonly GUIContent TipLineOpacity = new GUIContent("This run's line, the comparison's and the red one.");
        private static readonly GUIContent TipKeepDone = new GUIContent("On: the line of the run just finished stays drawn until the next run starts.");
        private static readonly GUIContent TipOwnLive = new GUIContent("Draws your line while you run. Off: only the finished run's line shows (needs Keep after finish).");
        private static readonly GUIContent TipLineWidth = new GUIContent("How thick the run lines and the ghost are drawn, in pixels on a 1080p screen.");

        private float LineOpacity { get { return _lineOpacityNow >= 0f ? _lineOpacityNow : _lineOpacity.Value; } }
        private float LineAhead { get { return _lineAheadNow >= 0f ? _lineAheadNow : _lineAhead.Value; } }
        private float ReplayOpacity { get { return _replayOpacityNow >= 0f ? _replayOpacityNow : _replayOpacity.Value; } }
        private float LineWidth { get { return Mathf.Clamp(_lineWidthNow >= 0f ? _lineWidthNow : _lineWidth.Value, 1f, 8f); } }

        private void InitLineOptions(ModuleContext ctx)
        {
            _lineOpacity = ctx.Config.Bind("Runs", "RunLineOpacity", 0.9f, "Run lines (this run's, the comparison's, the red one), 0.1 (faint) to 1 (solid).");
            // Its default from the setting it split off (T-0253). The opacity's
            // is whole: the figure is the player's own model, one to one (T-0979).
            _ghostCfg = ctx.Config.Bind("Runs", "Ghost", _showLinesCfg.Value,
                "Draw the comparison run's ghost during a run (the replay camera always shows it).");
            _replayOpacity = ctx.Config.Bind("Runs", "ReplayOpacity", 1f,
                "The marker ghost, the replay's blueprints and markers, and the comparison line while the replay camera plays, 0.1 to 1. The player figure and the finished buildings are always solid, in their own colours.");
            _lineAheadOn = ctx.Config.Bind("Runs", "RunLineAheadOnly", false,
                "Draw only the next RunLineAheadSeconds of the comparison line, from where its ghost is.");
            _lineAhead = ctx.Config.Bind("Runs", "RunLineAheadSeconds", 5f, "How far ahead the comparison line reaches with RunLineAheadOnly (1-60 s).");
            _lineWidth = ctx.Config.Bind("Runs", "RunLineWidth", 3f,
                "Run lines' and the ghost's width in pixels on a 1080p screen (scaled with the screen's height), 1-8.");
            _lineBehindCfg = ctx.Config.Bind("Runs", "RunLineBehind", ForestOverlay.Data.RunLineRules.BehindDefault,
                "Run lines behind plants, rocks and the ground: Hidden (depth-tested), Faint (the hidden parts at a third of the opacity) or Through (drawn fully through).");
            // Hidden was the default until T-1149 (lines at the feet vanished in tall grass): a value still on it moves once.
            ConfigEntry<bool> behindMoved = ctx.Config.Bind("Runs", "RunLineBehindMoved", false,
                "Set once the run lines' old Behind scenery default (Hidden) was moved to the new one (Faint); leave it.");
            string behindNext = ForestOverlay.Data.RunLineRules.MoveOldBehind(_lineBehindCfg.Value, behindMoved.Value);
            if (!behindMoved.Value) behindMoved.Value = true;
            if (behindNext != _lineBehindCfg.Value)
            {
                _lineBehindCfg.Value = behindNext;
                ctx.Log.LogInfo("Run lines: Behind scenery moved from the old default Hidden to " + behindNext + ".");
            }
            _lineBySpeedCfg = ctx.Config.Bind("Runs", "RunLineBySpeed", false,
                "Colour the comparison line along its length by the speed it was run at (green fast, amber, red slow) instead of one colour.");
            _markFieldsCfg = ctx.Config.Bind("Runs", "RunLineCheckpoints", MarkSpec.Default,
                "What the comparison line's checkpoint dots show: off, dot (dots only), or comma-separated label fields: time, delta, segment, speed, ch:<stat> (e.g. ch:Health), item:<item> (e.g. item:Soda).");
            // v0.24.316-333's default moves to the new one once (T-0400);
            // the marker keeps a later "time,delta" chosen by hand.
            ConfigEntry<bool> moved = ctx.Config.Bind("Runs", "RunLineCheckpointsMoved", false,
                "Set once the checkpoint labels' old default (time,delta) was moved to the new one; leave it.");
            string next = MarkSpec.MoveOldDefault(_markFieldsCfg.Value, moved.Value);
            if (!moved.Value) moved.Value = true;
            if (next != _markFieldsCfg.Value)
            {
                _markFieldsCfg.Value = next;
                ctx.Log.LogInfo("Run lines: checkpoint labels moved from the old default to " + next + ".");
            }
            InitExtraLines(ctx);
            _ownLineLiveCfg = ctx.Config.Bind("Runs", "RunLineOwnLive", false,
                "Draw this run's line while a run is going (off: it is hidden while a run is going).");
            _keepDoneCfg = ctx.Config.Bind("Runs", "KeepFinishedRunLine", true,
                "Keep the line of the run just finished drawn after it ends, until the next run starts.");
            _keepFailedCfg = ctx.Config.Bind("Runs", "KeepFailedRunLine", true,
                "Keep the line of the last run that did not finish (a restart, abort or death), in red, until the next one fails.");
        }

        // --- the checkpoint markers' choice (T-0388; Data/MarkLabels) ---
        // One choice for the comparison line; T-0374 (several lines) adds a
        // per-line override on top of it. Parsed when the config text
        // changes, so reads cost nothing per frame.
        private MarkSpec _markSpec = new MarkSpec();   // the stored choice; _markDrawn (Limited) is what is drawn
        private string _markSpecRaw;
        private int _markSpecVer;
        private string _markKeepLabels = MarkSpec.Default;   // the fields to come back to from off / dots
        private string _markNoteText = "";
        private readonly GUIContent _markNote = new GUIContent("");
        private readonly GUIContent _markStatus = new GUIContent("");
        private Attempt _markStatusFor;
        private int _markStatusVer = -1, _markStatusCount = -1;
        private bool _markStatusUntimed;
        private readonly List<string> _markChans = new List<string>();
        private readonly List<GUIContent> _markChanLabels = new List<GUIContent>();
        private Attempt _markChansFor;
        private int _markChansVer = -1;
        private readonly List<string> _markItems = new List<string>();
        private readonly List<GUIContent> _markItemLabels = new List<GUIContent>();
        private bool _markItemsOpen;
        // The open items list scrolls by whole rows with the flat bar (Core/BlockFrame, T-0775).
        private readonly BlockFrame _markItemsFrame = new BlockFrame();
        private const int MarkItemsBarId = 0x5e7c;
        private float _markItemsH = 22f;            // the open list's height, last frame
        private const float MarkItemsMaxH = 3 * 22f; // at most three rows, then it scrolls
        private readonly GUIContent _markItemsFold = new GUIContent("");
        /// A stat toggle's tip: what the label prints and the rule behind it (T-0408).
        private static string MarkChannelTip(string channel)
        {
            string name = MarkSpec.StatName(channel);
            string tip = "Adds \"" + name + " N\" to the label: the comparison run's " + name.ToLowerInvariant()
                       + " as recorded at the checkpoint, to one decimal. Left off a checkpoint the run recorded no value for.";
            if (string.Equals(channel, "Armor", System.StringComparison.OrdinalIgnoreCase))
                tip += " Also left off while it is 0, so a run with no armor shows none.";
            return tip;
        }

        private static readonly GUIContent TipMarks = new GUIContent(
            "What the comparison line's checkpoint dots show: nothing, only the dots, or the dots with a label of the fields you pick.");
        private static readonly GUIContent TipMarkTime = new GUIContent("The comparison run's time at the checkpoint.");
        private static readonly GUIContent TipMarkDelta = new GUIContent("The time against it, once the run is past the checkpoint (green ahead, red behind).");
        private static readonly GUIContent TipMarkSegment = new GUIContent("How long the comparison run took from the checkpoint before to this one.");
        private static readonly GUIContent TipMarkSpeed = new GUIContent("The comparison run's speed at the checkpoint.");
        private readonly List<GUIContent> _markChanTips = new List<GUIContent>();
        private static readonly GUIContent TipMarkItemsNone = new GUIContent("No Items fold: the comparison run held no items.");
        private static readonly GUIContent TipMarkItem = new GUIContent("How many of this item the comparison run held at the checkpoint.");
        private static readonly GUIContent TipMarkItems = new GUIContent("Item counts for the label: every item the comparison run held.");

        private static readonly GUIContent TipMarkWrap = new GUIContent("Off: the label is one line. On: Line (time, delta, segment, speed), Stats and Items each get their own line.");
        private static readonly GUIContent TipMarkJoinStats = new GUIContent("Put the stats on the line above instead of a line of their own.");
        private static readonly GUIContent TipMarkJoinItems = new GUIContent("Put the item counts on the line above instead of a line of their own.");

        /// What the checkpoint labels draw: the stored spec cut to the mock's fields (T-0901, MarkSpec.Limited).
        private MarkSpec MarkDrawn { get { MarkSpec s = MarkSettings; return _markDrawn ?? s.Limited(ViewsMock.ShowLabelExtras); } }
        private MarkSpec _markDrawn;

        private MarkSpec MarkSettings
        {
            get
            {
                string v = _markFieldsCfg == null ? null : _markFieldsCfg.Value;
                if (!string.Equals(v, _markSpecRaw))
                {
                    _markSpecRaw = v;
                    _markSpec = MarkSpec.Parse(v);
                    _markDrawn = _markSpec.Limited(ViewsMock.ShowLabelExtras);
                    _markSpecVer++;
                    _markNoteText = "";
                }
                return _markSpec;
            }
        }

        private void SetMarkSpec(MarkSpec next)
        {
            MarkSpec was = MarkSettings;
            if (was.Labels) _markKeepLabels = was.Serialize();
            string text = next.Serialize();
            _markFieldsCfg.Value = text;
            Ctx.Log.LogInfo("Run lines: checkpoint markers set to " + text + ".");
        }

        private void SetMarkMode(MarkSpec.Kind mode)
        {
            string text = mode == MarkSpec.Kind.Labels ? _markKeepLabels : (mode == MarkSpec.Kind.Off ? "off" : "dot");
            SetMarkSpec(MarkSpec.Parse(text));
        }

        private void SetLineBehind(int i)
        {
            _lineBehindCfg.Value = BehindNames[i];
            Ctx.Log.LogInfo("Run lines: behind things set to " + BehindNames[i] + ".");
        }

        private void SetLineBySpeed(bool on)
        {
            _lineBySpeedCfg.Value = on;
            Ctx.Log.LogInfo("Run lines: comparison colour set to " + (on ? "by speed" : "one colour") + ".");
        }

        /// The speed gradient as a bar in the Colour row (the mock: a rainbow bar left of ONE / BY SPEED, T-0901):
        /// the buckets slow to fast; its hover hint holds the comparison run's slowest and fastest speed.
        private void DrawSpeedBar(Rect r, bool off)
        {
            float min = _speedLo, max = _speedHi;
            if (min != _legendMin || max != _legendMax)
            {
                _legendMin = min; _legendMax = max;
                _speedLegend.text = _referenceLine.Count < 2 ? "No comparison run yet."
                    : "slow " + min.ToString("0.0") + " m/s  -  fast " + max.ToString("0.0") + " m/s (the line's 5th to 95th percentile)";
            }
            int n = ForestOverlay.Data.SpeedRamp.Buckets;
            float cell = r.width / n;
            Color keep = GUI.color;
            for (int i = 0; i < n; i++)
            {
                float cr, cg, cb;
                ForestOverlay.Data.SpeedRamp.Colour(i, out cr, out cg, out cb);
                GUI.color = new Color(cr, cg, cb, keep.a * (off ? 0.35f : 1f));
                WinPx.DrawTexture(new Rect(r.x + i * cell, r.y, cell + 0.5f, r.height), Texture2D.whiteTexture);
            }
            GUI.color = keep;
            UiKit.Hint(r, _speedLegend);
        }

        private void FlushLineOptions()
        {
            if (_lineWriteAt <= 0f || Time.unscaledTime < _lineWriteAt) return;
            _lineWriteAt = 0f;
            if (_lineOpacityNow >= 0f) { _lineOpacity.Value = _lineOpacityNow; _lineOpacityNow = -1f; }
            if (_lineAheadNow >= 0f) { _lineAhead.Value = _lineAheadNow; _lineAheadNow = -1f; }
            if (_replayOpacityNow >= 0f) { _replayOpacity.Value = _replayOpacityNow; _replayOpacityNow = -1f; }
            if (_lineWidthNow >= 0f) { _lineWidth.Value = _lineWidthNow; _lineWidthNow = -1f; }
        }

        /// Stats the labels can show: the short list (MarkSpec.Stats), then
        /// any chosen one outside it (so it can still be switched off);
        /// items: the comparison run's, then any chosen one it lacks.
        /// Rebuilt when the run or the choice changes.
        private void RefreshMarkChannels(MarkSpec sp)
        {
            if (ReferenceEquals(_markChansFor, _timer.ReferenceAttempt) && _markChansVer == _markSpecVer) return;
            _markChansFor = _timer.ReferenceAttempt;
            _markChansVer = _markSpecVer;
            _markChans.Clear();
            _markChanLabels.Clear();
            for (int i = 0; i < MarkSpec.Stats.Length; i++) _markChans.Add(MarkSpec.Stats[i]);
            for (int i = 0; i < sp.Channels.Count; i++)
            {
                bool have = false;
                for (int j = 0; j < _markChans.Count; j++)
                    if (string.Equals(_markChans[j], sp.Channels[i], System.StringComparison.OrdinalIgnoreCase)) have = true;
                if (!have) _markChans.Add(sp.Channels[i]);
            }
            _markChanTips.Clear();
            for (int i = 0; i < _markChans.Count; i++)
            {
                _markChanLabels.Add(new GUIContent(MarkSpec.StatName(_markChans[i]).ToUpperInvariant()));
                _markChanTips.Add(new GUIContent(MarkChannelTip(_markChans[i])));
            }

            MarkLabels.ItemNames(_timer.ReferenceAttempt, _markItems);
            for (int i = 0; i < sp.Items.Count; i++)
                if (_markItems.IndexOf(sp.Items[i]) < 0) _markItems.Add(sp.Items[i]);
            _markItemLabels.Clear();
            for (int i = 0; i < _markItems.Count; i++) _markItemLabels.Add(new GUIContent(ItemWords.Say(_markItems[i]).ToUpperInvariant()));
            _markItemsFold.text = "Items (" + sp.Items.Count + " of " + _markItems.Count + " on the label)";
        }

    }
}
