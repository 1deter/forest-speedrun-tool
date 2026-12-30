using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Run categories (phase 4): the text the site serves, each feature's
    // policy, the game a category asks for, and the report's new lines.
    // ------------------------------------------------------------------
    public class RunCategoryTests
    {
        [Fact]
        public void RoundTrips_DefaultsNotWritten()
        {
            RunCategory c = new RunCategory { Id = "manhunt", Name = "Manhunt", Version = 3, Status = "published", Multiplayer = "yes", AntiSplice = false, Spot = "s-0123456789ab" };
            Assert.True(c.SetPolicy("logs", RunCategory.Forced));
            Assert.True(c.SetPolicy("go", RunCategory.Allowed));
            Assert.False(c.SetPolicy("go", RunCategory.Forced));      // an action is never forced on
            Assert.False(c.SetPolicy("nonsense", RunCategory.Allowed));
            c.SetPolicy("godmode", RunCategory.Locked);               // its default: not written
            Assert.False(c.SetPolicy("reload", RunCategory.Forced));   // gone in T-0759: no category sets the reload
            c.Banned.Add("OOB");
            c.Rules.Add("-Time starts\nwhen moving");                  // a newline cannot break the format
            c.Rules.Add("");

            string text = c.Format();
            Assert.DoesNotContain("feature godmode", text);
            List<RunCategory> back = RunCategory.Parse("﻿" + text.Replace("\n", "\r\n"));
            Assert.Single(back);
            RunCategory b = back[0];
            Assert.Equal(("manhunt", "Manhunt", 3, "published", "yes", false, "s-0123456789ab"),
                         (b.Id, b.Name, b.Version, b.Status, b.Multiplayer, b.AntiSplice, b.Spot));
            Assert.True(b.IsForced("logs"));
            Assert.Equal(RunCategory.Allowed, b.Policy("go"));
            Assert.True(b.IsLocked("godmode"));
            Assert.Equal(new[] { "OOB" }, b.Banned);
            Assert.Equal(new[] { "-Time starts when moving", "" }, b.Rules);
            Assert.Equal(text, b.Format());
        }

        [Fact]
        public void Moves_UndecidedUntilTicked_RoundTrip_AndGiveTheRule()
        {
            RunCategory c = new RunCategory { Id = "any", Name = "Any%" };
            Assert.DoesNotContain("move ", c.Format());                 // nothing decided: not written
            Assert.Equal("", c.MovePolicy("bomb-boost"));
            Assert.Empty(c.MoveRules());
            Assert.True(c.SetMove("bomb-boost", RunCategory.MoveBanned));
            Assert.True(c.SetMove("clip", RunCategory.Allowed));
            Assert.True(c.SetMove("lift", RunCategory.MoveBanned));
            Assert.True(c.SetMove("lift", ""));                         // taken back
            Assert.False(c.SetMove("huge-speed", RunCategory.MoveBanned));   // a number, not a move
            Assert.False(c.SetMove("clip", RunCategory.Forced));

            RunCategory b = RunCategory.Parse(c.Format() + "move from-a-newer-site = banned\nmove cave-force-load = maybe\n")[0];
            Assert.Equal(("banned", "allowed", "", ""), (b.MovePolicy("bomb-boost"), b.MovePolicy("clip"), b.MovePolicy("lift"), b.MovePolicy("cave-force-load")));
            Assert.Equal(c.Format(), b.Format());
            Assert.Equal(new[] { "No bomb boosts" }, b.MoveRules().ToArray());

            // Said already in the same words: not twice.
            b.SetMove("clip", RunCategory.MoveBanned);
            b.Rules.Add("-No clipping through walls (including if you stay in bounds)");
            Assert.Equal(new[] { "No bomb boosts" }, b.MoveRules().ToArray());
            b.Banned.Add("The explosives glitch");                      // may be the same move, not the same words
            Assert.Equal(new[] { "No bomb boosts" }, b.MoveRules().ToArray());
            Assert.Equal("The explosives glitch", b.BannedTextFor("bomb-boost"));
            Assert.Null(b.BannedTextFor("lift"));
        }

        [Fact]
        public void Moves_ARuleThatBansOneByName_SaysItAlready()   // T-2805
        {
            RunCategory c = new RunCategory { Id = "neg" };
            c.Rules.Add("-No Explosives glitch");
            c.Rules.Add("-Bomb boosts and clipping through walls are fine");
            c.SetMove("bomb-boost", RunCategory.MoveBanned);
            Assert.Equal("-No Explosives glitch", c.RuleBanning("bomb-boost"));
            Assert.Empty(c.MoveRules());
            Assert.Null(c.RuleBanning("clip"));
            Assert.Null(c.RuleBanning("huge-speed"));
        }

        [Fact]
        public void Difficulty_NormalOrHard_IsEitherOfTheTwo()   // 100%, T-2805
        {
            RunCategory c = new RunCategory { Id = "hundred", Difficulty = RunCategory.NormalOrHard, Creative = "no" };
            Assert.Contains("difficulty = normal, hard\n", c.Format());
            RunCategory b = RunCategory.Parse(c.Format())[0];
            Assert.Equal((RunCategory.NormalOrHard, "Normal or Hard"), (b.Difficulty, b.DifficultyText));
            Assert.Equal(new[] { "Normal", "Hard", "HardSurvival" }, b.NewGameDifficulties());
            foreach (string ok in b.NewGameDifficulties()) Assert.Empty(b.GameMismatch(ok, false, false));
            Assert.Equal(new[] { "the category is played on Normal or Hard, the game was Peaceful" }, b.GameMismatch("Peaceful", false, false).ToArray());
            Assert.Single(b.GameMismatch("", false, false));
            b.Creative = "yes";
            Assert.True(b.CreativeUnmeetable);
            Assert.Equal("", new RunCategory().DifficultyText);
        }

        // The keys are the detector's kinds (the site links the category's file, not the detector).
        [Fact]
        public void Moves_AreTheDetectorsKinds()
        {
            Assert.Equal(new[] { MoveDetector.BombBoost, MoveDetector.CaveForceLoad, MoveDetector.FallDamageCancel, MoveDetector.LiftKind, MoveDetector.ClipKind },
                         System.Array.ConvertAll(RunCategory.Moves, m => m.Key));
            foreach (RunCategory.Move m in RunCategory.Moves)
            {
                Assert.NotEqual(m.Key, RunAudit.MoveLabel(m.Key));
                Assert.Contains(m.Stems[0], m.Rule.ToLowerInvariant());
            }
        }

        [Fact]
        public void Parse_SkipsBadIds_UnknownValuesFallBack()
        {
            List<RunCategory> list = RunCategory.Parse("[category]\nid = Bad Id\n\n[category]\nid = ok\ndifficulty = nightmare\nfeature godmode = sometimes\nfuture = x\n");
            Assert.Single(list);
            Assert.Equal("any", list[0].Difficulty);
            Assert.True(list[0].IsLocked("godmode"));
        }

        [Fact]
        public void Start_NewGameRoundTrips_HandIsTheDefaultAndNotWritten()
        {
            RunCategory c = new RunCategory { Id = "any-hard", Difficulty = "hard", Start = RunCategory.StartNewGame };
            string text = c.Format();
            Assert.Contains("start = newgame\n", text);
            RunCategory b = RunCategory.Parse(text)[0];
            Assert.True(b.StartsAsNewGame);
            Assert.Equal(new[] { "Hard", "HardSurvival" }, b.NewGameDifficulties());
            Assert.Equal(text, b.Format());

            List<RunCategory> list = RunCategory.Parse("[category]\nid = a\n\n[category]\nid = b\nstart = sometimes\n");
            Assert.False(list[0].StartsAsNewGame);
            Assert.False(list[1].StartsAsNewGame);   // an unknown value falls back to by hand
            Assert.DoesNotContain("start =", list[1].Format());
            Assert.Equal(new[] { "Peaceful", "Normal", "Hard", "HardSurvival", "Creative" }, list[0].NewGameDifficulties());
            Assert.Equal(new[] { "Normal" }, new RunCategory { Difficulty = "normal" }.NewGameDifficulties());
        }

        [Fact]
        public void NewGameDifficulties_Creative_FollowsTheCategorysCreativeField()
        {
            Assert.Equal(new[] { "Creative" }, new RunCategory { Creative = "yes" }.NewGameDifficulties());
            Assert.Equal(new[] { "Creative" }, new RunCategory { Creative = "yes", Difficulty = "peaceful" }.NewGameDifficulties());
            Assert.Equal(new[] { "Peaceful", "Normal", "Hard", "HardSurvival" }, new RunCategory { Creative = "no" }.NewGameDifficulties());
            Assert.Equal(new[] { "Peaceful", "Creative" }, new RunCategory { Creative = "any", Difficulty = "peaceful" }.NewGameDifficulties());
            Assert.Equal(new[] { "Normal" }, new RunCategory { Creative = "any", Difficulty = "normal" }.NewGameDifficulties());
            // Creative reads Peaceful: Creative on Normal can never match
            RunCategory bad = new RunCategory { Creative = "yes", Difficulty = "normal" };
            Assert.True(bad.CreativeUnmeetable);
            Assert.False(new RunCategory { Creative = "yes" }.CreativeUnmeetable);
            Assert.Empty(new RunCategory { Creative = "yes" }.GameMismatch("Peaceful", true, false));
        }

        // --- the run's start rule and end (T-0536) -----------------------------------------

        [Fact]
        public void ClockAndEnd_DefaultsAreFirstInputAndTheEndButton_NotWritten()
        {
            RunCategory c = new RunCategory { Id = "any-normal", Start = RunCategory.StartNewGame };
            Assert.Equal(RunCategory.ClockFirstInput, c.Clock);
            Assert.False(c.StartsAtControl);
            Assert.Equal("end-button", c.EndEvent);
            Assert.Equal(EndgameEvents.EndButton, RunCategory.DefaultEndEvent);   // one name, two files
            Assert.Equal("event end-button", c.EndTrigger);
            string text = c.Format();
            Assert.DoesNotContain("clock =", text);
            Assert.DoesNotContain("end =", text);

            // Written out, the defaults read back as the defaults (and are not written again).
            RunCategory b = RunCategory.Parse(text + "clock = first-input\nend = event end-button\n")[0];
            Assert.Empty(b.Refused);
            Assert.Equal(text, b.Format());
        }

        [Fact]
        public void ClockAndEnd_RoundTrip()
        {
            RunCategory c = new RunCategory { Id = "bathrobe", Start = RunCategory.StartNewGame, Clock = RunCategory.ClockControl, EndEvent = "clothing-12" };
            string text = c.Format();
            Assert.Contains("clock = control\n", text);
            Assert.Contains("end = event clothing-12\n", text);
            RunCategory b = RunCategory.Parse(text)[0];
            Assert.True(b.StartsAtControl);
            Assert.Equal("clothing-12", b.EndEvent);
            Assert.Empty(b.Refused);
            Assert.Equal(text, b.Format());

            // The end is a trigger the timer reads as that event.
            Trigger t;
            Assert.True(TriggerParser.Parse(b.EndTrigger, out t));
            Assert.Equal(TriggerKind.Event, t.Kind);
            Assert.Equal("clothing-12", t.EventName);

            // Case and spacing are the reader's to tidy.
            RunCategory u = RunCategory.Parse("[category]\nid = x\nclock = Control \nend =  EVENT   Megan-To-Machine \n")[0];
            Assert.True(u.StartsAtControl);
            Assert.Equal("megan-to-machine", u.EndEvent);
            Assert.Empty(u.Refused);
        }

        [Theory]
        [InlineData("zone 1 2 3 4", "a zone")]
        [InlineData("box 1 2 3 4 5 6", "a zone")]
        [InlineData("poly 0 2 1 1 2 2 3 3", "a zone")]
        [InlineData("item 31 >= 1", "an item count")]
        [InlineData("manual", "a manual end")]
        [InlineData("event", "an event name")]
        [InlineData("event end button", "an event name")]
        [InlineData("event end_button", "an event name")]
        [InlineData("end-button", "is not an end")]
        [InlineData("", "is not an end")]
        [InlineData("event end-buton", "is not a game event the tool knows")]       // a typo: no run could finish
        [InlineData("event manual", "is not a game event the tool knows")]
        [InlineData("event shark-eaten", "is not a game event the tool knows")]   // not recorded by this version
        [InlineData("event cave-enter-cave11", "is not a game event the tool knows")]
        [InlineData("event clothing-bathrobe", "is not a game event the tool knows")]
        public void End_OnlyAGameEvent_AnythingElseIsRefused(string value, string why)
        {
            string evt, error;
            Assert.False(RunCategory.ParseEnd(value, out evt, out error));
            Assert.Contains(why, error);
            Assert.Equal(RunCategory.DefaultEndEvent, evt);

            // In a category's text the line is refused, the default stays, and it is not written back.
            RunCategory c = RunCategory.Parse("[category]\nid = x\nend = " + value + "\n")[0];
            Assert.Equal(RunCategory.DefaultEndEvent, c.EndEvent);
            Assert.Single(c.Refused);
            Assert.StartsWith("end: ", c.Refused[0]);
            Assert.DoesNotContain("end =", c.Format());
        }

        [Theory]
        [InlineData("end-button")]
        [InlineData("megan-to-machine")]
        [InlineData("clothing-30")]
        [InlineData("kill-shark")]
        [InlineData("cave-enter-cave06")]
        [InlineData("passenger-44")]
        [InlineData("crafted-bomb-timed")]
        public void End_AnyEventTheToolRecords(string name)
        {
            string evt, error;
            Assert.True(RunCategory.ParseEnd("event " + name, out evt, out error));
            Assert.Null(error);
            Assert.Equal(name, evt);
        }

        [Fact]
        public void Clock_AnUnknownStartIsRefused()
        {
            string clock, error;
            Assert.True(RunCategory.ParseClock(" control ", out clock, out error));
            Assert.Equal(RunCategory.ClockControl, clock);
            Assert.False(RunCategory.ParseClock("moving", out clock, out error));
            Assert.Equal(RunCategory.ClockFirstInput, clock);
            Assert.Contains("first-input or control", error);

            RunCategory c = RunCategory.Parse("[category]\nid = x\nclock = zone 1 2 3 4\n")[0];
            Assert.False(c.StartsAtControl);
            Assert.Single(c.Refused);
            Assert.DoesNotContain("clock =", c.Format());
        }

        [Fact]
        public void Parse_IgnoresRemovedPerfFeature()
        {
            List<RunCategory> list = RunCategory.Parse("[category]\nid = ok\nfeature perf = allowed\nfeature logs = forced\n");
            Assert.Single(list);
            Assert.True(list[0].IsForced("logs"));
            Assert.Null(RunCategory.FindFeature("perf"));
            Assert.DoesNotContain("perf", list[0].Format());
        }

        [Fact]
        public void Find_ByIdThenName()
        {
            List<RunCategory> list = RunCategory.Parse("[category]\nid = any-normal\nname = Any% - Normal\n");
            Assert.Same(list[0], RunCategory.Find(list, "any-normal"));
            Assert.Same(list[0], RunCategory.Find(list, "any% - normal"));
            Assert.Null(RunCategory.Find(list, "Any%"));
        }

        [Fact]
        public void GameMismatch()
        {
            RunCategory c = new RunCategory { Difficulty = "hard", Creative = "no", Multiplayer = "no" };
            Assert.Empty(c.GameMismatch("Hard", false, false));
            Assert.Empty(c.GameMismatch("HardSurvival", false, false));
            Assert.Equal(3, c.GameMismatch("Normal", true, true).Count);
            Assert.Empty(new RunCategory().GameMismatch("Peaceful", true, true));   // any
        }

        [Fact]
        public void MarksBelongToFeatures()
        {
            Assert.Equal("go", RunCategory.FeatureOfMark("teleport: Plane").Key);
            Assert.Equal("savestates", RunCategory.FeatureOfMark("savestate restore (in place)").Key);
            Assert.Equal("nostagger", RunCategory.FeatureOfMark("no blood, no stagger").Key);
            Assert.Equal("bridge", RunCategory.FeatureOfMark("test bridge: call x").Key);
            Assert.Equal("trajectory", RunCategory.FeatureOfMark("trajectory preview").Key);
            Assert.Equal(RunCategory.Locked, new RunCategory().Policy("trajectory"));
            Assert.Null(RunCategory.FeatureOfMark("something new"));
        }

        [Fact]
        public void Caps_RoundTrip_Clamped_NamesKeptOneLine()
        {
            RunCategory c = new RunCategory { Id = "manhunt", Name = "Manhunt" };
            Assert.Equal(RunCategory.DefaultLogCap, c.EffectiveLogCap);   // not set: the mod's default
            c.LogCap = 12;
            Assert.True(c.SetItemCap("Rock", 50));
            Assert.True(c.SetItemCap(" Duct Tape ", 20000));             // clamped to 9999, trimmed
            Assert.True(c.SetItemCap("rock", 60));                       // the same item, case ignored: replaced
            Assert.True(c.SetItemCap("Bad=Name\n", 3));                  // '=' and newlines cannot break the line
            Assert.False(c.SetItemCap("  ", 3));

            string text = c.Format();
            Assert.Contains("logcap = 12\n", text);
            Assert.Contains("cap Duct Tape = 9999\n", text);
            RunCategory b = RunCategory.Parse(text)[0];
            Assert.Equal(12, b.EffectiveLogCap);
            Assert.Equal(new[] { "rock:60", "Duct Tape:9999", "BadName:3" }, b.ItemCaps.ConvertAll(k => k.Key + ":" + k.Value));
            Assert.Equal(text, b.Format());

            RunCategory bad = RunCategory.Parse("[category]\nid = x\nlogcap = 500\ncap Rock = nope\ncap Stick = 0\n")[0];
            Assert.Equal(RunCategory.LogCapMax, bad.LogCap);
            Assert.Empty(bad.ItemCaps);
        }

        [Fact]
        public void Report_CarriesTheCategoryAndTheGame()
        {
            RunReport r = new RunReport { Category = "any-normal", CategoryVersion = 4, Difficulty = "Normal", Creative = false, Multiplayer = true };
            r.Used.Add("godmode");
            RunReport b = RunReport.Parse(r.Format());
            Assert.Equal(("any-normal", 4, "Normal", false, true), (b.Category, b.CategoryVersion, b.Difficulty, b.Creative, b.Multiplayer));
            Assert.Equal(new[] { "godmode" }, b.Used);
            Assert.Contains("Note  Used, allowed by the category: God mode.", r.Findings());
        }

        [Fact]
        public void Report_NewGameStart_RoundTrips_AndItsHashIsChecked()
        {
            RunReport none = RunReport.Parse(new RunReport { Attempt = 1 }.Format());
            Assert.False(none.IsNewGame);
            Assert.True(none.NewGameHashOk());
            Assert.DoesNotContain("newgame =", new RunReport().Format());

            string hash = RunPreset.NewGame("x", "Normal", "planecrashPos14").Hash;
            RunReport r = new RunReport { Attempt = 2, NewGameDifficulty = "Normal", NewGameSpawn = "planecrashPos14", NewGameHash = hash };
            Assert.Contains("newgame = Normal planecrashPos14 " + hash + "\n", r.Format());
            RunReport b = RunReport.Parse(r.Format());
            Assert.Equal(("Normal", "planecrashPos14", hash), (b.NewGameDifficulty, b.NewGameSpawn, b.NewGameHash));
            Assert.True(b.NewGameHashOk());

            Assert.Equal(RunPreset.NewGameMechanism, b.NewGameMechanismUsed());

            // T-1061: a start from before the plane axe (mechanism 6) is still accepted, an older world's is not.
            b.NewGameHash = Segment.StateHash(RunPreset.NewGameIdentity("Normal", "planecrashPos14", 6));
            Assert.True(b.NewGameHashOk());
            Assert.Equal(6, b.NewGameMechanismUsed());
            b.NewGameHash = Segment.StateHash(RunPreset.NewGameIdentity("Normal", "planecrashPos14", 5));
            Assert.False(b.NewGameHashOk());
            Assert.Equal(0, b.NewGameMechanismUsed());
            b.NewGameHash = hash;

            b.NewGameSpawn = "planecrashPos2";              // another spawn: another start
            Assert.False(b.NewGameHashOk());
            b.NewGameSpawn = "planecrashPos99";             // not a spawn at all
            Assert.Null(b.ExpectedNewGameHash());
            Assert.False(b.NewGameHashOk());
        }
    }
}
