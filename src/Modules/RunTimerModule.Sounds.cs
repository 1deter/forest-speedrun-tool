using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Timed spot sounds (T-1055; decisions.md *Timed spot sounds*, author
    // 2026-12-21): one row, off by default. A checkpoint and a finish play
    // the game's short success sound, a finish that is a new best its
    // longer one (Game/UiSound). None while a TAS replay plays the run; a
    // replay reads no triggers, so it plays none. Off, nothing is bound or played.
    // A checkpoint's sound waits a moment (SpotSounds.CheckpointDue): when
    // the last checkpoint and the finish land together, the finish's plays
    // alone, not both at twice the level (tester, 2026-12-22).
    // ------------------------------------------------------------------
    public sealed partial class RunTimerModule
    {
        private ConfigEntry<bool> _soundsCfg;
        private bool _cpSoundPending;
        private int _cpSoundFrame;
        private float _cpSoundAt;

        private void InitSounds(ModuleContext ctx)
        {
            _soundsCfg = ctx.Config.Bind("Runs", "SegmentSounds", false,
                "Off by default: a short sound on a timed run's checkpoint and finish, a different one on a new best (the game's own sounds, at its volume).");
        }

        private void DeclareSoundsRow(SettingsRegistry s)
        {
            s.Tick(this, SettingGroups.TimerLayout, 80, "edit.timer.sounds", "Sounds at checkpoints and the finish", _soundsCfg)
                .Rows(MenuRows.SideRow).OfFeature(Feature.None);
        }

        /// A checkpoint's sound, played by TickSounds unless a finish comes first.
        private void CheckpointSound()
        {
            _cpSoundPending = true;
            _cpSoundFrame = Time.frameCount;
            _cpSoundAt = Time.unscaledTime;
        }

        /// A finish's sound: a checkpoint's still waiting is dropped.
        private void FinishSound(string path)
        {
            _cpSoundPending = false;
            PlaySound(path);
        }

        private void TickSounds()
        {
            if (!_cpSoundPending || !SpotSounds.CheckpointDue(Time.frameCount - _cpSoundFrame, Time.unscaledTime - _cpSoundAt)) return;
            _cpSoundPending = false;
            PlaySound(UiSound.Checkpoint);
        }

        private void PlaySound(string path)
        {
            if (_soundsCfg == null || !_soundsCfg.Value || !Ctx.Player.Found || _l.NotRunnersRun) return;   // not a TAS replay's (checker)
            UiSound.Play(path, Ctx.Player.Transform.position, Ctx.Log);
        }
    }
}
