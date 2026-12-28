using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Core
{
    // ------------------------------------------------------------------
    // HUD profiles (T-0019, Momentum Mod style): the whole HUD layout is a
    // named profile, one file each in `config/ForestOverlay/hud/` (Data/
    // HudProfile) so it can be shared. A profile holds the value layout and
    // every config entry registered here (RegisterProfileEntry): the HUD's
    // switches, place, Compact, Text size (HudSettings), the 100% totals,
    // the splits + results panels (author, 2026-10-11).
    //
    // The config stays the live store - the HUD and the panels read their
    // entries as before. A change to a registered entry marks the active
    // profile dirty and the next Tick writes its file (one write a frame at
    // most); switching applies a file's values to the entries (one config
    // save) and its layout. Switched only from the picker in Edit HUD mode
    // (author). The first launch with no profile makes "Default" from the
    // current config + the old hud-layout.txt.
    // ------------------------------------------------------------------
    public sealed partial class HudWidgets
    {
        private const string OldLayoutFile = "hud-layout.txt";

        private readonly ConfigFile _config;
        private readonly HudSettings _settings;
        private readonly string _configDir, _dir;
        private readonly ConfigEntry<string> _activeCfg;
        private readonly List<ConfigEntryBase> _entries = new List<ConfigEntryBase>();
        private readonly List<Action<object>> _appliers = new List<Action<object>>();
        private readonly List<ProfileUnit> _units = new List<ProfileUnit>();
        private readonly List<Converter<HudProfile, float>> _widths = new List<Converter<HudProfile, float>>();   // an X entry's piece's width in a profile, or null
        private readonly List<string> _names = new List<string>();
        private GUIContent[] _nameTexts = new GUIContent[0];
        private bool _loaded, _applying, _dirty;

        /// A setting that belongs to the HUD profile. `apply` (may be null)
        /// sets it when a profile is switched in, for an owner that caches
        /// its value; otherwise the entry is set directly.
        public void RegisterProfileEntry(ConfigEntryBase entry, Action<object> apply)
        {
            RegisterProfileEntry(entry, apply, ProfileUnit.None);
        }

        /// As above; `unit` says what a float entry measures (X / Y position,
        /// Size) so a profile saved at another reference screen is converted
        /// when it is put in (T-0327, Data/ProfileUnits).
        public void RegisterProfileEntry(ConfigEntryBase entry, Action<object> apply, ProfileUnit unit)
        {
            if (entry == null || _entries.Contains(entry)) return;
            _entries.Add(entry);
            _appliers.Add(apply);
            _units.Add(unit);
            _widths.Add(null);
        }

        /// A piece's left edge; `width` reads how wide the piece is in the profile it comes from,
        /// so its side or middle holds on a screen of another shape (T-1619).
        public void RegisterProfileX(ConfigEntry<float> x, Converter<HudProfile, float> width)
        {
            if (x == null || _entries.Contains(x)) return;
            RegisterProfileEntry(x, null, ProfileUnit.X);
            _widths[_widths.Count - 1] = width;
        }

        /// As above, for a piece with a width setting of its own, drawn never narrower than `least`.
        public void RegisterProfileX(ConfigEntry<float> x, ConfigEntry<float> width, float least)
        {
            RegisterProfileX(x, delegate (HudProfile p)
            {
                float w;
                if (!float.TryParse(p.Get(KeyOf(width)), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out w)) w = (float)width.DefaultValue;
                return Mathf.Max(least, w);
            });
        }

        private readonly List<KeyValuePair<string, Converter<string, string>>> _migrations = new List<KeyValuePair<string, Converter<string, string>>>();
        private readonly List<ConfigEntry<bool>> _migrated = new List<ConfigEntry<bool>>();

        /// A default moved (T-0893): once, `change` is run over the stored `key` of every profile file before the active
        /// one is put in, so a profile does not bring the old default back; then `done` is set. Call before LoadProfiles.
        public void RegisterProfileMigration(string key, Converter<string, string> change, ConfigEntry<bool> done)
        {
            if (done == null || change == null || done.Value) return;
            _migrations.Add(new KeyValuePair<string, Converter<string, string>>(key, change));
            _migrated.Add(done);
        }

        private void MigrateProfiles()
        {
            for (int m = 0; m < _migrations.Count; m++)
            {
                for (int i = 0; _dir != null && i < _names.Count; i++)
                {
                    try
                    {
                        if (!File.Exists(PathOf(_names[i]))) continue;
                        HudProfile p = HudProfile.Parse(File.ReadAllText(PathOf(_names[i])));
                        if (p.Rewrite(_migrations[m].Key, _migrations[m].Value) && Write(_names[i], p) && _log != null)
                            _log.LogInfo("HUD profile: " + _names[i] + " - " + _migrations[m].Key + " moved to its new default.");
                    }
                    catch (Exception ex)
                    {
                        if (_log != null) _log.LogWarning("HUD profile '" + _names[i] + "': " + _migrations[m].Key + " not moved (" + ex.Message + ")");
                    }
                }
                _migrated[m].Value = true;
            }
            _migrations.Clear();
            _migrated.Clear();
        }

        private static string KeyOf(ConfigEntryBase e)
        {
            return e.Definition.Section + "." + e.Definition.Key;
        }

        private string PathOf(string name)
        {
            return Path.Combine(_dir, name + HudProfileNames.Extension);
        }

        private void OnSettingChanged(object sender, SettingChangedEventArgs args)
        {
            if (!_loaded || _applying || args == null) return;
            if (_entries.Contains(args.ChangedSetting)) _dirty = true;
        }

        // The active profile's file is there but could not be read (another program had it open): what is on
        // screen is not it, so it is never written over; it is read again until it can be.
        private bool _unread;
        private float _readAgainAt;
        private const float ReadAgainSeconds = 2f;

        private void ReadAgain()
        {
            if (Time.unscaledTime < _readAgainAt || _dragWidget >= 0 || _resizeWidget >= 0 || _pullLine >= 0) return;
            _readAgainAt = Time.unscaledTime + ReadAgainSeconds;
            string name = _activeCfg.Value;
            try { if (File.Exists(PathOf(name))) File.ReadAllText(PathOf(name)); }
            catch (Exception) { return; }   // said once, when it was first not read
            CloseText();
            _dirty = false;
            ApplyFile(name, true);   // the config has kept its open settings meanwhile (UnreadLook)
            if (!_unread && _log != null) _log.LogInfo("HUD profile: " + name + " read now.");
        }

        /// From the host's Tick: writes the active profile after a settings change.
        public void FlushProfile()
        {
            if (_unread) { ReadAgain(); return; }
            if (!_dirty) return;
            _dirty = false;
            SaveProfile();
        }

        // --- start -------------------------------------------------------------------

        /// After every module has registered its entries: makes "Default" the
        /// first time, then puts the active profile in.
        public void LoadProfiles()
        {
            if (_dir == null) { MigrateProfiles(); _loaded = true; return; }
            RecoverWrites();
            ScanNames();
            MigrateProfiles();   // before any profile is put in
            if (_names.Count == 0) MigrateToDefault();
            string name = _activeCfg.Value;
            bool active = HudProfileNames.Contains(_names, name);   // the config holds its values, as last shown
            if (!active)
            {
                string pick = HudProfileNames.Contains(_names, HudProfileNames.DefaultName) ? HudProfileNames.DefaultName
                            : _names.Count > 0 ? _names[0] : null;
                if (_log != null) _log.LogWarning("HUD profile: '" + name + "' not found in " + _dir + " - using " + (pick ?? "the default look") + ".");
                name = pick;
            }
            _loaded = true;
            if (name == null) return;
            ApplyFile(name, active);
            if (_log != null) _log.LogInfo("HUD profile: " + name + " (" + _names.Count + " in " + _dir + ").");
        }

        /// The fresh slate on upgrade (T-0756, Data/FreshSlate): before
        /// LoadProfiles, the profiles folder moves aside and a Default with
        /// the default look is written and made active, so LoadProfiles puts
        /// every registered setting back to its default. Returns the folder
        /// the old profiles went to, or null (none, or not moved); `written`
        /// false when the new Default could not be written (nothing reset:
        /// the caller leaves the stamp so the next launch tries again).
        public string StartFresh(out bool written)
        {
            written = false;
            if (_dir == null) return null;
            string kept = null;
            try
            {
                if (Directory.Exists(_dir))
                {
                    kept = FreshSlate.FreeName(Path.Combine(_configDir, FreshSlate.KeptFolder), Directory.Exists);
                    Directory.Move(_dir, kept);
                }
            }
            catch (Exception ex)
            {
                kept = null;
                if (_log != null) _log.LogWarning("Fresh slate: the old HUD profiles not moved aside (" + ex.Message + ") - Default is written over in place.");
            }
            written = Write(HudProfileNames.DefaultName, HudProfile.DefaultLook());
            if (written) _activeCfg.Value = HudProfileNames.DefaultName;
            return kept;
        }

        private void MigrateToDefault()
        {
            if (_settings != null) _settings.Scale();   // the reference exists before Capture writes it
            HudProfile p = Capture();
            p.Layout = HudProfile.DefaultLayout();   // the labels (T-0336), unless an old layout is read
            string old = Path.Combine(_configDir, OldLayoutFile);
            try
            {
                if (File.Exists(old)) p.Layout = HudLayout.Parse(File.ReadAllText(old));
            }
            catch (Exception ex)
            {
                if (_log != null) _log.LogWarning("HUD profile: the old layout file not read (" + ex.Message + ") - Default starts with every value in the column.");
            }
            _layout = p.Layout;
            p.GiveNewLabels();
            _labelsGiven = p.Get(HudProfile.LabelsKey);
            Rebuild();
            if (!Write(HudProfileNames.DefaultName, p)) return;
            _activeCfg.Value = HudProfileNames.DefaultName;
            _names.Add(HudProfileNames.DefaultName);
            BuildNameTexts();
            try
            {
                if (File.Exists(old)) File.Move(old, old + ".old");
            }
            catch (Exception ex)
            {
                if (_log != null) _log.LogWarning("HUD profile: " + OldLayoutFile + " left in place (" + ex.Message + "); it is no longer read.");
            }
            if (_log != null) _log.LogInfo("HUD profile: Default made from the current HUD settings and layout.");
        }

        // A deleted or renamed profile's leftovers would bring it back at the next start (RecoverWrites).
        private static void DropLeftovers(string path)
        {
            File.Delete(path + SafeFile.TempSuffix);
            File.Delete(path + SafeFile.BackupSuffix);
        }

        // A crash mid-write (Data/SafeFile) left a .tmp or .bak beside a profile: the newest whole copy goes back.
        private void RecoverWrites()
        {
            try
            {
                if (!Directory.Exists(_dir)) return;
                string[] files = Directory.GetFiles(_dir);
                for (int i = 0; i < files.Length; i++)
                {
                    string target = SafeFile.TargetOf(files[i], HudProfileNames.Extension);
                    if (target == null) continue;
                    try
                    {
                        string done = SafeFile.Recover(target);
                        if (done.Length > 0 && _log != null) _log.LogWarning("HUD profile: " + Path.GetFileName(target) + ": " + done + ".");
                    }
                    catch (Exception ex)   // one locked file: the others still
                    {
                        if (_log != null) _log.LogWarning("HUD profile: could not tidy after an interrupted write: " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                if (_log != null) _log.LogWarning("HUD profile: could not tidy after an interrupted write: " + ex.Message);
            }
        }

        private void ScanNames()
        {
            _names.Clear();
            try
            {
                if (Directory.Exists(_dir))
                {
                    string[] files = Directory.GetFiles(_dir, "*" + HudProfileNames.Extension);
                    for (int i = 0; i < files.Length; i++)
                    {
                        string n = Path.GetFileNameWithoutExtension(files[i]);
                        if (!string.IsNullOrEmpty(n) && !HudProfileNames.Contains(_names, n)) _names.Add(n);
                    }
                }
            }
            catch (Exception ex)
            {
                if (_log != null) _log.LogWarning("HUD profile: folder not read (" + _dir + "): " + ex.Message);
            }
            HudProfileNames.Sort(_names);
            BuildNameTexts();
        }

        private void BuildNameTexts()
        {
            _nameTexts = new GUIContent[_names.Count];
            for (int i = 0; i < _names.Count; i++) _nameTexts[i] = new GUIContent(_names[i]);
            _profileItems = new DropdownItem[_names.Count];
            for (int i = 0; i < _names.Count; i++) _profileItems[i] = DropdownItem.Option(_names[i]);
            _activeText.text = _activeCfg.Value;
        }

        // --- files ---------------------------------------------------------------------

        private string _labelsGiven;

        private HudProfile Capture()
        {
            HudProfile p = new HudProfile();
            for (int i = 0; i < _entries.Count; i++)
                p.Set(KeyOf(_entries[i]), _entries[i].GetSerializedValue());
            p.Layout = _layout;
            if (_labelsGiven != null) p.Set(HudProfile.LabelsKey, _labelsGiven);
            if (_settings != null && _settings.Ui.HasReference)
            {
                p.Set(ProfileUnits.WidthKey, _settings.Ui.RefW.ToString(System.Globalization.CultureInfo.InvariantCulture));
                p.Set(ProfileUnits.HeightKey, _settings.Ui.RefH.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            return p;
        }

        private bool Write(string name, HudProfile p)
        {
            try
            {
                Directory.CreateDirectory(_dir);
                SafeFile.WriteAllText(PathOf(name), p.Format(), new System.Text.UTF8Encoding(false));   // a crash mid-write leaves the old copy
                return true;
            }
            catch (Exception ex)
            {
                if (_log != null) _log.LogWarning("HUD profile '" + name + "' not saved: " + ex.Message);
                return false;
            }
        }

        /// The active profile's file, as the HUD is now.
        private void SaveProfile()
        {
            if (!_loaded || _unread || _dir == null || string.IsNullOrEmpty(_activeCfg.Value)) return;
            Write(_activeCfg.Value, Capture());
        }

        /// Reads profile `name` and puts it in (Apply); an unreadable file is the default look.
        private void ApplyFile(string name) { ApplyFile(name, false); }

        // The config's value of a setting of the profile, null for one that is none.
        private string ConfigValue(string key)
        {
            for (int i = 0; i < _entries.Count; i++)
                if (KeyOf(_entries[i]) == key) return _entries[i].GetSerializedValue();
            return null;
        }

        // `shown`: the config still holds this profile's values (the start, a file read at last).
        private void ApplyFile(string name, bool shown)
        {
            HudProfile p;
            _unread = false;
            try
            {
                p = HudProfile.Parse(File.Exists(PathOf(name)) ? File.ReadAllText(PathOf(name)) : "");
            }
            catch (Exception ex)
            {
                if (_log != null) _log.LogWarning("HUD profile '" + name + "' not read (" + ex.Message + ") - the default look until it can be read.");
                p = HudProfile.UnreadLook();
                _unread = true;
                _readAgainAt = Time.unscaledTime + ReadAgainSeconds;
            }
            // A line an older file lacks keeps what the runner had, never the new default (T-1620).
            if (p.KeepMovedDefaults(shown ? new Converter<string, string>(ConfigValue) : null))
            {
                _dirty = true;   // an unread one is not written (FlushProfile)
                if (!_unread && _log != null) _log.LogInfo("HUD profile: " + name + " - a setting it did not have yet keeps its value from before the update.");
            }
            if (TimerLayout.MoveTransparentLook(p))
            {
                _dirty = true;   // written back in the new form by the next Tick
                if (_log != null) _log.LogInfo("HUD profile: " + name + " - the Transparent timer is now the panel with its backdrop at 0%.");
            }
            Apply(p, name);
        }

        /// Puts profile `p` in as `name`: its settings into the config (one
        /// save), its layout on screen. A missing setting takes its default.
        private void Apply(HudProfile p, string name)
        {
            _applying = true;
            bool saveEach = _config.SaveOnConfigSet;
            _config.SaveOnConfigSet = false;
            bool changed = false, converted = false;
            int fw = ProfileUnits.ParseDim(p.Get(ProfileUnits.WidthKey)), fh = ProfileUnits.ParseDim(p.Get(ProfileUnits.HeightKey));
            int tw = 0, th = 0;
            if (_settings != null && fw > 0 && fh > 0)
            {
                _settings.Scale();
                if (_settings.Ui.HasReference) { tw = _settings.Ui.RefW; th = _settings.Ui.RefH; }
            }
            bool convert = ProfileUnits.Differs(fw, fh, tw, th);
            try
            {
                for (int i = 0; i < _entries.Count; i++)
                {
                    ConfigEntryBase e = _entries[i];
                    object want = e.DefaultValue;
                    string stored = p.Get(KeyOf(e));
                    if (stored != null)
                    {
                        try { want = TomlTypeConverter.ConvertToValue(stored, e.SettingType); }
                        catch (Exception) { want = e.DefaultValue; }
                        if (convert && _units[i] != ProfileUnit.None && want is float)
                        {
                            float pw = _widths[i] != null ? _widths[i](p) : 0f;
                            float cv = pw > 0f ? ProfileUnits.ConvertX((float)want, pw, ProfileUnits.Convert(pw, ProfileUnit.Size, fw, fh, tw, th), fw, fh, tw, th)
                                               : ProfileUnits.Convert((float)want, _units[i], fw, fh, tw, th);
                            if (cv != (float)want) { want = cv; converted = true; }
                        }
                        else if (convert && _units[i] == ProfileUnit.InputTiles && want is string)
                        {
                            // The input overlay's tiles: positions in reference pixels (T-0302).
                            string cs = InputLayout.ConvertPositions((string)want, fw, fh, tw, th);
                            if (cs != (string)want) { want = cs; converted = true; }
                        }
                    }
                    bool same = Equals(want, e.BoxedValue);
                    if (!ProfileUnits.Puts(_appliers[i] != null, same)) continue;
                    if (_appliers[i] != null) _appliers[i](want);
                    else e.BoxedValue = want;
                    if (!same) changed = true;
                }
            }
            finally
            {
                _config.SaveOnConfigSet = saveEach;
                _applying = false;
            }
            if (changed) _config.Save();

            if (p.GiveNewLabels()) _dirty = true;   // a value added since gets its label once (T-0417)
            _labelsGiven = p.Get(HudProfile.LabelsKey);
            _layout = p.Layout;
            if (convert)
            {
                for (int i = 0; i < _layout.Widgets.Count; i++)
                {
                    HudWidgetLayout w = _layout.Widgets[i];
                    if (!w.Free) continue;
                    // its scale is not converted, so it is as wide here as there
                    float vw = LeastWidth(w.Scale);
                    w.X = ProfileUnits.ConvertX(w.X, vw, vw, fw, fh, tw, th);
                    w.Y = ProfileUnits.Convert(w.Y, ProfileUnit.Y, fw, fh, tw, th);
                    converted = true;
                }
                // Saved again in this install's reference (the next Tick).
                _dirty = true;
                if (_log != null) _log.LogInfo("HUD profile: " + name + " was made at " + fw + "x" + fh + " - positions and sizes converted to " + tw + "x" + th + (converted ? "." : " (nothing to move)."));
            }
            Rebuild();
            if (_activeCfg.Value != name) _activeCfg.Value = name;
            _activeText.text = name;
            if (_settings != null) _settings.Touch();
        }

        // --- the picker's actions -------------------------------------------------------

        private string _profileStatus = "";
        private readonly GUIContent _profileStatusText = new GUIContent("");

        private void ProfileStatus(string s)
        {
            _profileStatus = s ?? "";
            _profileStatusText.text = _profileStatus;
        }

        private void SwitchTo(string name)
        {
            if (string.Equals(name, _activeCfg.Value, StringComparison.Ordinal)) return;
            CloseText();
            _renaming = false;
            FlushProfile();
            ApplyFile(name);
            ProfileStatus("");
            if (_log != null) _log.LogInfo("HUD profile: switched to " + name + ".");
        }

        private void NewProfile()
        {
            CloseText();
            FlushProfile();
            ScanNames();   // a file dropped in since Edit HUD opened is not overwritten
            string name = HudProfileNames.Unique("New profile", _names);
            if (!Write(name, HudProfile.DefaultLook())) { ProfileStatus(NotSavedText); return; }
            _names.Add(name);
            HudProfileNames.Sort(_names);
            BuildNameTexts();
            ApplyFile(name);
            OpenRename();
            if (_log != null) _log.LogInfo("HUD profile: new profile " + name + " (the default look).");
        }

        private void DuplicateProfile()
        {
            CloseText();
            FlushProfile();
            string from = _activeCfg.Value;
            ScanNames();   // a file dropped in since Edit HUD opened is not overwritten
            string name = HudProfileNames.Unique(from + " copy", _names);
            if (!Write(name, Capture())) { ProfileStatus(NotSavedText); return; }
            _names.Add(name);
            HudProfileNames.Sort(_names);
            BuildNameTexts();
            ApplyFile(name);
            OpenRename();
            if (_log != null) _log.LogInfo("HUD profile: " + from + " duplicated as " + name + ".");
        }

        private float _deleteArmedUntil = -1f;
        private float _resetArmedUntil = -1f;
        // The armed click's time: a second click this soon is a double-click, not a yes (T-0321).
        private float _resetArmedAt = -1f;
        private const float ResetArmSeconds = 3f, ResetMinGap = 0.4f;
        // No line under the actions for a reset or a delete (T-1068): the word turns to SURE?, its hover says what goes,
        // and the HUD behind and the profile row show the result. Only a failure is said.
        private const string NotSavedText = "Profile not saved.";

        /// Reset profile (T-0303): the active profile back to the default look -
        /// every setting it holds (values shown, the column's place, Compact,
        /// Text size, the splits + results panels and their options) and every
        /// value back in the column with its label (T-0336). A second click within 3 s,
        /// as Delete (author, 2026-10-11); a second click within 0.4 s is a
        /// double-click and is ignored (T-0321).
        private void ResetProfile()
        {
            float now = Time.unscaledTime;
            if (now > _resetArmedUntil)
            {
                _resetArmedAt = now;
                _resetArmedUntil = now + ResetArmSeconds;
                return;
            }
            if (now - _resetArmedAt < ResetMinGap) return;
            _resetArmedUntil = -1f;
            CloseText();
            _renaming = false;
            string name = _activeCfg.Value;
            Apply(HudProfile.DefaultLook(), name);
            _dirty = false;
            _unread = false;   // asked for: written over whatever the file holds
            SaveProfile();
            ProfileStatus("");
            if (_log != null) _log.LogInfo("HUD layout reset: profile " + name + " back to the default look (values, labels, column, panels, Compact, Text size).");
        }

        private void DeleteProfile()
        {
            if (_names.Count <= 1) return;
            if (Time.unscaledTime > _deleteArmedUntil)
            {
                _deleteArmedUntil = Time.unscaledTime + 3f;
                return;
            }
            _deleteArmedUntil = -1f;
            _profileDd.Close();   // the list it holds is about to lose a name
            CloseText();
            _renaming = false;
            string name = _activeCfg.Value;
            try { SafeFile.Delete(PathOf(name)); }
            catch (Exception ex)
            {
                ProfileStatus("Not deleted: " + ex.Message);
                return;
            }
            _dirty = false;
            for (int i = 0; i < _names.Count; i++)
                if (string.Equals(_names[i], name, StringComparison.OrdinalIgnoreCase)) { _names.RemoveAt(i); break; }
            BuildNameTexts();
            ApplyFile(_names[0]);
            ProfileStatus("");
            if (_log != null) _log.LogInfo("HUD profile: " + name + " deleted - now " + _names[0] + ".");
        }

        private bool _renaming;
        private string _renameText = "";
        private string _renameProblem;
        private readonly GUIContent _renameProblemText = new GUIContent("");
        private readonly CaretEdit _renameEdit = new CaretEdit { Max = HudProfileNames.MaxLength };
        private readonly GUIContent _renameShown = new GUIContent("");

        private void OpenRename()
        {
            _renaming = true;
            _renameText = _activeCfg.Value;
            _renameProblem = null;
            _renameEdit.Begin(1, _renameText, false);   // typed on the row's value (T-0773)
        }

        private void ConfirmRename()
        {
            string from = _activeCfg.Value;
            string to = (_renameText ?? "").Trim();
            if (string.Equals(to, from, StringComparison.Ordinal)) { _renaming = false; return; }
            List<string> others = new List<string>();
            for (int i = 0; i < _names.Count; i++)
                if (!string.Equals(_names[i], from, StringComparison.OrdinalIgnoreCase)) others.Add(_names[i]);
            _renameProblem = HudProfileNames.Problem(to, others);
            if (_renameProblem != null) { _renameProblemText.text = _renameProblem; return; }

            FlushProfile();
            try
            {
                // A change of case only: through a temporary name (Windows' Move
                // treats the two names as the same file).
                string src = PathOf(from), dst = PathOf(to);
                if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
                {
                    string tmp = src + ".rename";
                    File.Move(src, tmp);
                    src = tmp;
                }
                File.Move(src, dst);
                DropLeftovers(PathOf(from));
            }
            catch (Exception ex)
            {
                _renameProblem = "Not renamed: " + ex.Message;
                _renameProblemText.text = _renameProblem;
                return;
            }
            _renaming = false;
            _activeCfg.Value = to;
            ScanNames();
            ProfileStatus("");
            if (_log != null) _log.LogInfo("HUD profile: " + from + " renamed to " + to + ".");
        }

        // --- the picker's words (Edit HUD's Profile page: HudWidgets.Pages) --------------------------------------------------

        private readonly GUIContent _activeText = new GUIContent("");
        // The profile row's list: profiles only (T-0774, mock T-0712-edithud.html profile).
        private readonly Dropdown _profileDd = new Dropdown();
        private DropdownItem[] _profileItems = new DropdownItem[0];
        private static readonly GUIContent NewText = new GUIContent("NEW");
        private static readonly GUIContent NewTip = new GUIContent("A new profile with the default HUD.");
        private static readonly GUIContent DuplicateText = new GUIContent("DUPLICATE");
        private static readonly GUIContent DuplicateTip = new GUIContent("A copy of this profile, to change without losing it.");
        private static readonly GUIContent RenameText = new GUIContent("RENAME");
        private static readonly GUIContent DeleteText = new GUIContent("DELETE");
        private static readonly GUIContent DeleteSureText = new GUIContent("SURE?");
        private static readonly GUIContent DeleteTip = new GUIContent("Deletes this profile's file. The last profile cannot be deleted.");
        /// The grey DELETE's why: one line beside it in the list's width (Data/GreyHint, T-2643).
        private static readonly GUIContent DeleteLastTip = new GUIContent("The last profile is kept");
        private static readonly GUIContent CancelText = new GUIContent("CANCEL");
        private bool _scannedForEdit;
    }
}
