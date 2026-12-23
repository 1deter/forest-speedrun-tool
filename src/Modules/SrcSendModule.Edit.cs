using System.Collections;
using System.Text;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // A sent run taken off speedrun.com (T-1033) and sent again with another link (T-1037); the order and
    // the answers: Data/SrcEdit. The box's part of it: SrcSendModule.Box.
    public sealed partial class SrcSendModule
    {
        /// The Runs tab's EDIT on a run that waits: the box the send ended in.
        public bool CanEdit(string source, bool valid, SentRun sent)
        {
            return sent != null && sent.Status == SrcSend.Waiting && Offers(source, valid);
        }

        private void AskDelete()
        {
            if (!_box.AskDelete()) return;
            Ctx.Log.LogInfo("SrcSend: DEL - asking before the delete.");
        }

        private void Delete()
        {
            if (_run == null) return;
            if (!KeySaved) { ToSettings(); return; }
            if (!_box.BeginDelete()) return;
            if (_box.Video.Length > 0 && SentRuns.KeepLink(_sent, _run.AttemptId, _box.Video)) SaveSent();   // the link in the box is the next send's
            Ctx.Log.LogInfo("SrcSend: deleting " + _run.Category + " " + _run.Time + " from speedrun.com.");
            _sending.Add(_run.AttemptId);
            Ctx.Runner.StartCoroutine(DeleteNow(_run, _key.Value));
        }

        private IEnumerator DeleteNow(RunToSend run, string key)
        {
            SentRun old = SentOf(run.AttemptId);
            SrcSend.Answer a = new SrcSend.Answer { Kind = SrcSend.Outcome.Deleted };   // no record: a status read found it gone
            if (old != null)
                yield return Ctx.Runner.StartCoroutine(TakeDown(old, old.LinkNext, key, delegate(SrcSend.Answer d) { a = d; }));
            _sending.Remove(run.AttemptId);
            if (ReferenceEquals(run, _run)) _box.DeleteAnswered(a);
            if (a.Kind != SrcSend.Outcome.Deleted) Ctx.Log.LogWarning("SrcSend: not deleted - " + a.Reason + ".");
            if (a.Kind == SrcSend.Outcome.KeyBad) DropKey();
        }

        // Run `old` off speedrun.com, its state read first: a verified run is never deleted. `next`: the link
        // the next send starts with, written with "deleted" before the caller goes on.
        private IEnumerator TakeDown(SentRun old, string next, string key, System.Action<SrcSend.Answer> done)
        {
            long code = 0; string body = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", SrcSend.RunUrl(old.SrcRunId), null, null, null, Timeout,
                delegate(long c, string b, string e) { code = c; body = b; }));
            string status, reason;
            SrcSend.Answer a = SrcEdit.Before(old.SrcRunId, code, body, out status, out reason);
            if (a == null || a.Kind == SrcSend.Outcome.Verified) Stands(old, status, reason, body, true);
            if (a == null)
            {
                code = 0; body = null;
                yield return Ctx.Runner.StartCoroutine(WebRequest.Send("DELETE", SrcSend.RunUrl(old.SrcRunId), null, null, null, Timeout,
                    new[] { SrcSend.KeyHeader, key }, null, delegate(long c, string b, string e, string h) { code = c; body = b; }));
                a = SrcEdit.ReadDelete(code, body);
            }
            if (a.Kind == SrcSend.Outcome.Deleted) Forget(old, next);
            done(a);
        }

        // The run is off speedrun.com: not sent, and its link kept for the next send.
        private void Forget(SentRun r, string next)
        {
            r.Status = SrcSend.Deleted;
            r.Reason = "";
            r.Video = next;
            r.Next = "";
            SaveSent();
            Ctx.Log.LogInfo("SrcSend: run " + r.SrcRunId + " is no longer on speedrun.com; it can be sent again.");
        }

        // A run's state as just read (`body`). `shown`: where the runner sees it, so VERIFIED needs no notice
        // (a rejected run is known once it is opened, Opened).
        private void Stands(SentRun r, string status, string reason, string body, bool shown)
        {
            r.CheckedMs = NowMs();
            bool changed = status != r.Status || reason != r.Reason;
            r.Status = status;
            r.Reason = reason;
            if (status == SrcSend.Verified)
            {
                long listed = SrcAlerts.ListedMs(body);   // a moderator may have retimed it
                if (listed > 0) r.TimerMs = listed;
                if (shown) r.Told = true;
            }
            else if (changed) r.Told = false;
            SaveSent();
            if (changed) Ctx.Log.LogInfo("SrcSend: run " + r.SrcRunId + " on speedrun.com is now " + status + (reason.Length > 0 ? " - " + reason : "") + ".");
        }

        // A key speedrun.com no longer takes is dropped, so Settings and a restart say so (checker, T-1010).
        private void DropKey()
        {
            if (!KeySaved) return;
            _key.Value = "";
            _keyState = KeyState.Refused;
            Ctx.Log.LogInfo("SrcSend: the key speedrun.com refused was removed from this PC.");
        }

#if DEV
        // The stand-in for speedrun.com (scripts/fake-src.py): a test sends and deletes nothing real.
        private void ReadStandIn(ModuleContext ctx)
        {
            string at = ctx.Config.Bind(NetworkSwitches.Section, "DevSrcApiUrl", "",
                "Dev build only: send every speedrun.com API request to this address on this PC instead (scripts/fake-src.py, " +
                "http://127.0.0.1:8767). Empty = speedrun.com.").Value;
            string why;
            if (!SrcSend.UseStandIn(at, out why)) Ctx.Log.LogWarning("SrcSend: Network.DevSrcApiUrl ignored (" + why + ") - speedrun.com used.");
            else if (SrcSend.Api != SrcSend.RealApi) Ctx.Log.LogInfo("SrcSend: Dev override - speedrun.com requests go to " + SrcSend.Api + " (Network.DevSrcApiUrl).");
        }
#endif
    }
}
