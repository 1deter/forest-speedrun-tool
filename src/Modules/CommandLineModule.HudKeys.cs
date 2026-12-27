using System;
using System.Collections.Generic;
using ForestOverlay.Core;
using ForestOverlay.Data;
using ForestOverlay.Game;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // The command line's hud (Edit HUD's ticks) and rebind (Settings > KEYS' rows), by name (T-2196).
    public sealed partial class CommandLineModule
    {
        private const string NoKey = "none", DefaultKey = "default";

        private void DeclareHudAndKeys(CommandSet set)
        {
            set.Add(this, 22, new CommandDef
            {
                Name = "hud", Does = "Show or hide a part of the HUD", Keywords = "value item display edit", Examples = new[] { "hud speed", "hud timer off" },
                Args = HudArgs, Run = SwitchHud,
            });
            set.Add(this, 45, new CommandDef
            {
                Name = "rebind", Does = "Give an action another key", Keywords = "key hotkey change", Examples = new[] { "rebind abort run F6", "rebind abort run none" },
                Args = delegate
                {
                    return new List<CommandArg>
                    {
                        new CommandArg("action", ArgKind.Pick) { Values = RowNames },
                        new CommandArg("key", ArgKind.Word) { Hint = "F6, shift+f6, none or default", Values = KeysToGive, Check = RebindFault, IsName = KeyName },
                    };
                },
                Run = Rebind,
            });
        }

        // --- hud --------------------------------------------------------------------------------

        private List<CommandArg> HudArgs(IList<string> words)
        {
            HudWidgets hud = Host.Hud.Widgets;
            List<CommandValue> names = hud.TypedNames(Host, true);
            CommandValue named = words.Count > 1 ? CommandReader.Exact(words[1], names) : null;
            return new List<CommandArg>
            {
                new CommandArg("name", ArgKind.Pick) { Hint = "An item is added", NoMatch = words.Count > 1 ? "Nothing of the HUD is \u201c" + words[1] + "\u201d" : null, Values = delegate { return names; } },
                CommandArg.Switch(named != null && named.Info == "ON", true),
            };
        }

        private CommandOutcome SwitchHud(IList<string> a)
        {
            HudWidgets hud = Host.Hud.Widgets;
            bool was = hud.TypedOn(Host, a[0]), on = CommandArg.Wanted(a, 1, was);
            string why = hud.TypedSwitch(Host, a[0], on);
            if (why != null) return CommandOutcome.Not("HUD NOT CHANGED", why);
            return CommandOutcome.Done(a[0].ToUpperInvariant() + "  " + (was == on ? OnOff(on) : OnOff(was) + " > " + OnOff(on)));
        }

        private static string OnOff(bool on) { return on ? "ON" : "OFF"; }

        // --- rebind -----------------------------------------------------------------------------

        // The page's own test (SettingsModule.SyncKeys): its rows, an off feature's not.
        private bool OnKeysPage(HotkeyMap.Binding b)
        {
            return Host.Hotkeys.Shown(b) && KeyActions.HasRow(b.Id, Host.Hotkeys.Find("practice.goToSpot") != null, b.Key != KeyCode.None);
        }

        private List<CommandValue> RowNames()
        {
            IList<HotkeyMap.Binding> all = Host.Hotkeys.Bindings;
            List<CommandValue> l = new List<CommandValue>();
            for (int i = 0; i < all.Count; i++)
                if (OnKeysPage(all[i])) l.Add(new CommandValue(KeyActions.RowName(all[i].Id, all[i].Description), all[i].Name));
            return l;
        }

        private List<CommandValue> KeysToGive()
        {
            List<CommandValue> l = FreeKeys();
            l.Insert(0, new CommandValue(NoKey, ""));
            l.Insert(1, new CommandValue(DefaultKey, ""));
            return l;
        }

        private static bool Says(string text, string word) { return string.Equals(text, word, StringComparison.OrdinalIgnoreCase); }

        private string RebindFault(string text)
        {
            if (Says(text, NoKey) || Says(text, DefaultKey)) return null;
            ReadKeys();
            int held, key;
            return _keyWords.TryRead(text, out held, out key) ? null : "A key name like F6, none or default";
        }

        // As the page does it: a key that something else has is given all the same, and that is said.
        private CommandOutcome Rebind(IList<string> a)
        {
            const string not = "KEY NOT CHANGED";
            HotkeyMap map = Host.Hotkeys;
            HotkeyMap.Binding b = null;
            for (int i = 0; i < map.Bindings.Count && b == null; i++)
                if (OnKeysPage(map.Bindings[i]) && CommandReader.SameName(KeyActions.RowName(map.Bindings[i].Id, map.Bindings[i].Description), a[0])) b = map.Bindings[i];
            if (b == null) return CommandOutcome.Not(not, "it is not there now");
            int held = 0, key = 0;
            if (Says(a[1], DefaultKey)) { held = (int)b.DefaultHeld; key = (int)b.Default; }
            else if (!Says(a[1], NoKey))
            {
                ReadKeys();
                if (!_keyWords.TryRead(a[1], out held, out key)) return CommandOutcome.Not(not, "no such key");
                KeyCode k = (KeyCode)key;
                if (k == KeyCode.Escape || (b.Mode == KeyModes.Global && (k == KeyCode.Mouse0 || k == KeyCode.Mouse1)))
                    return CommandOutcome.Not(not, HotkeyMap.KeyName(k) + " cannot be bound");
            }
            string was = Shown(b);
            b.Set((KeyCode)held, (KeyCode)key);
            string now = Shown(b), also = "";
            HotkeyMap.Binding clash = map.Conflict(b.Held, b.Key, b);
            GameActions.Ensure(Ctx.Log);
            if (clash != null && map.Shown(clash)) also = "also used by " + KeyActions.RowName(clash.Id, clash.Description);
            else if (was != now && b.Mode == KeyModes.Global && b.Key != KeyCode.None && b.Held == KeyCode.None && GameUses(b.Key)) also = "also a game key";
            return CommandOutcome.Done(KeyActions.RowName(b.Id, b.Description).ToUpperInvariant() + "  " + (was == now ? now : was + " > " + now), also);
        }

        private static string Shown(HotkeyMap.Binding b) { return b.Key == KeyCode.None ? "NO KEY" : b.Name.ToUpperInvariant(); }
    }
}
