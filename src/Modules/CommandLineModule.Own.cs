using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // The command line's help, bind / unbind and alias / unalias (T-1442). A bound line is a bind of
    // the overlay's own (Core/HotkeyMap.AddOwn), so its row is on Settings > KEYS under COMMANDS,
    // where it is rebound and cleared like any other; both kinds are kept in commands.txt.
    public sealed partial class CommandLineModule
    {
        private OwnCommands _own = new OwnCommands();
        private readonly List<HotkeyMap.Binding> _keys = new List<HotkeyMap.Binding>();   // beside _own.Keys, its lines
        private int _nextKey = 1;
        private bool _unread;   // the file is there but could not be read: it is not written over
        private KeyWords _keyWords;
        private KeyCode[] _allKeys;
        private string _helpFor;

        private void DeclareOwn(CommandSet set)
        {
            set.Add(this, 40, new CommandDef
            {
                Name = "bind", Does = "Put a command on a key", Keywords = "key hotkey shortcut", Examples = new[] { "bind F6 open settings" },
                Args = delegate
                {
                    return new List<CommandArg>
                    {
                        new CommandArg("key", ArgKind.Word) { Hint = "F6, or shift+f6", Values = FreeKeys, Check = KeyFault, IsName = KeyName },
                        new CommandArg("command", ArgKind.Line),
                    };
                },
                Run = BindLine,
            });
            set.Add(this, 50, new CommandDef
            {
                Name = "unbind", Does = "Take a command off its key", Keywords = "key remove",
                Args = delegate { return new List<CommandArg> { new CommandArg("key", ArgKind.Pick) { Hint = _keys.Count == 0 ? "No command is on a key" : "", Values = BoundKeys, Check = delegate(string k) { return BoundTo(k) == null ? "No command on that key" : null; } } }; },
                Run = UnbindKey,
            });
            set.Add(this, 60, new CommandDef
            {
                Name = "alias", Does = "Name a command", Keywords = "macro shortcut save", Examples = new[] { "alias menu open settings" },
                Args = delegate { return new List<CommandArg> { new CommandArg("name", ArgKind.Word) { Hint = "One word of your own", Check = NameFault }, new CommandArg("command", ArgKind.Line) }; },
                Run = NameLine,
            });
            set.Add(this, 70, new CommandDef
            {
                Name = "unalias", Does = "Remove a named command", Keywords = "delete",
                Args = delegate { return new List<CommandArg> { new CommandArg("name", ArgKind.Pick) { Hint = _own.Names.Count == 0 ? "No named command yet" : "", Values = OwnNames, NoMatch = "No command of yours by that name" } }; },
                Run = Unname,
            });
            set.Add(this, 900, new CommandDef
            {
                Name = "help", Does = "Every command, or one in full", Keywords = "? commands list how", Examples = new[] { "help", "help set" },
                Args = delegate { return new List<CommandArg> { new CommandArg("command", ArgKind.Pick) { Optional = true, Values = CommandNames } }; },
                // typed alone the line shows it itself; from a key or a chain it is shown once that has run
                Run = delegate(IList<string> a) { _helpFor = a.Count > 0 ? a[0] : ""; return CommandOutcome.Quiet; },
            });
            set.Own = OwnDefs;
        }

        // --- help -----------------------------------------------------------------------------

        private List<CommandValue> CommandNames()
        {
            List<CommandDef> all = Ctx.Commands.Reader().Commands;
            List<CommandValue> l = new List<CommandValue>();
            for (int i = 0; i < all.Count; i++) l.Add(new CommandValue(all[i].Name, all[i].Own ? all[i].Line : all[i].Does));
            return l;
        }

        private void ShowHelp()
        {
            if (!PanelOpen) TogglePanel();
            if (PanelOpen) _s.ShowHelp(_helpFor);
            _helpFor = null;
        }

        // --- named lines ----------------------------------------------------------------------

        private List<CommandDef> OwnDefs()
        {
            List<CommandDef> l = new List<CommandDef>();
            for (int i = 0; i < _own.Names.Count; i++) l.Add(new CommandDef { Name = _own.Names[i].Key, Line = _own.Names[i].Line });
            return l;
        }

        private List<CommandValue> OwnNames() { return Values(_own.Names); }

        private static List<CommandValue> Values(List<OwnCommands.Pair> pairs)
        {
            List<CommandValue> l = new List<CommandValue>();
            for (int i = 0; i < pairs.Count; i++) l.Add(new CommandValue(pairs[i].Key, pairs[i].Line));
            return l;
        }

        private string NameFault(string name)
        {
            string bad = OwnCommands.NameFault(name);
            if (bad != null) return bad;
            CommandDef taken = Ctx.Commands.Reader().Find(name);
            return taken != null && !taken.Own ? name + " is taken" : null;
        }

        private CommandOutcome NameLine(IList<string> a)
        {
            string name = a[0].ToLowerInvariant();
            bool had = OwnCommands.IndexOf(_own.Names, name) >= 0;
            OwnCommands.Put(_own.Names, name, a[1]);
            return Saved(had ? "COMMAND " + name.ToUpperInvariant() + " CHANGED" : "NEW COMMAND " + name.ToUpperInvariant(), a[1]);
        }

        private CommandOutcome Unname(IList<string> a)
        {
            OwnCommands.Drop(_own.Names, a[0]);
            return Saved("COMMAND " + a[0].ToUpperInvariant() + " REMOVED", "");
        }

        // --- lines on keys --------------------------------------------------------------------

        // Unity's keys once each, but a pad's.
        private void ReadKeys()
        {
            if (_keyWords != null) return;
            List<string> names = new List<string>();
            List<int> codes = new List<int>();
            List<KeyCode> keys = new List<KeyCode>();
            foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
            {
                if (k == KeyCode.None || k >= KeyCode.JoystickButton0 || keys.Contains(k)) continue;
                keys.Add(k);
                names.Add(k.ToString());
                codes.Add((int)k);
            }
            _allKeys = keys.ToArray();
            _keyWords = new KeyWords(names.ToArray(), codes.ToArray());
        }

        // a key's name, taken or not: `bind p` keeps P and says who has it
        private bool KeyName(string text)
        {
            ReadKeys();
            int held, key;
            return _keyWords.TryRead(text, out held, out key);
        }

        private string KeyFault(string text)
        {
            ReadKeys();
            int held, key;
            if (!_keyWords.TryRead(text, out held, out key)) return "A key name, like F6";
            GameActions.Ensure(Ctx.Log);
            return Unfree((KeyCode)held, (KeyCode)key);
        }

        private string Unfree(KeyCode held, KeyCode key)
        {
            if (key == KeyCode.Escape || key == KeyCode.Mouse0 || key == KeyCode.Mouse1) return HotkeyMap.KeyName(key) + " cannot be bound";
            HotkeyMap.Binding has = Host.Hotkeys.Conflict(held, key, null);
            if (has != null) return HotkeyMap.Name(held, key) + " has " + KeyPage.Label(has.Id, has.Description);
            return held == KeyCode.None && GameUses(key) ? HotkeyMap.Name(held, key) + " is a game key" : null;
        }

        // The game's own default keys; a few that every install has while Rewired is not read yet.
        private bool GameUses(KeyCode key)
        {
            if (GameActions.Table != null) return GameActions.Table.Total(key.ToString()) > 0;
            return key == KeyCode.W || key == KeyCode.A || key == KeyCode.S || key == KeyCode.D || key == KeyCode.E || key == KeyCode.Space || key == KeyCode.Tab;
        }

        // Not offered, though they can be typed: signs that need Shift (Unity has them as keys), and the keys
        // that text, lists and replays use. Nor the mouse's buttons.
        private static bool Awkward(KeyCode k)
        {
            if (k >= KeyCode.Mouse0 && k <= KeyCode.Mouse6) return true;
            switch (k)
            {
                case KeyCode.Exclaim: case KeyCode.DoubleQuote: case KeyCode.Hash: case KeyCode.Dollar: case KeyCode.Ampersand:
                case KeyCode.LeftParen: case KeyCode.RightParen: case KeyCode.Asterisk: case KeyCode.Plus: case KeyCode.Colon:
                case KeyCode.Less: case KeyCode.Greater: case KeyCode.Question: case KeyCode.At: case KeyCode.Caret: case KeyCode.Underscore:
                case KeyCode.Backspace: case KeyCode.UpArrow: case KeyCode.DownArrow: case KeyCode.LeftArrow: case KeyCode.RightArrow:
                    return true;
            }
            return false;
        }

        // The keys nothing uses, the F row first.
        private List<CommandValue> FreeKeys()
        {
            ReadKeys();
            GameActions.Ensure(Ctx.Log);
            List<CommandValue> l = new List<CommandValue>();
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < _allKeys.Length; i++)
                    if ((_allKeys[i] >= KeyCode.F1 && _allKeys[i] <= KeyCode.F15) == (pass == 0) && !Awkward(_allKeys[i]) && Unfree(KeyCode.None, _allKeys[i]) == null)
                        l.Add(new CommandValue(HotkeyMap.KeyName(_allKeys[i]), ""));
            return l;
        }

        private List<CommandValue> BoundKeys()
        {
            List<CommandValue> l = new List<CommandValue>();
            for (int i = 0; i < _keys.Count; i++) l.Add(new CommandValue(_keys[i].Name, _keys[i].Description));
            return l;
        }

        private string KeyOf(string line)
        {
            for (int i = 0; i < _keys.Count; i++) if (_keys[i].Description == line) return _keys[i].Name;
            return "";
        }

        private CommandOutcome BindLine(IList<string> a)
        {
            int held, key;
            ReadKeys();
            if (!_keyWords.TryRead(a[0], out held, out key)) return CommandOutcome.Not("KEY NOT SET", "no such key");
            HotkeyMap.Binding b = PutOnKey((KeyCode)held, (KeyCode)key, a[1]);
            return Saved(b.Name.ToUpperInvariant() + " BOUND", a[1]);
        }

        private HotkeyMap.Binding PutOnKey(KeyCode held, KeyCode key, string line)
        {
            HotkeyMap.Binding b = Host.Hotkeys.AddOwn(HotkeyMap.OwnPrefix + _nextKey++, held, key, line, delegate { _pressed.Add(line); });
            b.Changed = delegate { KeyChanged(b); };
            _keys.Add(b);
            return b;
        }

        // During a run a line on a key waits for the pause menu, as the command line itself does.
        private void RunPressed(string line)
        {
            if (!Host.RunWindowAllowed()) { Ctx.Notice.ShowKey(NoticeKind.NotDone, "COMMAND NOT RUN", "pause first", "ESC", "Pause"); return; }
            _stay = _uiWasHidden = false;   // no line was opened for it
            Execute(line, false);
        }

        // Settings > KEYS gave the line another key, or none: then it is off its key as after unbind.
        private void KeyChanged(HotkeyMap.Binding b)
        {
            Ctx.Log.LogInfo("Command line: " + (b.Key == KeyCode.None ? "no key" : b.Name) + " for " + b.Description + " (Settings > KEYS).");
            if (b.Key == KeyCode.None) Release(b);
            Save();
        }

        private void Release(HotkeyMap.Binding b)
        {
            Host.Hotkeys.RemoveOwn(b);
            _keys.Remove(b);
        }

        private CommandOutcome UnbindKey(IList<string> a)
        {
            HotkeyMap.Binding b = BoundTo(a[0]);
            if (b == null) return CommandOutcome.Not("KEY NOT FREED", "no command on it");
            string name = b.Name.ToUpperInvariant();
            while (b != null) { Release(b); b = BoundTo(a[0]); }   // Settings > KEYS lets two share it
            return Saved(name + " FREE", "");
        }

        // The runner's bind on the key typed as `text`; null: none.
        private HotkeyMap.Binding BoundTo(string text)
        {
            ReadKeys();
            int held, key;
            if (!_keyWords.TryRead(text, out held, out key)) return null;
            for (int i = 0; i < _keys.Count; i++) if ((int)_keys[i].Key == key && (int)_keys[i].Held == held) return _keys[i];
            return null;
        }

        // --- the file -------------------------------------------------------------------------

        private string OwnPath { get { return Path.Combine(Ctx.ConfigDirectory, OwnCommands.FileName); } }

        private CommandOutcome Saved(string what, string why)
        {
            if (!Save()) why += (why.Length > 0 ? ", " : "") + "for this session, commands.txt not written";
            return CommandOutcome.Done(what, why);
        }

        private bool Save()
        {
            if (_unread) return false;
            _own.Keys.Clear();
            for (int i = 0; i < _keys.Count; i++) _own.Keys.Add(new OwnCommands.Pair { Key = HotkeyMap.Text(_keys[i].Held, _keys[i].Key), Line = _keys[i].Description });   // two may be on one key
            try { SafeFile.WriteAllText(OwnPath, _own.Format(), Encoding.UTF8); return true; }
            catch (Exception ex) { Ctx.Log.LogWarning("Command line: " + OwnCommands.FileName + " not written: " + ex.Message); return false; }
        }

        private void LoadOwn()
        {
            int bad = 0;
            try
            {
                SafeFile.Recover(OwnPath);
                if (!File.Exists(OwnPath)) return;
                _own = OwnCommands.Parse(File.ReadAllText(OwnPath), out bad);
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Command line: " + OwnCommands.FileName + " not read: " + ex.Message); _unread = true; return; }
            for (int i = 0; i < _own.Keys.Count; i++)
            {
                KeyCode held, key;
                if (HotkeyMap.Parse(_own.Keys[i].Key, out held, out key) && key != KeyCode.None) PutOnKey(held, key, _own.Keys[i].Line);
                else { bad++; _own.Kept.Add("bind " + CommandReader.Quoted(_own.Keys[i].Key) + " " + _own.Keys[i].Line); }
            }
            Ctx.Log.LogInfo("Command line: " + _own.Names.Count + " named, " + _keys.Count + " on keys" + (bad > 0 ? ", " + bad + " line(s) of " + OwnCommands.FileName + " not read." : "."));
        }
    }
}
