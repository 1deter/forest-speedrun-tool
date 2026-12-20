using System;
using BepInEx.Logging;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // The version line on the title screen (T-0604): the HUD is hidden
    // there, and "FOREST OVERLAY V0.24.n" sits beside the game's build
    // number at the bottom right. The game's own menu draws it - it is a
    // copy of the game's "BUILD ID:" label (Game/TitleBuildLabel), so it
    // looks exactly like the build number and goes with the menu (a load,
    // leaving the title). This only drives it once a frame: shown or
    // hidden, one log line per title visit, one warning when the game has
    // no build number to copy.
    // ------------------------------------------------------------------
    public sealed class TitleLineView
    {
        private const float SayMissingAfter = 5f;

        private readonly ManualLogSource _log;
        private readonly string _version;
        private string _text, _textKey = "";
        private float _missingSince = -1f;
        private bool _saidMissing;
        private bool _off;   // an error turned the line off for this launch

        /// Lines made this launch: one per visit of the title screen (for a
        /// check over the bridge).
        public int Made;

        public TitleLineView(ManualLogSource log, string version)
        {
            _log = log;
            _version = version;
            _text = TitleLine.Text(version, "");
        }

        /// Once a frame; show = Data/HudGate.TitleLine. Never throws: an
        /// error removes the line and turns it off for the launch (one
        /// warning).
        public void Tick(bool show, string key)
        {
            if (_off) return;
            try
            {
                if (key == null) key = "";
                if (key != _textKey) { _textKey = key; _text = TitleLine.Text(_version, key); }   // a rebound key: built when it changes, never per frame
                bool made;
                bool there = TitleBuildLabel.Keep(_text, show, out made);
                if (made)
                {
                    Made++;
                    _log.LogInfo("TitleLine: beside the game's build number, drawn by the game's menu (title visit " + Made + ")");
                }
                if (there) _missingSince = -1f;
                else Missing();
            }
            catch (Exception ex)
            {
                _off = true;
                TitleBuildLabel.Drop();
                _log.LogWarning("TitleLine: off for this launch after an error: " + ex.Message);
            }
        }

        // No build number to copy: said once, when the title screen has been
        // up a while and never had the line (a game update; after a line a
        // load is it - the menu is gone then and the line with it).
        private void Missing()
        {
            if (_saidMissing || Made > 0 || !PlayerRef.AtTitleScreen) { _missingSince = -1f; return; }
            if (_missingSince < 0f) { _missingSince = Time.unscaledTime; return; }
            if (Time.unscaledTime - _missingSince < SayMissingAfter) return;
            _saidMissing = true;
            _log.LogWarning("TitleLine: the game's build number was not found (" + TitleBuildLabel.Resolve() +
                            ") - no version line on the title screen");
        }
    }
}
