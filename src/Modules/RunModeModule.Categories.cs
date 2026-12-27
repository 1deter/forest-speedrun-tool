using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx.Configuration;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // Run categories (run mode phase 4; Data/RunCategory).
    //
    // The moderators publish them on the site (/admin, seeded from
    // speedrun.com). Fetched a few seconds after startup, every 2 minutes,
    // when an attempt ends or a run spot starts one (author, 2026-10-02:
    // "Check categories" may never be pressed) and when the Runs tab opens
    // (T-0254: the button went) - with the last answer's ETag, so an
    // unchanged list is a 304 and no body.
    // A new version reaches the next attempt, never the running one (the
    // attempt holds its category). Kept in
    // config/ForestOverlay/categories.txt for offline starts. A run spot's `run = ...` names its category (by id or name);
    // START RUN uses the one picked in the Runs tab. The category goes
    // to Core/RunMode (what is locked, allowed, forced), the report (id +
    // version, the game) and the attempt's start on the site.
    // ------------------------------------------------------------------
    public sealed partial class RunModeModule
    {
        private const string CategoriesFile = "categories.txt";
        private const float FetchDelay = 6f;
        private const float RefreshEvery = 120f;
        private float _refreshAt = -1f;
        // The Runs tab opening checks again once this has passed (T-0254).
        private const float RecheckOnOpen = 30f;
        private float _fetchedAt = -1f;
        private string _etag;
        private bool _fetchFailed;   // logged once until the next success

        private List<RunCategory> _categories = new List<RunCategory>();
        private ConfigEntry<string> _pickedCfg;
        private string _catStatus = "";
        private bool _fetching;
        private float _fetchAt = -1f;
        private readonly GUIContent _catText = new GUIContent("");
        private readonly GUIContent _catStatusText = new GUIContent("");
        // What the category text was last built for - compared field by
        // field, never as a key string: this runs every frame, and a string
        // key built per frame was most of the overlay's idle garbage, so the
        // game's ~85 ms garbage collection kept landing in this tick
        // ("Slow tick: 'runmode'", v0.24.241).
        private bool _catBuilt;
        private bool _catBuiltActive;
        private RunCategory _catBuiltShown;
        private int _catBuiltVersion;
        private int _catBuiltCount;
        private string _catBuiltStatus;

        private void InitCategories(ModuleContext ctx)
        {
            _pickedCfg = ctx.Config.Bind("RunMode", "Category", "",
                "The run category START RUN uses (its id on the site). A run spot's own category wins.");
            try
            {
                string path = Path.Combine(ctx.ConfigDirectory, CategoriesFile);
                SafeFile.Recover(path);   // the game closed while it was saved
                if (File.Exists(path))
                {
                    _categories = RunCategory.Parse(File.ReadAllText(path, Encoding.UTF8));
                    _catStatus = RunsBoard.CategoryCount(_categories.Count) + " from the last check (offline copy).";
                }
            }
            catch (Exception ex) { _catStatus = "The saved categories could not be read: " + ex.Message; }
            // Settings > Network (T-0326): off, no request at startup.
            _fetchAt = ctx.Network.AtStartup.Value ? Time.unscaledTime + FetchDelay : -1f;
        }

        private void TickCategories()
        {
            if (_fetchAt >= 0f && Time.unscaledTime >= _fetchAt && !_fetching)
            {
                _fetchAt = -1f;
                FetchCategories();
            }
            else if (_refreshAt >= 0f && Time.unscaledTime >= _refreshAt && !_fetching && Ctx.Network.Refresh.Value)
            {
                _refreshAt = -1f;
                FetchCategories();
            }
        }

        /// A check now, without the button (an attempt ended, a run spot is
        /// starting one): a 304 when nothing changed.
        private void CheckCategoriesSoon()
        {
            if (!_fetching && Ctx.Network.Refresh.Value) _fetchAt = Time.unscaledTime;
        }

        /// The Runs tab came into view (PracticeRunModule).
        public void RunsTabOpened()
        {
            if (_fetching || (_fetchedAt >= 0f && Time.unscaledTime < _fetchedAt + RecheckOnOpen)) return;
            CheckCategoriesSoon();
        }

        private void FetchCategories()
        {
            string site = _upload != null ? _upload.SiteUrl : null;
            _fetchedAt = Time.unscaledTime;
            _refreshAt = Time.unscaledTime + RefreshEvery;
            if (string.IsNullOrEmpty(site))
            {
                // logged once per change: the menu Runs tab shows no status line (T-0635)
                const string none = "No site address set (Settings) - categories not checked.";
                if (_catStatus != none) Ctx.Log.LogWarning("Run mode: no site address set (Settings) - categories not checked.");
                _catStatus = none;
                return;
            }
            _fetching = true;
            Ctx.Runner.StartCoroutine(Fetch(SiteProtocol.TrimUrl(site) + "/api/categories.txt"));
        }

        private IEnumerator Fetch(string url)
        {
            long code = 0;
            string body = null, error = null, etag = null;
            yield return Ctx.Runner.StartCoroutine(WebRequest.Send("GET", url, null, null, null, 20f,
                _etag != null ? new[] { "If-None-Match", _etag } : null, "ETag",
                delegate(long c, string b, string e, string h) { code = c; body = b; error = e; etag = h; }));
            _fetching = false;
            string when = DateTime.Now.ToString("HH:mm");
            if (code == 304)
            {
                _fetchFailed = false;
                _catStatus = RunsBoard.CategoryCount(_categories.Count) + " from the site (checked " + when + ", no change).";
                yield break;
            }
            if (error != null || code != 200 || body == null)
            {
                _catStatus = "The site's categories could not be read at " + when + " (" + (error ?? "HTTP " + code) + ")" +
                             (_categories.Count > 0 ? " - using the " + _categories.Count + " from the last check." : ".");
                if (!_fetchFailed) Ctx.Log.LogWarning("Run mode: categories not fetched from " + url + ": " + (error ?? "HTTP " + code) + ".");
                _fetchFailed = true;
                yield break;
            }
            _fetchFailed = false;
            _etag = string.IsNullOrEmpty(etag) ? null : etag;
            List<RunCategory> list = RunCategory.Parse(body);
            string changed = Changes(_categories, list);
            _categories = list;
            _catStatus = (list.Count == 0 ? "The site has no published categories yet" : RunsBoard.CategoryCount(list.Count) + " from the site") +
                         " (checked " + when + ")." + (changed.Length > 0 && Ctx.Run.Active ? " Changed: " + changed + " - from the next attempt." : "");
            Ctx.Log.LogInfo("Run mode: " + RunsBoard.CategoryCount(list.Count) + " from the site" + (changed.Length > 0 ? " (changed: " + changed + ")" : "") + ".");
            if (changed.Length > 0 && Ctx.Run.Active)
                Ctx.Notice.Show(NoticeKind.Happened, "CATEGORIES UPDATED", "from the next attempt");
            try { SafeFile.WriteAllText(Path.Combine(Ctx.ConfigDirectory, CategoriesFile), body, new UTF8Encoding(false)); }
            catch (Exception ex) { Ctx.Log.LogWarning("Run mode: categories not saved: " + ex.Message); }
        }

        /// "Any% - Normal v4, Manhunt (new)": what differs between two lists
        /// (empty: the same).
        private static string Changes(List<RunCategory> before, List<RunCategory> now)
        {
            List<string> parts = new List<string>();
            for (int i = 0; i < now.Count; i++)
            {
                RunCategory old = RunCategory.Find(before, now[i].Id);
                if (old == null) parts.Add(now[i].Name + " (new)");
                else if (old.Version != now[i].Version) parts.Add(now[i].Name + " v" + now[i].Version);
            }
            for (int i = 0; i < before.Count; i++)
                if (RunCategory.Find(now, before[i].Id) == null) parts.Add(before[i].Name + " (removed)");
            return string.Join(", ", parts.ToArray());
        }

        /// The category a run starts under: the run spot's, else the picked one.
        private RunCategory CategoryFor(Segment runSpot)
        {
            // Play's own category: the list may have changed while its save loaded,
            // and two categories can share a name.
            if (runSpot != null && _spotIsCategorys && ReferenceEquals(runSpot, _spotSeg)) return _spotCat;
            if (runSpot != null) return RunCategory.Find(_categories, runSpot.RunCategory);
            return RunCategory.Find(_categories, _pickedCfg.Value);
        }

        private RunCategory Picked { get { return RunCategory.Find(_categories, _pickedCfg.Value); } }

        private void Pick(int step)
        {
            if (_categories.Count == 0) return;
            int i = _categories.IndexOf(Picked);
            i = i < 0 ? (step > 0 ? 0 : _categories.Count - 1) : (i + step + _categories.Count) % _categories.Count;
            SetPicked(_categories[i]);
        }

        private void SetPicked(RunCategory cat)
        {
            bool changed = _pickedCfg.Value != cat.Id;
            _pickedCfg.Value = cat.Id;
            _catBuilt = false;
            if (!changed) return;
            Ctx.Log.LogInfo("Run mode: category picked - " + cat.Name + " v" + cat.Version + " (" + cat.Id + ").");
            if (Ctx.Timer != null) Ctx.Timer.CategoryChanged(cat.Id);   // a board run of another category ends
        }

        // ------------------------------------------------------------------
        // The Runs tab's strip (T-0545 slice 2): what the tab reads and drives.
        // ------------------------------------------------------------------

        /// The site's published categories, in its order (read only).
        public List<RunCategory> Categories { get { return _categories; } }

        /// The category Start uses (null: none picked or the site has none).
        public RunCategory PickedCategory { get { return Picked; } }

        /// The strip can change the category and its picks: not while run mode is on.
        public bool StripEditable { get { return !Ctx.Run.AttemptOpen; } }

        /// Picks the category Start uses. False (nothing changes) while run
        /// mode is on or when `cat` is not one of Categories.
        public bool PickCategory(RunCategory cat)
        {
            if (cat == null || Ctx.Run.AttemptOpen || !_categories.Contains(cat)) return false;
            SetPicked(cat);
            return true;
        }

        /// "12 categories from the site (checked 14:02, no change)." and the like.
        public string CategoryStatus { get { return _catStatus; } }

        /// The site's category check failed (or has no address): only then does the Runs tab say anything
        /// about it (author, 2026-12-12: a check that worked is not news).
        public bool CategoryProblem
        {
            get { return _fetchFailed || (_catStatus != null && _catStatus.StartsWith("No site address")); }
        }

        /// Check now is offered while automatic refresh is off (Settings > Network).
        public bool CheckNowOffered { get { return !Ctx.Network.Refresh.Value; } }

        /// A check is running (Check now is greyed).
        public bool CategoriesFetching { get { return _fetching; } }

        /// The Check now click.
        public void CheckCategoriesNow()
        {
            if (_fetching) return;
            Ctx.Log.LogInfo("Run mode: categories Check now.");
            FetchCategories();
        }

        /// What a category allows, in a line or two.
        public static string Describe(RunCategory c)
        {
            if (c == null) return "";
            StringBuilder sb = new StringBuilder();
            List<string> game = new List<string>();
            if (c.Difficulty != "any") game.Add(char.ToUpperInvariant(c.Difficulty[0]) + c.Difficulty.Substring(1));
            if (c.Creative == "yes") game.Add("Creative");
            if (c.Creative == "no") game.Add("survival");
            if (c.Multiplayer == "yes") game.Add("multiplayer");
            if (c.Multiplayer == "no") game.Add("single player");
            sb.Append(game.Count > 0 ? "Played in: " + string.Join(", ", game.ToArray()) + ". " : "Any game setup. ");
            List<string> allowed = new List<string>(), forced = new List<string>();
            for (int i = 0; i < RunCategory.Features.Length; i++)
            {
                RunCategory.Feature f = RunCategory.Features[i];
                string p = c.Policy(f.Key);
                if (p == RunCategory.Allowed) allowed.Add(f.Label);
                else if (p == RunCategory.Forced) forced.Add(f.Label);
            }
            if (forced.Count > 0) sb.Append("On for everyone: ").Append(string.Join(", ", forced.ToArray())).Append(". ");
            if (c.IsForced("logs")) sb.Append("Logs held: ").Append(c.EffectiveLogCap).Append(". ");
            if (c.IsForced("itemcaps"))
            {
                if (c.ItemCaps.Count == 0) sb.Append("Item caps: none set (the game's). ");
                else
                {
                    sb.Append("Item caps: ");
                    for (int i = 0; i < c.ItemCaps.Count; i++)
                        sb.Append(i > 0 ? ", " : "").Append(c.ItemCaps[i].Key).Append(' ').Append(c.ItemCaps[i].Value);
                    sb.Append(". ");
                }
            }
            if (allowed.Count > 0) sb.Append("Free to pick: ").Append(string.Join(", ", allowed.ToArray())).Append(". ");
            sb.Append("Everything else is locked.");
            if (!c.AntiSplice) sb.Append(" No anti-splice code on screen.");
            if (c.Banned.Count > 0) sb.Append(" Banned: ").Append(string.Join("; ", c.Banned.ToArray())).Append('.');
            List<string> moves = c.MoveRules();
            for (int i = 0; i < moves.Count; i++) sb.Append(' ').Append(moves[i]).Append('.');
            return sb.ToString();
        }

        private void RebuildCategoryText()
        {
            RunCategory shown = Ctx.Run.AttemptOpen ? Ctx.Run.Category : Picked;
            bool active = Ctx.Run.AttemptOpen;
            int version = shown != null ? shown.Version : 0;
            if (_catBuilt && active == _catBuiltActive && ReferenceEquals(shown, _catBuiltShown) && version == _catBuiltVersion &&
                _categories.Count == _catBuiltCount && string.Equals(_catStatus, _catBuiltStatus)) return;
            _catBuilt = true;
            _catBuiltActive = active;
            _catBuiltShown = shown;
            _catBuiltVersion = version;
            _catBuiltCount = _categories.Count;
            _catBuiltStatus = _catStatus;
            // Short (T-0583): what the category allows is its tooltip.
            if (Ctx.Run.AttemptOpen)
                _catText.text = shown != null ? "Category: " + shown.Label + "."
                                              : "Category: none the site knows - every practice feature is locked, Reload save on death is free to pick.";
            else
                _catText.text = shown != null ? ""
                              : _categories.Count == 0 ? "No categories yet." : "";
            _catTip.text = shown != null ? Describe(shown) : "";
            _catStatusText.text = _catStatus;
        }

        // The category dropdown's rows, rebuilt when the list changes.
        private readonly Dropdown _catDd = new Dropdown();
        private DropdownItem[] _catItems = new DropdownItem[0];
        private List<RunCategory> _catItemsList;
        private string[] _catLabels = new string[0];

        private void BuildCatItems()
        {
            _catItemsList = _categories;
            _catLabels = new string[_categories.Count];
            _catItems = new DropdownItem[_categories.Count];
            for (int i = 0; i < _categories.Count; i++) { _catLabels[i] = _categories[i].Label; _catItems[i] = DropdownItem.Option(_catLabels[i]); }
        }

        private static readonly GUIContent CheckNowText = new GUIContent("Check now");
        private static readonly GUIContent CheckNowTip = new GUIContent(
            "Ask the website for the run categories now. Settings > Network can refresh them by itself.");

        private readonly GUIContent _catTip = new GUIContent("");
        private static readonly GUIContent CategoryLabel = new GUIContent("Category");

        // True when the rows no longer match the list's labels (no allocation: it runs every frame).
        private bool CatItemsStale()
        {
            if (!ReferenceEquals(_catItemsList, _categories) || _catLabels.Length != _categories.Count) return true;
            for (int i = 0; i < _catLabels.Length; i++)
                if (!string.Equals(_catLabels[i], _categories[i].Label)) return true;
            return false;
        }

        /// The old Runs tab's category rows, with no caller now (I-0570); returns the new y.
        private float DrawCategories(float y, float w)
        {
            if (!Ctx.Run.AttemptOpen)
            {
                // One list of the categories (T-0512, inbox I-0051; T-0583's label and tip; the in-place
                // list form, T-0774), Check now at the right while the automatic refresh is off.
                bool check = !Ctx.Network.Refresh.Value;
                float rw = check ? w - 96f : w;
                if (CatItemsStale()) BuildCatItems();
                _catDd.Configure(false);
                _catDd.SetItems(_catItems);
                Color was = GUI.color;
                Color lt = _catDd.LabelTint(was);
                GUI.color = new Color(lt.r, lt.g, lt.b, was.a);
                WinPx.Label(new Rect(0, y + 2, rw, 22), CategoryLabel);
                GUI.color = was;
                int p = _catDd.Draw(new Rect(0, y, rw, 26), _categories.IndexOf(Picked), _categories.Count == 0 ? "none yet" : "pick one");
                if (p >= 0 && p < _categories.Count) SetPicked(_categories[p]);
                if (!Dropdown.AnyOpen) UiKit.Hint(_catDd.Box, _catTip);   // not over an open list
                // Automatic refresh off (Settings > Network, T-0326).
                if (check)
                {
                    GUI.enabled = !_fetching && !Dropdown.AnyOpen;
                    Rect checkR = new Rect(w - 90f, y + 2, 90, 22);
                    if (WinPx.Button(checkR, CheckNowText))
                    {
                        Ctx.Log.LogInfo("Run mode: categories Check now.");
                        FetchCategories();
                    }
                    UiKit.Hint(checkR, CheckNowTip);
                    GUI.enabled = true;
                }
                y += _catDd.Height + 2f;
            }
            if (_catText.text.Length > 0)
            {
                float h = UiText.Draw(0, y, w, _catText) + 2f;
                if (Ctx.Run.AttemptOpen) UiKit.Hint(new Rect(0, y, w, h), _catTip);
                y += h;
            }
            // The site check only when it failed (a check that worked is not news, author 2026-12-12).
            if (!Ctx.Run.AttemptOpen && CategoryProblem && _catStatusText.text.Length > 0) y += UiText.DrawDim(0, y, w, _catStatusText) + 4f;
            return y;
        }
    }
}
