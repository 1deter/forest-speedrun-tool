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
            c.SetPolicy("reload", RunCategory.Allowed);                // its default: not written
            c.Banned.Add("OOB");
            c.Rules.Add("-Time starts\nwhen moving");                  // a newline cannot break the format
            c.Rules.Add("");

            string text = c.Format();
            Assert.DoesNotContain("feature reload", text);
            List<RunCategory> back = RunCategory.Parse("﻿" + text.Replace("\n", "\r\n"));
            Assert.Single(back);
            RunCategory b = back[0];
            Assert.Equal(("manhunt", "Manhunt", 3, "published", "yes", false, "s-0123456789ab"),
                         (b.Id, b.Name, b.Version, b.Status, b.Multiplayer, b.AntiSplice, b.Spot));
            Assert.True(b.IsForced("logs"));
            Assert.Equal(RunCategory.Allowed, b.Policy("go"));
            Assert.Equal(RunCategory.Allowed, b.Policy("reload"));
            Assert.True(b.IsLocked("godmode"));
            Assert.Equal(new[] { "OOB" }, b.Banned);
            Assert.Equal(new[] { "-Time starts when moving", "" }, b.Rules);
            Assert.Equal(text, b.Format());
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
            Assert.Equal(new[] { "Peaceful", "Normal", "Hard", "HardSurvival" }, list[0].NewGameDifficulties());
            Assert.Equal(new[] { "Normal" }, new RunCategory { Difficulty = "normal" }.NewGameDifficulties());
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

            b.NewGameSpawn = "planecrashPos2";              // another spawn: another start
            Assert.False(b.NewGameHashOk());
            b.NewGameSpawn = "planecrashPos99";             // not a spawn at all
            Assert.Null(b.ExpectedNewGameHash());
            Assert.False(b.NewGameHashOk());
        }
    }
}
