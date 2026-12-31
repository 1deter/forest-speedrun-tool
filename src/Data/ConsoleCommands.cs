using System;
using System.Collections.Generic;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The game's own console commands on the command line (T-1443; read from
    // IL, tasks/notes/console-commands-2026-12-22.tsv): each method of
    // TheForest.DebugConsole and what it takes, as `_method|argument`:
    //
    //   (nothing)     no argument
    //   =on off       one of these words, exactly so
    //   #0-5          a whole number in the range
    //   ?A number     free text, with these grey words
    //   @Some.Type    a name of that enum of the game's
    //   ...!          cannot be left out (the game reads it without a look)
    //
    // The words come from what the code compares with, not from its usage
    // lines, which are wrong in places. Whether one is offered is decided
    // from its code when the game runs (Fault below, Game/GameConsole).
    // Pure.
    // ------------------------------------------------------------------
    public static class ConsoleCommands
    {
        /// Never offered: they run code or a file, send something out, leave the game under the
        /// player's feet, fill the memory, belong to the console's own window, or do nothing that lasts.
        public static readonly string[] Never =
        {
            "_eval", "_loadDebugConsoleMod", "_resetInputAxes",
            "_reporterrorsnow", "_reportwarningsnow", "_reportlogsnow", "_joinSteamLobby", "_netSpawnPlayer",
            "_loadlevel", "_addmemory", "_runMacro",
            "_help", "_clear", "_toggleOverlay", "_togglePlayerStats",
            "_terrainPixelError",   // PlayerPreferences.Update writes the option's own value over it each frame (T-2204)
        };

        /// Run in game on a console that is not awake (2026-12-22): offered whatever their code looks like.
        public static readonly string[] Proven = { "_caveLight", "_checkDay" };

        /// They destroy something: Enter twice.
        private static readonly string[] Wiping =
        {
            "clearsaveslot", "Empties save slots",
            "clearallsettings", "Resets every game setting",
            "resetstatsandachievements", "Resets Steam stats and achievements",
            "save", "Overwrites the save",
        };

        public static string Wipes(string name)
        {
            for (int i = 0; i < Wiping.Length; i += 2) if (Wiping[i] == name) return Wiping[i + 1];
            return null;
        }

        public static string NameOf(string method) { return method.Substring(1).ToLowerInvariant(); }

        public static string MethodOf(string row)
        {
            int bar = row.IndexOf('|');
            return bar < 0 ? row : row.Substring(0, bar);
        }

        /// The argument of a row; null when it takes none. `names`: an enum type's names.
        public static CommandArg ArgOf(string row, Func<string, string[]> names)
        {
            int bar = row.IndexOf('|');
            if (bar < 0) return null;
            string a = row.Substring(bar + 1);
            bool needed = a.EndsWith("!", StringComparison.Ordinal);
            if (needed) a = a.Substring(0, a.Length - 1);
            string rest = a.Substring(1);
            CommandArg arg;
            if (a[0] == '=' || a[0] == '@')
            {
                string[] words = a[0] == '=' ? rest.Split(' ') : names(rest);
                arg = CommandArg.Words(a[0] == '=' && words.Length <= 3 ? string.Join(" | ", words) : "word", words, null);
                if (words.Length <= 3) arg.NoMatch = string.Join(" or ", words);
            }
            else if (a[0] == '#')
            {
                int dash = rest.IndexOf('-');
                arg = CommandArg.Num("number", int.Parse(rest.Substring(0, dash)), int.Parse(rest.Substring(dash + 1)), true);
            }
            else arg = new CommandArg(rest == "A number" ? "number" : "text", ArgKind.Text) { Hint = rest == "A number" ? "" : rest };
            arg.Optional = !needed;
            return arg;
        }

        /// The words that command `name` knows; none when it takes no fixed words.
        public static string[] WordsOf(string name)
        {
            for (int i = 0; i < Rows.Length; i++)
            {
                int at = Rows[i].IndexOf("|=", StringComparison.Ordinal);
                if (at > 0 && NameOf(MethodOf(Rows[i])) == name) return Rows[i].Substring(at + 2).Split(' ');
            }
            return new string[0];
        }

        /// What the code of a command does that a console which never woke up cannot do.
        public sealed class Facts
        {
            /// Starts a coroutine or a delayed call.
            public bool Later;
            /// The first field of the console it reads that only its start, or the scene, fills ("" none).
            public string Field = "";
            /// The first field it sets that the console's frame or window reads ("" none): there it is shown, or done.
            public string Shown = "";
            /// Its code could not be read.
            public string Unread = "";
        }

        /// Why a command is not offered; null when it is.
        public static string Fault(string method, Facts f)
        {
            if (Array.IndexOf(Proven, method) >= 0) return null;
            if (f.Unread.Length > 0) return "not read: " + f.Unread;
            if (f.Later) return "goes on after the call";
            if (f.Field.Length > 0) return "needs " + f.Field;
            return f.Shown.Length > 0 ? "left to the console's window: " + f.Shown : null;
        }

        // How the game says that it did not do it ("'Armsy' not found, cancelling goto").
        private static readonly string[] Refusals = { "not found", "cancelling", "canceling", "could not", "couldn't", "cannot", "can't", "invalid", "unknown", "failed" };

        // Not every usage line begins with "usage": some are only the command and what it takes: "allowAsync <on|off>".
        private static bool Syntax(string line, string name)
        {
            int open = line.IndexOf('<');
            if (open < 0 || line.IndexOf('>', open) < 0) return false;
            return line.IndexOf('|', open) > open || line.StartsWith(name + " ", StringComparison.OrdinalIgnoreCase);
        }

        /// What the game answered to `name`: its first line, without the "$> " in front. `refused`: it said
        /// that it did not do it, or only how the command is written.
        public static string Answer(string name, IList<string> lines, out bool refused)
        {
            refused = false;
            string first = "";
            for (int i = 0; i < lines.Count; i++)
            {
                string l = (lines[i] ?? "").Trim();
                if (l.StartsWith("$>", StringComparison.Ordinal)) l = l.Substring(2).Trim();
                int end = l.IndexOf('\n');
                if (end >= 0) l = l.Substring(0, end).Trim();
                if (l.Length == 0) continue;
                if (l.StartsWith("usage", StringComparison.OrdinalIgnoreCase)) refused = true;
                // the rest in its first line only: a list may well hold such words and signs
                if (first.Length == 0 && Syntax(l, name)) refused = true;
                for (int k = 0; first.Length == 0 && k < Refusals.Length; k++) if (l.IndexOf(Refusals[k], StringComparison.OrdinalIgnoreCase) >= 0) refused = true;
                if (first.Length == 0) first = l.Length > AnswerMax ? l.Substring(0, AnswerMax) + "..." : l;
            }
            return first;
        }

        private const int AnswerMax = 120;

        /// The clock (TheForestAtmosphere.TimeOfDay, degrees: 0 noon, 90 dusk, 270 dawn) at an hour.
        /// The game counts a day while it stands at 266 to 270 (game-notes *Clock, sway*): just past it then.
        public static float Degrees(float hour)
        {
            float d = (((hour - 12f) * 15f) % 360f + 360f) % 360f;
            return d >= 265f && d < 271f ? 271f : d;
        }

        public static readonly string[] Times = { "morning", "noon", "evening", "night" };
        private static readonly float[] Hours = { 8f, 12f, 17f, 22f };

        /// The hour a word or a number names.
        public static float Hour(string when)
        {
            int i = Array.IndexOf(Times, when);
            float h;
            return i >= 0 ? Hours[i] : CommandReader.TryNumber(when, out h) ? h : 12f;
        }

        public static readonly string[] Rows =
        {
            "_toggleWorkScheduler|=toggle on off",
            "_toggleCullingGrid|=toggle on off",
            "_wsscaling|=off on",
            "_LODManagerScaling|=toggle off on",
            "_deviceDebugInformation|=on off",
            "_instancingTestSpawn|?Amount, scale x y z",
            "_caveLight|=on off",
            "_allowSunshine|=on off",
            "_allowCulling|=on off",
            "_allowDepthBuffer|=on off",
            "_allowPostProcessing|=on off",
            "_forceRenderingPath|=VERTEXLIT FORWARD DEFERREDLIGHTING DEFERREDSHADING USEPLAYERSETTINGS",
            "_setVrRenderScale|?A number",
            "_spawnitem|?Item name or id",
            "_spawnanimal|=rabbit lizard deer turtle tortoise raccoon squirrel boar crocodile",
            "_spawnanimalquiet|=rabbit lizard deer turtle tortoise raccoon squirrel boar crocodile",
            "_spawnmutant|=male female female_skinny male_skinny pale pale_skinny fireman vags armsy baby fat skinnedMale",
            "_spawnRegularFamily",
            "_spawnPaintedFamily",
            "_spawnSkinnedFamily",
            "_spawnSkinnyFamily",
            "_count|?Component name",
            "_counttag|?Tag",
            "_enablego|?Object name",
            "_disablego|?Object name",
            "_togglego|?Object name",
            "_destroy|?Object name",
            "_save",
            "_listitems",
            "_additem|?Item name or id",
            "_removeitem|?Item name or id",
            "_spawnpickup|?Item name or id",
            "_spawnAllPickups",
            "_addAllItems",
            "_listClothing",
            "_removeAllItems",
            "_addAllStoryItems",
            "_removeAllStoryItems",
            "_sheenAllItems",
            "_infection|=on off",
            "_fastStart|=on off",
            "_decaynextmeat",
            "_veganmode|=on off",
            "_loghack|=on off",
            "_itemhack|=on off",
            "_energyhack|=on off",
            "_antialiasing|=toggle on off",
            "_ambientocclusion|=toggle on off",
            "_motionblur|=toggle on off",
            "_godmode|=toggle off on",
            "_cancelallghosts",
            "_selectBlueprint|@TheForest.Buildings.Creation.BuildingTypes",
            "_buildallghosts",
            "_placebuiltobjects|?Name, number!",
            "_placeallghosts",
            "_buildhack|=toggle off on",
            "_survival|=on off",
            "_unlimitedHairspray|=on off",
            "_workscheduler|=try notry",
            "_pmActiveStateLabels|=on off",
            "_timescale|?A number",
            "_gametimescale|?A number",
            "_hitlocalplayer|?A number",
            "_killlocalplayer",
            "_killmefast",
            "_revivelocalplayer",
            "_setExitedEndGame|=on off",
            "_setSkill|?runtime, lungtime or ath, then a number",
            "_setstat|?full, or Health, Stamina, Energy, Fullness and a number",
            "_StewComboVerbose|=on off",
            "_setrainbonus|?A number",
            "_getGameMode",
            "_setGameMode|=standard mod creative",
            "_setDifficultyMode|=peaceful normal hard hardsurvival",
            "_setPlayerVariation|?A number",
            "_setPlayerTShirtMat|?A number",
            "_setVariationExtra|=Default Jacket Blacksuit Vest Hoodie Beanie1 Beanie2 Beanie3 ShirtOpen ShirtClosed JacketLow HoodieUp",
            "_addClothingById|?A number",
            "_addClothingOutfitRandom",
            "_findPassenger|?A number",
            "_follow|?Object name",
            "_followStop",
            "_goto|?Object name, or x y z",
            "_gototag|?Tag",
            "_gotoEnemy",
            "_sendMessageTo|?player or an object, then the message",
            "_profilersnapshot",
            "_profilersample|=on off",
            "_unloadUnusedAssets",
            "_filteraudio|?Words, blank: no filter",
            "_refreshEntities",
            "_listActiveEntities",
            "_checkFrozenEntities",
            "_checkAttachedEntities",
            "_detachFrozenEntities",
            "_spawnenemy|=worm male_skinny female_skinny skinny_pale male female fireman dynamiteman pale armsy vags baby fat girl",
            "_killclosestenemy",
            "_knockDownclosestenemy",
            "_killclosestanimal",
            "_greebledRocksCollision|=on off",
            "_revealCaveMap",
            "_fakeHitPlayer",
            "_killallenemies",
            "_killAllWorms",
            "_killallanimals",
            "_killEndBoss",
            "_resetAllEnemies",
            "_speedyrun|=on off",
            "_vrFps",
            "_poison",
            "_checkExitMenu",
            "_enemies|=toggle off on",
            "_debugVignetteController",
            "_refreshVignetteController",
            "_setWindIntensity|?A number!",
            "_profile|=a off",
            "_motionblurSamples|?A number!",
            "_setShadowLevel|#0-5!",
            "_setDrawDistance|#0-5!",
            "_toggleVSync",
            "_toggleFPSDisplay",
            "_toggleOcclusionCulling",
            "_terrainRender|=off on",
            "_physics30Fps|=on off",
            "_targetFrameRate|?A number!",
            "_invisible|=off on",
            "_playernetanimator|=off on",
            "_capsulemode|=on off",
            "_animals|=toggle off on",
            "_spawnDebugEnemy",
            "_netAnimator|=on off",
            "_netDebugLod|=on off",
            "_netSkinnedBones|=1 2 4",
            "_netSetDefaultMaterial",
            "_birds|=off on",
            "_astar|=off on",
            "_useRigidBodyRotation|=on off",
            "_setCurrentDay|?A number!",
            "_advanceday",
            "_checkDay",
            "_forcerain|=light medium heavy cloud sunny storm",
            "_showgamestats",
            "_plantallgardens",
            "_growalldirtpiles",
            "_togglesheenbillboards|=on off",
            "_inspectgo|?Object name",
            "_getlayerculldistance|?Layer name",
            "_setlayerculldistance|?Layer name, distance",
            "_showworldposfor|?Type name",
            "_hideworldposfor|?Type name",
            "_clearsaveslot|?all, sp 1 or mp 1",
            "_cutdowntrees|?count, a number or a percent",
            "_coopSweepGrid",
            "_cutgrass|?A number!",
            "_debugFullDamage",
            "_growgrass|?Radius, layer, amount!",
            "_clearallsettings",
            "_testeventmask",
            "_dumplobbyinfo",
            "_gccollect",
            "_logTextures|?Seconds between",
            "_resetStatsAndAchievements|?all, or an achievement",
            "_achievementLogLevel|=none log error all",
            "_diagRenderers|=all",
            "_toggleLowerShadowsAtExtremeLightAngles|=on off",
            "_scionEyeAdaption|=on off",
            "_allowAsync|=on off",
            "_lightingTimeOfDayOverride|?off, morning, noon, sunset, night or HH:MM",
            "_buildermode|=on off",
        };
    }
}
