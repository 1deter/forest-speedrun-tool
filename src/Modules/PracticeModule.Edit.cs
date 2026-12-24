using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The Practice tab's EDIT frame, stage 2 of T-0762 (mock
    // docs/mocks/T-0712-practice.html rev 9: edit, runedit, cp, cpitem,
    // cpevent, cmp, save, new2; docs/ui-pass.md 8.1 and the closing review).
    // The old editor, restyled on the kit (Core/MenuRows) and moved here:
    //
    //   EDIT                                    DUPLICATE  DELETE   (DELETE asks)
    //   Name, Group (typed, TAB completes), Start (SAVE HERE asks before
    //   replacing), Compare to, Auto-restart, On the site
    //   TIMED (tick)  Clock (FIRST INPUT / ITEM / EVENT), the checkpoints
    //   (ITEM / EVENT, no KEY since T-1356; a click opens one: its kind, its item or event,
    //   its split name, order, hide), End, + Checkpoint, Checkpoint states,
    //   Zones (the world editor). T-1340 (author, 2026-12-22): a zone is
    //   drawn in the world editor and has no fields here, a new spot's clock
    //   starts on the first input, timing on a key is the free timer's,
    //   and an item split is the item alone (Data/TriggerKinds).
    //   MORE  what the mock has no row for and no decision cuts (stage 3): the spawn
    //   coordinates, the cave, delete the start, how it loads (quick / full), keep
    //   loaded, a link to the spot on the website, the notes (Dev build).
    //   Cut in stage 3: Go and Here (Restart is the one action; SAVE HERE moves the
    //   spawn), the start's own Restart, the Share block's Export / Open folder /
    //   upload / delete (the On the site row), file import.
    //
    // Behaviour is the old editor's: every config binding and every write is
    // the one it was (Touch, the autosave, SetSpawnHere, CaptureStartState,
    // ToggleTimed). New: removals ask in the one confirm box (Core/ConfirmBox),
    // a spot is made by typing its name in Find and pressing ENTER.
    // Nothing is built per frame: texts are cached GUIContent.
    // ------------------------------------------------------------------
    public sealed partial class PracticeModule
    {
        // --- the one confirm box ----------------------------------------------------
        private readonly ConfirmBox _confirm = new ConfirmBox();

        /// Asks before a removal; `yes` runs on ENTER or a click on the action.
        private void Ask(string title, string what, string action, Action yes)
        {
            if (_confirm.Open)
            {
                Ctx.Log.LogInfo("Practice: asked '" + title + "' while '" + _confirm.Title + "' is open, ignored.");
                return;
            }
            MenuRows.CancelTyping();
            _confirm.OnBack = CloseAsk;
            _confirm.Show(title, what, action, yes);
            Ctx.Log.LogInfo("Practice: asked '" + title + "' (" + what + ").");
        }

        /// False while the confirm box is open: every control in the tab's body is dead under it.
        private bool Live { get { return !_confirm.Open; } }

        private void CloseAsk()
        {
            string title = _confirm.Title;
            if (_confirm.Back()) Ctx.Log.LogInfo("Practice: '" + title + "' answered BACK, nothing changed.");
        }

        // --- typing creation: Find, a name nothing matches, ENTER ------------------------
        private bool _groupOpenNext;

        private void CreateFromFind(string typed)
        {
            string name = (typed ?? "").Trim();
            List<string> names = new List<string>(_library.All.Count);
            for (int i = 0; i < _library.All.Count; i++) names.Add(_library.All[i].Name);
            if (!SpotFind.EnterCreates(name, _entryCount, names)) return;

            Segment s = CreateNew(name);
            if (s == null) return;   // the status says why
            _filter = "";
            _findFrom = "";
            _finding = false;
            RebuildVisible();
            _groupOpenNext = true;   // the group is typed next (EDIT opens its list)
            _status = "";   // the open Group list is the prompt (T-1068)
            Ctx.Log.LogInfo("Practice: made '" + s.Id + "' here from the find line ('" + name + "').");
        }

        // --- the frame ---------------------------------------------------------------------
        private static readonly GUIContent DuplicateAct = new GUIContent("DUPLICATE"), DeleteAct = new GUIContent("DELETE");
        private static readonly GUIContent NameText = new GUIContent("Name"), StartText = new GUIContent("Start"), SplitNameText = new GUIContent("Split name"),
                                           KindText = new GUIContent("Kind"), HiddenText = new GUIContent("Hidden in runs"), OrderText = new GUIContent("Order"),
                                           ClockText = new GUIContent("Clock"), OnSiteText = new GUIContent("On the site"), ZonesRowText = new GUIContent("Zones"),
                                           NameEndText = new GUIContent("End"), AddCheckpointText = new GUIContent("+  Checkpoint"),
                                           EditInWorldWord = new GUIContent("EDIT IN THE WORLD"), SaveHereWord = new GUIContent("SAVE HERE"),
                                           UpWord = new GUIContent("UP"), DownWord = new GUIContent("DOWN"), MoreHead = new GUIContent("MORE");
        private static readonly GUIContent KindZone = new GUIContent("ZONE"), KindItem = new GUIContent("ITEM"), KindEvent = new GUIContent("EVENT"),
                                           KindKey = new GUIContent("KEY"), KindNone = new GUIContent("NOT SET"), TagEnd = new GUIContent("END"),
                                           ClockFirstInput = new GUIContent("STARTS ON FIRST INPUT"), Cross = new GUIContent("\u00d7"),
                                           StartOfficial = new GUIContent("OFFICIAL"), StartSaved = new GUIContent("SAVED"),
                                           StartNone = new GUIContent("TELEPORT ONLY"), StartNewGame = new GUIContent("NEW GAME");
        private static readonly GUIContent KindFirstInput = new GUIContent("FIRST INPUT"), ZoneText = new GUIContent("Zone");
        // in TriggerKinds' order
        private static readonly GUIContent[] ClockKindWords = { KindFirstInput, KindItem, KindEvent };
        private static readonly GUIContent[] SplitKindWords = { KindItem, KindEvent };   // no KEY: T-1356

        private int _edOpen = int.MinValue;      // the open row: -2 clock, -3 end, 0.. a checkpoint, MinValue none
        private Segment _edFor;
        private bool _edMore;
        private bool _edFull;                    // the picked spot is a full run (name, group and start are the category's)
        private float _edFullAt;
        private readonly List<GUIContent> _edNames = new List<GUIContent>();
        private readonly GUIContent _edGroupShown = new GUIContent("");
        private readonly GUIContent _edNameShown = new GUIContent("");
        private const int NoRow = int.MinValue;

        /// Off the draw: the full-run flag of the picked spot (a file look) twice a second, and the run
        /// module's checkpoint-state files while EDIT shows.
        private void TickEdit()
        {
            if (_confirm.Open && !TabShowing) CloseAsk();
            if (!TabShowing || _runs == null) return;
            if (_confirm.Open == false && _selected != null && Time.unscaledTime >= _edFullAt)
            {
                _edFullAt = Time.unscaledTime + 0.5f;
                _edFull = IsFullRun(_selected);
            }
            if (_selected != null && !SegmentLibrary.IsCommunity(_selected)) _runs.TickEdit();
        }

        // The EDIT page's rows are the mock's 44 px rows (T-0896): the left column is the spot, the right one
        // what is timed (its TIMED heading is the pane's, beside the page words).
        internal static readonly RowLook EditLook = new RowLook(MenuRows.RowH, MenuRows.LabelSize, MenuRows.ValueSize);
        internal static readonly RowLook EditSubLook = new RowLook(MenuRows.RowH, MenuRows.ValueSize, MenuRows.ValueSize);

        private void EditSpotChanged(Segment s)
        {
            if (ReferenceEquals(s, _edFor)) return;
            _edFor = s;
            _editFrame.S.First = 0;   // another spot: the frame starts at its top (T-0825)
            _editFrameB.S.First = 0;
            _edOpen = NoRow;
            _zoneRowNote.text = "";
            _edFullAt = 0f;
            _edFull = false;
            _edNames.Clear();
        }

        /// The left column: Name, Group, Start, Compare to, Auto-restart, On the site. Its rows are
        /// declared (T-0957): this module's and the run module's, each at its place.
        private void DrawEditLeft(Rect area, Segment s)
        {
            EditSpotChanged(s);
            _edSpot = s;
            if (_runs != null) _runs.EditSpot = s;
            float cw = _editFrame.Begin(EditBarId, area, MenuRows.Black);
            Dropdown.BeginFrame();
            float ey = Ctx.Settings.DrawPageAt(SettingsPages.PracticeEditLeft, 0f, 0f, cw);
            _editFrame.End(ey + 40f);
        }

        /// The right column: the clock, the checkpoints, the end, + Checkpoint, Checkpoint states, Zones.
        private void DrawEditRight(Rect area, Segment s)
        {
            EditSpotChanged(s);
            _edSpot = s;
            if (_runs != null) _runs.EditSpot = s;
            float cw = _editFrameB.Begin(EditBarBId, area, MenuRows.Black);
            Dropdown.BeginFrame();
            float ey = Ctx.Settings.DrawPageAt(SettingsPages.PracticeEditRight, 0f, 0f, cw);
            _editFrameB.End(ey + 40f);
            // DELETE STATES was clicked in the run module's row: ask first
            if (_runs != null && _runs.TakeDeleteStatesAsked())
            {
                int n = _runs.CheckpointStateCount;
                Segment asked = s;
                Ask("Delete the checkpoint states?", n + (n == 1 ? " saved state." : " saved states."), "Delete",
                    delegate { _runs.DeleteCheckpointStatesNow(asked); });
            }
        }

        private Segment _edSpot;   // the edited spot: the scope of the EDIT page's rows

        private bool EditTimedShown()
        {
            Segment s = _edSpot;
            return s != null && Host.FeatureShown(ForestOverlay.Data.Feature.Timing) && (s.IsTimed || s.Start.IsSet || s.End.IsSet);
        }
        private bool EditOnSiteShown() { return _edSpot != null && MayBeOnSite(_edSpot, _edFull) && _upload != null; }

        /// The runner's own full run spot.
        private bool IsFullRun(Segment s) { return !SegmentLibrary.IsCommunity(s) && !string.IsNullOrEmpty(s.RunCategory) && IsRunSpot(s); }

        /// A full run, or a copy of one, is never On the site (T-0762): the row's test and `sendspot`'s.
        private static bool MayBeOnSite(Segment s, bool full) { return !full && s.CopyOfRun.Length == 0; }

        private bool EditMoreShown() { return _edSpot != null && PracticeMock.ShowMore; }
        private bool EditZonesShown() { return EditTimedShown() && ZoneEditorShown && _edSpot.IsTimed; }

        private void DeclareEditRows(SettingsRegistry s)
        {
            // Compare to and Auto-restart are the run module's rows, declared there, between Start and On the site
            s.Part(this, SettingGroups.SpotLeft, 10, "edit.spot.name", DrawNamePart).OfFeature(ForestOverlay.Data.Feature.None);
            s.Part(this, SettingGroups.SpotLeft, 20, "edit.spot.group", DrawGroupPart).OfFeature(ForestOverlay.Data.Feature.None);
            s.Part(this, SettingGroups.SpotLeft, 30, "edit.spot.start", DrawStartPart).OfFeature(ForestOverlay.Data.Feature.None);
            s.Part(this, SettingGroups.SpotLeft, 60, "edit.spot.onsite", DrawOnSitePart).OfFeature(ForestOverlay.Data.Feature.None).Shown(EditOnSiteShown);
            // what the mock has no row for (switched off, T-0896: PracticeMock.ShowMore)
            s.Part(this, SettingGroups.SpotLeft, 70, "edit.spot.more", DrawMorePart).OfFeature(ForestOverlay.Data.Feature.None).Shown(EditMoreShown);

            // Checkpoint states are the run module's, between + Checkpoint and Zones
            s.Part(this, SettingGroups.SpotRight, 10, "edit.spot.timed", DrawTimedPart).OfFeature(ForestOverlay.Data.Feature.None).Shown(EditTimedShown);
            s.Part(this, SettingGroups.SpotRight, 30, "edit.spot.zones", DrawZonesPart).OfFeature(ForestOverlay.Data.Feature.None).Shown(EditZonesShown);
            s.Part(this, SettingGroups.SpotRight, 40, "edit.spot.autosplit", DrawAutoSplitPart).OfFeature(ForestOverlay.Data.Feature.None).Shown(EditTimedShown);
        }

        private float DrawNamePart(float x, float y, float w)
        {
            Segment s = _edSpot;
            RowLook k = EditLook;
            string set;
            if (_edFull)
            {
                // read-only: the value's half of the row, cut with '...' (T-0942)
                CutInto(_edNameCut, _edNameShown, s.Name, Mathf.Max(0f, (w - k.Pad * 2f) * 0.55f - k.Edge), k.Label, true);
                MenuRows.ValueRow(x, ref y, w, k, NameText, _edNameShown, false, true, false);
            }
            else if (MenuRows.TextRow(x, ref y, w, k, NameText, s.Name, 60, false, out set) && set.Length > 0 && set != s.Name)
            {
                Rename(s, set);
            }
            return y;
        }

        private void Rename(Segment s, string name)
        {
            Ctx.Log.LogInfo("Practice: '" + s.Id + "' renamed to '" + name + "'.");
            s.Name = name;
            _regroupAt = Time.realtimeSinceStartup + 0.6f;
            Touch(s);
        }

        private float DrawGroupPart(float x, float y, float w) { return DrawGroupRow(y, w, EditLook, _edSpot, _edFull); }
        private float DrawStartPart(float x, float y, float w) { return DrawStartRow(y, w, EditLook, _edSpot, _edFull); }
        private float DrawOnSitePart(float x, float y, float w) { return DrawOnSiteRow(y, w, EditLook, _edSpot); }
        private float DrawMorePart(float x, float y, float w) { return DrawMore(y, w, EditLook, _edSpot); }
        private float DrawTimedPart(float x, float y, float w) { return DrawTimedRows(y, w, EditSubLook, _edSpot); }
        private float DrawAutoSplitPart(float x, float y, float w) { return DrawAutoSplit(y, w, _edSpot); }

        // the zones, in the world editor
        private float DrawZonesPart(float x, float y, float cw)
        {
            RowLook k = EditSubLook;
            if (_zoneEditor == null) _zoneEditor = Host.Find<ZoneEditorModule>();
            if (_zoneEditor != null && MenuRows.ActionRow(0f, ref y, cw, k, ZonesRowText, EditInWorldWord, true))
            {
                string why = _zoneEditor.Enter(_edSpot);
                _zoneEditorNote.text = why ?? "";
            }
            if (_zoneEditorNote.text.Length > 0) y += UiText.Draw(0f, y + 2f, cw, _zoneEditorNote) + 4f;
            return y;
        }

        // a click on TIMED: off removes the start, the end and the checkpoints, so it asks when any of them is set (T-0828)
        private void TickTimed(Segment s, bool timed)
        {
            if (timed && TimedTick.UntickAsks(s.Start.IsSet, s.End.IsSet, s.Checkpoints.Count))
            {
                Segment ask = s;
                Ask("Stop timing this spot?", TimedTick.Goes(s.Start.IsSet, s.End.IsSet, s.Checkpoints.Count), "Remove", delegate { ToggleTimed(ask, false); });
                return;
            }
            ToggleTimed(s, !timed);
        }

        private void AskDelete(Segment s)
        {
            Segment ask = s;
            int n = _attempts.CountFiles(s.Id);
            bool web = _community != null && _community.WebSpotById(s.Id) != null;
            // its attempts go too (author, 2026-12-17, T-0840), unless another spot here has the same id
            string data = SharesData(s) || n <= 0 ? "" : " with its " + n + (n == 1 ? " attempt" : " attempts") + " and golds";
            Ask("Delete this spot?", "'" + s.Name + "'" + data + "." + (web ? " The website's copy stays." : ""), "Delete",
                delegate { if (ReferenceEquals(_selected, ask)) { Delete(); _edFor = null; } });
        }

        // --- the group, typed in place ---------------------------------------------------------
        private float DrawGroupRow(float y, float cw, RowLook k, Segment s, bool locked)
        {
            if (locked)
            {
                if (!ReferenceEquals(_edGroupShown.text, s.Category)) _edGroupShown.text = s.Category ?? "";
                MenuRows.ValueRow(0f, ref y, cw, k, GroupText, _edGroupShown, false, true, false);
                return y;
            }
            if (_groupsFor != _library.All.Count || _groupDd.IsOpen == false && _groupsDirty) BuildGroups();
            _groupDd.Look(k.Value, 24f);
            _groupDd.FreeText = true;
            _groupDd.FreeTextHint = "Enter makes a new group";
            _groupDd.SetItems(_groupItems);
            _groupDd.MaxWidth = cw * 0.6f;
            if (_groupOpenNext) { _groupOpenNext = false; _groupDd.Open(); }   // a spot just made by typing: its group next
            MenuRows.RowLine(0f, y, cw);
            MenuRows.Text(new Rect(0f, y, cw * 0.4f, k.H), GroupText, k.Label, TextAnchor.MiddleLeft, _groupDd.LabelTint(MenuRows.White), false);
            int at = -1;
            for (int i = 0; i < _groupNames.Count; i++) if (SegmentLibrary.SameCategory(_groupNames[i], s.Category)) { at = i; break; }
            int p = _groupDd.Draw(new Rect(0f, y, cw, k.H), at, s.Category ?? "");
            string typed = _groupDd.TakeTyped();
            string to = p >= 0 && p < _groupNames.Count ? _groupNames[p] : typed;
            bool made = typed != null && typed.Length > 0;
            // letters that are an existing group's name (any case) keep that group's own spelling
            if (made)
                for (int i = 0; i < _groupNames.Count; i++)
                    if (SegmentLibrary.SameCategory(_groupNames[i], typed)) { to = _groupNames[i]; made = false; break; }
            // cleared: the group a spot saved with none loads into, never a blank heading
            if (to != null && to.Length == 0) to = SegmentFormat.DefaultGroup;
            if (to != null && !SegmentLibrary.SameCategory(to, s.Category))
            {
                s.Category = to;
                _groupsDirty = true;
                Ctx.Log.LogInfo("Practice: group picked - '" + to + "'" + (made ? " (new)" : "") + " on '" + s.Name + "'.");
                _regroupAt = Time.realtimeSinceStartup + 0.6f;
                Touch();
            }
            return y + _groupDd.Height;
        }

        // --- Start: one saved state --------------------------------------------------------------
        private float DrawStartRow(float y, float cw, RowLook k, Segment s, bool full)
        {
            if (_savestates != null && (!ReferenceEquals(_startStateFor, s) || _startStateForId != s.Id))
            {
                if (!ReferenceEquals(_startStateFor, s)) StartStatus("");
                RefreshStartStateLabel(s);
            }
            MenuRows.RowLine(0f, y, cw);
            MenuRows.Text(new Rect(0f, y, cw * 0.4f, k.H), StartText, k.Label, TextAnchor.MiddleLeft, MenuRows.White, false);
            GUIContent word = full ? StartOfficial : _stripHasState ? StartSaved : s.IsNewGameStart ? StartNewGame : StartNone;
            float right = cw - MenuRows.Inset;
            if (!full && _savestates != null)
            {
                float aw = MenuRows.ActionWidth(SaveHereWord, k.Value);
                bool can = !_savestates.Busy && s.Id.Length > 0;
                if (MenuRows.Action(new Rect(right - aw, y, aw, k.H), SaveHereWord, k.Value, can, TextAnchor.MiddleRight)) CaptureStartState(s);
                right -= aw + 14f;
            }
            // what is left beside the label: a narrow frame draws the value smaller, then cuts it (T-1049)
            float from = MenuRows.Width(StartText, k.Label, false) + 14f, room = Mathf.Max(0f, right - from);
            int size = k.Value;
            while (size > k.Value - 3 && MenuRows.Width(word, size, true) > room) size--;
            MenuRows.Text(new Rect(from, y, room, k.H), CutInto(_startCut, _startShown, word.text, room, size, true), size, TextAnchor.MiddleRight, full ? MenuRows.Faint : MenuRows.Grey, true);
            y += k.H;
            if (PracticeMock.ShowRowNotes && _startStateLabel.text.Length > 0) y += UiText.Note(0f, y + 2f, cw, _startStateLabel) + 2f;
            if (_startStatusLabel.text.Length > 0) y += UiText.Draw(0f, y + 2f, cw, _startStatusLabel) + 2f;
            return y;
        }

        // --- On the site -------------------------------------------------------------------------
        private float DrawOnSiteRow(float y, float cw, RowLook k, Segment s)
        {
            ShareFor(s);
            bool on = _community != null && _community.WebSpotById(s.Id) != null;
            if (MenuRows.TickRow(0f, ref y, cw, k, OnSiteText, on))
            {
                // on -> off takes it off the website (asks); off -> on sends its saved runs, which puts the spot there
                if (on) DeleteFromSite(s);
                else if (SpotUploadStatus.CanUploadSaved(s.Id.Length > 0 && !_unsaved.Contains(s), s.IsTimed, _siteSavedRuns)) UploadSaved(s);
                else _shareStatus.text = "Nothing to send yet: finish a timed run first.";
            }
            RefreshSiteStatus(s);
            // the tick is the answer once every queued run is up (check 23c): the queued line goes
            if (on && _sitePending == 0 && _shareQueued != null)
            {
                if (_shareStatus.text == _shareQueued) _shareStatus.text = "";
                _shareQueued = null;
            }
            if (PracticeMock.ShowRowNotes) y += UiText.Note(0f, y + 2f, cw, _siteStatus) + 2f;
            if (_shareStatus.text.Length > 0) y += UiText.Draw(0f, y + 2f, cw, _shareStatus) + 2f;
            return y;
        }

        // --- the timed rows ----------------------------------------------------------------------
        private float DrawTimedRows(float y, float cw, RowLook k, Segment s)
        {
            const float Ind = 0f;
            bool off = false;

            // the clock: the first input, an item or an event; a start zone is drawn in the world
            GUIContent clock = s.Start.IsFirstInput ? ClockFirstInput : KindOf(s.Start.Kind);
            // its kind small beside the name, as a checkpoint's (mock T-0712-practice; T-1359)
            int click = SubRow(0, Ind, ref y, cw - Ind, k, ClockText, clock, null, null, _edOpen == -2, false, off);
            if (click == 1) _edOpen = _edOpen == -2 ? NoRow : -2;
            if (_edOpen == -2) y = DrawTriggerEditor(y, cw, k, s, ref s.Start, -2, -1);

            // the checkpoints, in order
            for (int i = 0; i < s.Checkpoints.Count; i++)
            {
                while (_edNames.Count <= i) _edNames.Add(new GUIContent(""));
                string name = s.SplitName(i);
                if (!ReferenceEquals(_edNames[i].text, name)) _edNames[i].text = name;
                Trigger t = s.Checkpoints[i];
                click = SubRow(i + 2, Ind, ref y, cw - Ind, k, _edNames[i], KindOf(t.Kind), null, Cross, _edOpen == i, true, off);
                if (click == 2)
                {
                    Ctx.Log.LogInfo("Practice: checkpoint " + (i + 1) + " removed from '" + s.Name + "'.");
                    s.RemoveCheckpoint(i);
                    _edOpen = NoRow;
                    Touch();
                    break;
                }
                if (click == 1) _edOpen = _edOpen == i ? NoRow : i;
                if (_edOpen == i)
                {
                    y = DrawTriggerEditor(y, cw, k, s, ref t, i, i);
                    s.Checkpoints[i] = t;
                    if (_moveTo != 0)
                    {
                        int j = i + _moveTo;
                        _moveTo = 0;
                        if (CheckpointOrder.Swap(s.Checkpoints, s.CheckpointNames, s.CheckpointHidden, i, j))
                        {
                            Ctx.Log.LogInfo("Practice: checkpoint " + (i + 1) + " moved to " + (j + 1) + " on '" + s.Name + "'.");
                            _edOpen = j;
                            Touch();
                        }
                        break;
                    }
                }
            }

            // the end, last: its split name, its kind
            GUIContent endLabel = NameEndText;
            if (s.EndName.Length > 0)
            {
                if (!ReferenceEquals(_edEndName.text, s.EndName)) _edEndName.text = s.EndName;
                endLabel = _edEndName;
            }
            click = SubRow(1, Ind, ref y, cw - Ind, k, endLabel, KindOf(s.End.Kind), TagEnd, null, _edOpen == -3, false, off);
            if (click == 1) _edOpen = _edOpen == -3 ? NoRow : -3;
            if (_edOpen == -3) y = DrawTriggerEditor(y, cw, k, s, ref s.End, -3, -2);

            // + Checkpoint: a zone where you stand, opened to change
            Rect add = new Rect(Ind, y, cw - Ind, k.H);
            MenuRows.RowLine(Ind, y, cw - Ind);
            bool hot = MenuRows.Hot(add);
            MenuRows.Text(new Rect(Ind + 10f, y, cw - Ind - 10f, k.H), AddCheckpointText, k.Label, TextAnchor.MiddleLeft, hot ? MenuRows.Hover : MenuRows.Grey, false);
            y += k.H;
            bool clicked = MenuRows.Click(add);
            if (clicked && !InPlay) _status = NoGame;
            else if (clicked)
            {
                s.Checkpoints.Add(ZoneHere());
                _edOpen = s.Checkpoints.Count - 1;
                Ctx.Log.LogInfo("Practice: checkpoint " + s.Checkpoints.Count + " added to '" + s.Name + "'.");
                Touch();
            }
            return y;
        }

        private readonly GUIContent _edEndName = new GUIContent("");
        private int _moveTo;

        private static GUIContent KindOf(TriggerKind kind)
        {
            switch (kind)
            {
                case TriggerKind.Zone: return KindZone;
                case TriggerKind.Item: return KindItem;
                case TriggerKind.Event: return KindEvent;
                case TriggerKind.Manual: return KindKey;
                default: return KindNone;
            }
        }

        // One sub row: the name (yellow while open), its kind small after it, a value at the right
        // (`tag`, grey) or a cross that removes it. Returns 1 for a click on the row, 2 on the cross.
        // A long name ends in '...' clear of its kind word and the right side (T-0927); `slot` keys its cut
        // (0 the clock, 1 the end, 2 + i checkpoint i).
        private int SubRow(int slot, float x, ref float y, float w, RowLook k, GUIContent name, GUIContent kind, GUIContent tag, GUIContent cross, bool open, bool canCross, bool off)
        {
            MenuRows.RowLine(x, y, w);
            float right = x + w - MenuRows.Inset;
            int res = 0;
            if (canCross && cross != null)
            {
                Rect xr = new Rect(right - 22f, y, 22f, k.H);
                bool xh = MenuRows.Hot(xr);
                MenuRows.Text(xr, cross, k.Label, TextAnchor.MiddleCenter, xh ? MenuRows.Red : MenuRows.Grey, false);
                if (MenuRows.Click(xr)) res = 2;
                right -= 26f;
            }
            else if (tag != null)
            {
                float tw = MenuRows.Width(tag, k.Value, true) + 6f;
                MenuRows.Text(new Rect(right - tw, y, tw, k.H), tag, k.Value, TextAnchor.MiddleRight, MenuRows.Grey, true);
                right -= tw + 8f;
            }
            Rect row = new Rect(x, y, Mathf.Max(0f, right - x), k.H);
            bool hot = !off && MenuRows.Hot(row);
            float kw = kind != null ? MenuRows.Width(kind, MenuRows.CapSize, true) + 10f : 0f;
            name = CutSubName(slot, name, Mathf.Max(0f, row.width - 10f - kw - 4f), k.Label);
            float nw = MenuRows.Width(name, k.Label, false);
            MenuRows.Text(new Rect(x + 10f, y, Mathf.Max(0f, row.width - 10f), k.H), name, k.Label, TextAnchor.MiddleLeft,
                          open ? MenuRows.Yellow : hot ? MenuRows.Hover : MenuRows.White, false);
            if (kind != null)
                MenuRows.Text(new Rect(x + 10f + nw + 10f, y, Mathf.Max(0f, row.width - nw - 24f), k.H), kind, MenuRows.CapSize, TextAnchor.MiddleLeft, open ? MenuRows.Yellow : MenuRows.Grey, true);
            if (res == 0 && MenuRows.Click(row)) res = 1;
            y += k.H;
            return res;
        }

        private readonly List<CutMemo> _subCut = new List<CutMemo>();
        private readonly CutMemo _edNameCut = new CutMemo(), _titleCut = new CutMemo(), _startCut = new CutMemo();
        private readonly GUIContent _startShown = new GUIContent("");
        private readonly List<CutMemo> _rowCut = new List<CutMemo>();
        private readonly List<GUIContent> _rowShown = new List<GUIContent>();
        private readonly GUIContent _titleShown = new GUIContent("");
        private readonly List<GUIContent> _subShown = new List<GUIContent>();
        private readonly GUIContent _subProbe = new GUIContent("");
        private Func<string, float> _subMeasure;
        private int _subSize;

        private bool _subBold;
        private float SubWidth(string t) { _subProbe.text = t; return MenuRows.Width(_subProbe, _subSize, _subBold); }

        // One cut with '...' to `room` (T-0927, T-0942): `shown` follows `m`, nothing allocated while text and room stay.
        private GUIContent CutInto(CutMemo m, GUIContent shown, string full, float room, int size, bool bold)
        {
            if (_subMeasure == null) _subMeasure = SubWidth;
            _subSize = size;
            _subBold = bold;
            m.Update(full, room, size * 2 + (bold ? 1 : 0), _subMeasure);
            if (!ReferenceEquals(shown.text, m.Text)) shown.text = m.Text;
            return shown;
        }

        // The name cut to `room` with '...', remembered per slot (nothing allocated while it stays the same).
        private GUIContent CutSubName(int slot, GUIContent full, float room, int size)
        {
            while (_subCut.Count <= slot) { _subCut.Add(new CutMemo()); _subShown.Add(new GUIContent("")); }
            return CutInto(_subCut[slot], _subShown[slot], full.text, room, size, false);
        }

        // An open trigger row: its kind, its fields, and for a checkpoint its split name, whether it is
        // drawn in runs and its order. `index` is the checkpoint's place, -1 the clock, -2 the end.
        private float DrawTriggerEditor(float y, float cw, RowLook k, Segment s, ref Trigger t, int slot, int index)
        {
            const float Ind = 24f;
            bool clock = slot == -2;
            GUIContent[] words = clock ? ClockKindWords : SplitKindWords;
            int at = TriggerKinds.Index(t, clock);   // a zone, an old spot's key start or key split: none lit
            int pick = MenuRows.Choice(Ind, ref y, cw - Ind, k, KindText, words, at, false);
            if (pick >= 0 && pick != at)
            {
                string row = clock ? "clock" : slot == -3 ? "end" : "checkpoint " + (slot + 1);
                if (t.Kind == TriggerKind.Zone)
                {
                    // a drawn zone goes with the click and no Kind word brings it back: asked first, as the removals are
                    Segment ask = s;
                    int askSlot = slot, askPick = pick;
                    Trigger zone = t;
                    string word = words[pick].text;
                    Ask("Replace this zone?", (clock ? "The start zone" : slot == -3 ? "The end's zone" : "Checkpoint " + (slot + 1) + "'s zone") + " goes.", "Replace", delegate
                    {
                        if (!TriggerKinds.Set(ask, askSlot, TriggerKinds.Picked(zone, askSlot == -2, askPick))) return;
                        Ctx.Log.LogInfo("Practice: " + row + " is " + word + " on '" + ask.Name + "', its zone replaced.");
                        Touch(ask);
                    });
                }
                else
                {
                    Ctx.Log.LogInfo("Practice: " + row + " is " + words[pick].text + " on '" + s.Name + "'.");
                    t = TriggerKinds.Picked(t, clock, pick);
                    Touch();
                }
            }
            y += 4f;
            y = DrawTriggerBody(y, cw, Ind, ref t, slot, s);

            string set;
            if (index >= 0)
            {
                string split = index < s.CheckpointNames.Count ? s.CheckpointNames[index] : "";
                if (MenuRows.TextRow(Ind, ref y, cw - Ind, k, SplitNameText, split, 40, false, out set) && set != split) { s.SetCheckpointName(index, set); Touch(); }
                bool hidden = s.IsCheckpointHidden(index);
                if (MenuRows.TickRow(Ind, ref y, cw - Ind, k, HiddenText, hidden))
                {
                    s.SetCheckpointHidden(index, !hidden);
                    Touch();
                }
                MenuRows.RowLine(Ind, y, cw - Ind);
                MenuRows.Text(new Rect(Ind, y, (cw - Ind) * 0.4f, k.H), OrderText, k.Label, TextAnchor.MiddleLeft, MenuRows.White, false);
                float dw = MenuRows.ActionWidth(DownWord, k.Value), uw = MenuRows.ActionWidth(UpWord, k.Value);
                if (MenuRows.Action(new Rect(cw - MenuRows.Inset - dw, y, dw, k.H), DownWord, k.Value, index < s.Checkpoints.Count - 1, TextAnchor.MiddleRight)) _moveTo = 1;
                if (MenuRows.Action(new Rect(cw - MenuRows.Inset - dw - 16f - uw, y, uw, k.H), UpWord, k.Value, index > 0, TextAnchor.MiddleRight)) _moveTo = -1;
                y += k.H;
            }
            else if (index == -2)
            {
                if (MenuRows.TextRow(Ind, ref y, cw - Ind, k, SplitNameText, s.EndName, 40, false, out set) && set != s.EndName) { s.EndName = set; Touch(); }
            }
            return y + 4f;
        }

        // --- MORE: what the mock has no row for -------------------------------------------------
        private float DrawMore(float y, float cw, RowLook k, Segment s)
        {
            Rect band = new Rect(0f, y + MenuRows.BandGap, cw, MenuRows.BandH);
            y = MenuRows.Band(0f, y, cw, MoreHead, MenuRows.BandGap);
            if (MenuRows.Click(band)) _edMore = !_edMore;
            if (!_edMore) return y;
            y += 6f;

            // spawn: where a restart puts the player (SAVE HERE moves it to where you stand)
            WinPx.Label(new Rect(0, y, 74, 20), "Spawn");
            Vector3 typed;
            if (!s.HasSpawn) WinPx.Label(new Rect(80, y, cw - 90, 20), "(none - cannot teleport here)");
            else if (CoordsField(new Rect(80, y - 1, cw - 90, 20), SpawnSlot, 0, s.SpawnPosition, true, out typed))
            {
                s.SpawnPosition = typed;
                Touch();
            }
            y += 30f;

            if (s.HasSpawn) y = DrawCave(y, cw, s);
            y = DrawStartStateMore(y, cw, s);
            if (_upload != null) y = DrawOpenOnSite(y, cw, s);
#if DEV
            y = Field(y, cw, "Notes", ref s.Notes);
#endif
            return y;
        }

        // On the website: the one link the On the site row does not have. Sending and taking off are that row's.
        private float DrawOpenOnSite(float y, float cw, Segment s)
        {
            ShareFor(s);
            WinPx.Label(new Rect(0, y, 74, 20), "Website");
            GUI.enabled = Live && s.Id.Length > 0 && !_unsaved.Contains(s);
            if (WinPx.Button(new Rect(80, y - 2, 150, 22), "Open on the website"))
            {
                Ctx.Log.LogInfo("Upload: opened '" + s.Id + "' on the website.");
                _upload.OpenSpot(s.Id);
            }
            GUI.enabled = Live;
            return y + 30f;
        }

        // The share block's per-spot state, made once per spot (and when its id changes).
        private void ShareFor(Segment s)
        {
            if (ReferenceEquals(_shareFor, s) && _shareForId == s.Id) return;
            if (!ReferenceEquals(_shareFor, s)) _shareStatus.text = "";
            _shareFor = s;
            _shareForId = s.Id;
            int n = _attempts.CountFiles(s.Id);
            _siteSavedRuns = n;
            _siteNext = 0f;
            _siteCountNext = Time.unscaledTime + 5f;
        }
    }
}
