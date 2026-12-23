using System.Collections;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // The runs sent to speedrun.com, asked about once at the game's start, and what came of them as a notice on
    // the title screen, never in a run (T-1034; Data/SrcAlerts). It comes with the key, no setting of its own.
    public sealed partial class SrcSendModule
    {
        private bool _startAsked, _alertsDue;

        private void TickAlerts()
        {
            if (!_startAsked)
            {
                if (!PlayerRef.AtTitleScreen) return;
                _startAsked = true;
                if (!KeySaved) return;
                List<SentRun> ask = SrcAlerts.ToRead(_sent);
                if (ask.Count == 0 || !Ctx.Network.AtStartup.Value) { _alertsDue = true; return; }
                Ctx.Log.LogInfo("SrcSend: asking speedrun.com how " + ask.Count + " sent run" + (ask.Count == 1 ? " stands." : "s stand."));
                Ctx.Runner.StartCoroutine(ReadAtStart(ask));
                return;
            }
            if (!_alertsDue || !PlayerRef.AtTitleScreen || Ctx.Run.AttemptOpen || Ctx.Notice == null || Ctx.Notice.Held) return;
            _alertsDue = false;
            ShowAlerts();
        }

        private IEnumerator ReadAtStart(List<SentRun> ask)
        {
            for (int i = 0; i < ask.Count; i++)
            {
                while (_statusBusy) yield return null;   // the Runs tab's own read
                if (ask[i].Status == SrcSend.Deleted || _sending.Contains(ask[i].AttemptId)) continue;
                _statusBusy = true;
                ask[i].CheckedMs = NowMs();
                yield return Ctx.Runner.StartCoroutine(ReadStatus(ask[i], false));
            }
            _alertsDue = true;
        }

        private void ShowAlerts()
        {
            SrcAlerts.Alert ok = SrcAlerts.Of(_sent, SrcSend.Verified, null, false);
            if (ok != null)
            {
                Ctx.Notice.Show(NoticeKind.Happened, ok.What, ok.Why);
                for (int i = 0; i < ok.Runs.Count; i++) ok.Runs[i].Told = true;   // once
                SaveSent();
                Ctx.Log.LogInfo("SrcSend: notice - " + ok.What + " " + ok.Why);
            }
            // the key opens the Runs tab on the run, and the notice comes back until it was opened there
            RunsTabModule tab = Host.Find<RunsTabModule>();
            bool hasTab = tab != null && Host.Tabs().Contains(tab);
            SrcAlerts.Alert no = hasTab ? SrcAlerts.Of(_sent, SrcSend.Rejected, tab.CanShowSent, false) : null;
            bool key = no != null;
            // no Runs tab (the practice file), uploads off, or a run whose category is not known: no key that leads
            // nowhere, the moderator's reason instead, once
            if (!key) no = SrcAlerts.Of(_sent, SrcSend.Rejected, null, true);
            if (no == null) return;
            if (key) Ctx.Notice.ShowAt(NoticeKind.Waits, no.What, no.Why, RunsTabModule.TabId, "Runs", -1, no.Runs[no.Runs.Count - 1].AttemptId);
            else
            {
                Ctx.Notice.Show(NoticeKind.Waits, no.What, no.Why);
                for (int i = 0; i < no.Runs.Count; i++) no.Runs[i].Told = true;
                SaveSent();
            }
            Ctx.Log.LogInfo("SrcSend: notice - " + no.What + " " + no.Why);
        }

        /// The runner opened this sent run in the Runs tab: a rejected one is known now, its notice does not come back.
        public void Opened(SentRun r)
        {
            if (r == null || r.Told || r.Status != SrcSend.Rejected) return;
            r.Told = true;
            SaveSent();
        }
    }
}
