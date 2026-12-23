using System;
using System.Collections.Generic;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The runner's own edited spots that the website does not have yet
    // (T-1321; author, 2026-12-22: a spot updates by itself, no UPDATE).
    // Kept by id in uploads/changed-spots.txt, one a line, so an edit made
    // offline or just before closing the game goes next time. Which of them
    // are the website's business is Step's answer: only a spot that is
    // there already and is the runner's own is ever sent - one that was
    // never shared stays here (author, 2026-10-10).
    // ------------------------------------------------------------------
    public enum SpotEditStep
    {
        /// Look again later.
        Wait,
        /// The website's list has to be read again first.
        AskList,
        /// Nothing of it goes to the website: forget the mark.
        Drop,
        Send,
    }

    public sealed class SpotEdits
    {
        /// An edit goes once the spot has been left alone this long.
        public const float Quiet = 10f;

        private readonly List<string> _ids = new List<string>();
        private readonly List<float> _at = new List<float>();

        public int Count { get { return _ids.Count; } }
        public string IdAt(int i) { return _ids[i]; }
        public float EditedAt(int i) { return _at[i]; }

        /// `id` was edited at `now`; true when it was not marked before (the file is written then only).
        public bool Mark(string id, float now)
        {
            if (string.IsNullOrEmpty(id)) return false;
            int i = IndexOf(id);
            if (i >= 0) { _at[i] = now; return false; }
            _ids.Add(id);
            _at.Add(now);
            return true;
        }

        public bool Has(string id) { return IndexOf(id) >= 0; }

        public bool Remove(string id)
        {
            int i = IndexOf(id);
            if (i < 0) return false;
            _ids.RemoveAt(i);
            _at.RemoveAt(i);
            return true;
        }

        private int IndexOf(string id)
        {
            for (int i = 0; i < _ids.Count; i++)
                if (string.Equals(_ids[i], id, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        public string Text()
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < _ids.Count; i++) sb.Append(_ids[i]).Append('\n');
            return sb.ToString();
        }

        /// The last session's marks: edited before anything of this one, whose own marks stay as they are.
        public void Load(string text)
        {
            string[] lines = (text ?? "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
                if (!Has(lines[i].Trim())) Mark(lines[i].Trim(), float.NegativeInfinity);
        }

        /// What to do now with an edited spot.
        /// `here`: it is still in the runner's list, timed. `settled`: saved and not being edited.
        /// `editedAt`: its last edit, or the last upload if later (a list asked for before that may miss the
        /// spot). `canSend`: sending is on and the website knows this install.
        /// `listAt`: when the website's list was last asked for, NaN for never; `site`: its entry there.
        public static SpotEditStep Step(bool here, bool settled, bool canSend, float now, float editedAt,
                                        float listAt, SiteSpot site, string runnerId)
        {
            if (now - editedAt < Quiet || !settled) return SpotEditStep.Wait;
            if (!here) return SpotEditStep.Drop;
            if (!canSend) return SpotEditStep.Wait;
            if (float.IsNaN(listAt)) return SpotEditStep.AskList;
            // not listed: it may have been put there since the list was read
            if (site == null) return listAt > editedAt ? SpotEditStep.Drop : SpotEditStep.AskList;
            return SiteSpots.IsOwner(site, runnerId) ? SpotEditStep.Send : SpotEditStep.Drop;
        }
    }
}
