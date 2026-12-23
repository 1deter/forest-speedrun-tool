using System;
using System.IO;
using System.Text;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The runner's own spots on the website follow their edits (T-1321;
    // author, 2026-12-22): no UPDATE to press. Practice says which spot was
    // edited; once it is saved, left alone and no clock runs, the spot goes
    // to the upload queue. Which ones go: Data/SpotEdits. And what the queue
    // sent or deleted shows here: the list and the picked spot's times are
    // read again.
    // ------------------------------------------------------------------
    public sealed partial class CommunityModule
    {
        private const float SendLook = 2f;
        private readonly SpotEdits _edits = new SpotEdits();
        private float _sendNext;
        private int _uploadsSeen;
        private float _sentAt = float.NegativeInfinity;   // a list asked for before this may miss the spot

        private string EditsPath { get { return Path.Combine(Path.Combine(Ctx.ConfigDirectory, "uploads"), "changed-spots.txt"); } }

        private bool _editsUnread;   // the file is there but could not be read: read before it is written over

        private void LoadEdits()
        {
            _editsUnread = false;
            try
            {
                SafeFile.Recover(EditsPath);
                if (File.Exists(EditsPath)) _edits.Load(File.ReadAllText(EditsPath));
            }
            catch (Exception ex) { _editsUnread = true; Ctx.Log.LogWarning("Website spots: changed-spots.txt unreadable: " + ex.Message); }
        }

        private void SaveEdits()
        {
            if (_editsUnread) { LoadEdits(); if (_editsUnread) return; }
            try
            {
                if (_edits.Count == 0) { if (File.Exists(EditsPath)) File.Delete(EditsPath); return; }
                Directory.CreateDirectory(Path.GetDirectoryName(EditsPath));
                SafeFile.WriteAllText(EditsPath, _edits.Text(), new UTF8Encoding(false));
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Website spots: changed-spots.txt not written: " + ex.Message); }
        }

        /// One of the runner's own spots was edited (Practice's Touch: every step of a drag, so the
        /// file is written for the first only).
        public void SpotEdited(string id)
        {
            if (_edits.Mark(id, Time.unscaledTime)) SaveEdits();
        }

        /// The spot has edits that have not gone to the website.
        public bool HasEdits(string id) { return _edits.Has(id); }

        public override void Tick()
        {
            RunUploadModule up = _upload;
            if (up == null) return;
            if (up.SentCount != _uploadsSeen) { _uploadsSeen = up.SentCount; _sentAt = Time.unscaledTime; WebChanged(); }
            if (_edits.Count == 0 || Time.unscaledTime < _sendNext) return;
            _sendNext = Time.unscaledTime + SendLook;
            if (Ctx.Perf.AnyActive) return;   // a clock runs: no file work now
            PracticeModule practice = Host.Find<PracticeModule>();
            if (practice == null) return;
            for (int i = 0; i < _edits.Count; i++)
            {
                string id = _edits.IdAt(i);
                Segment own = practice.OwnById(id);
                SpotEditStep step = SpotEdits.Step(own != null && own.IsTimed, own == null || !practice.IsBeingEdited(own),
                                                   up.SendOn && up.CanSignIn, Time.unscaledTime,
                                                   Mathf.Max(_edits.EditedAt(i), _sentAt), _webLoaded ? _webReadAt : float.NaN, WebSpotById(id), RunnerId());
                if (step == SpotEditStep.Wait) continue;
                if (step == SpotEditStep.AskList) { WebEnsureFresh(); continue; }
                if (own != null && up.PendingFor(id) > 0) continue;   // its runs first: one may be what puts it there (a folder listing, so last)
                if (step == SpotEditStep.Send && !up.EnqueueSpot(own)) { _sendNext = Time.unscaledTime + 60f; return; }
                _edits.Remove(id);
                SaveEdits();
                return;
            }
        }

        /// The website has something new of this runner: the list and the times shown are asked for again.
        private void WebChanged()
        {
            WebInvalidate();
            foreach (WebDetail d in _details.Values) d.At = float.NegativeInfinity;
        }

        /// The runner's spot was taken off the website: its row goes now, not at the next read.
        private void WebGone(string id)
        {
            if (_edits.Remove(id)) SaveEdits();
            _details.Remove(id);
            for (int i = WebSpots.Count - 1; i >= 0; i--)
                if (string.Equals(WebSpots[i].Spot.Id, id, StringComparison.OrdinalIgnoreCase)) WebSpots.RemoveAt(i);
            WebRelabel();
            WebInvalidate();
        }
    }
}
