using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // Other mods beside the game (T-0308): the names, the HUD marker, the .run flag.
    public class ExternalModsTests
    {
        [Fact]
        public void NamesComeFromAllFourLists()
        {
            var into = new List<string>();
            ExternalMods.Collect(
                new[] { "Cool Cheats 1.2.3 (CoolCheats.dll)", "could not list the plugins: x" },
                new[] { "Patcher.dll" },
                new[] { "Helper.dll", "Patcher.dll" },
                new[] { "Player.Update (by com.other.mod)", "Foo.Bar (by com.other.mod)" }, into);
            Assert.Equal(new[] { "Cool Cheats", "Patcher.dll", "Helper.dll", "com.other.mod" }, into.ToArray());
        }

        [Fact]
        public void NothingExternalNamesNothing()
        {
            var into = new List<string>();
            ExternalMods.Collect(new string[0], new string[0], new string[0], new string[0], into);
            Assert.Empty(into);
            Assert.Equal("", ExternalMods.Join(into));
        }

        [Fact]
        public void JoinCapsTheNames()
        {
            Assert.Equal("a, b, c, d +2 more", ExternalMods.Join(new[] { "a", "b", "c", "d", "e", "f" }));
            Assert.Equal("a, b", ExternalMods.Join(new[] { "a", "b" }));
        }

        [Theory]
        [InlineData("forestoverlay.nightswap", "")]
        [InlineData("Cool Cheats, forestoverlay.nightswap, Foo.dll", "Cool Cheats, Foo.dll")]
        [InlineData("forestoverlay.nightswap, Foo.dll", "Foo.dll")]
        [InlineData("a, b, c, forestoverlay.nightswap +2 more", "a, b, c +2 more")]
        [InlineData("forestoverlay.nightswap2, ForestOverlay.NightSwap", "forestoverlay.nightswap2, ForestOverlay.NightSwap")]
        [InlineData("a, b, c, d +2 more", "a, b, c, d +2 more")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void ShownLeavesOutOnlyOurOwnPatch(string names, string shown)
        {
            Assert.Equal(shown, ExternalMods.Shown(names));
        }

        [Fact]
        public void FlagRoundTripsThroughTheFlagList()
        {
            Assert.Equal("A, B", ExternalMods.FromFlags(new[] { "x", ExternalMods.Flag("A, B") }));
            Assert.Equal("", ExternalMods.FromFlags(new[] { "ModAPI Detected" }));
            Assert.Equal(ExternalMods.FlagPrefix, RunReport.ModsFlagPrefix);
            Assert.Equal(ExternalMods.FlagPrefix, AttemptFormat.ModsFlagPrefix);
        }

        [Fact]
        public void ALaterLongerFlagWins()
        {
            var flags = new[] { ExternalMods.Flag("A"), "other", ExternalMods.Flag("A, B") };
            Assert.Equal("A, B", ExternalMods.FromFlags(flags));
            Assert.Equal("A, B", RunReport.ModsOf(flags));
        }

        [Fact]
        public void MarkerPutsModsUnderTheModApiFlag()
        {
            Assert.Equal("", HudLines.Marker(false, "", null, null));
            Assert.Equal("Mods: A", HudLines.Marker(false, "A", null, null));
            Assert.Equal("ModAPI\nMods: A", HudLines.Marker(true, "A", null, null));
            Assert.Equal("ModAPI\nMods: A\nteleport", HudLines.Marker(true, "A", null, "teleport: Cave 5 (top)"));
            Assert.Equal("RUN MODE - attempt 1", HudLines.Marker(true, "A", "RUN MODE - attempt 1", null));
        }

        private static Attempt OneSample()
        {
            var a = new Attempt { AnchorLabel = "s-1", Duration = 1f };
            RunSample s;
            s.T = 0f; s.P = new Vector3(1, 2, 3); s.Speed = 0f;
            a.Samples.Add(s);
            return a;
        }

        [Fact]
        public void RunFileRoundTripsAlongsideModApi()
        {
            Attempt a = OneSample();
            a.Mods = "A, B +1 more";
            string only = AttemptFormat.Write(a);
            Assert.Contains("flags|Mods Detected: A, B +1 more", only);
            Attempt back = AttemptFormat.Parse(only.Split((char)10));
            Assert.Equal("A, B +1 more", back.Mods);
            Assert.False(back.ModApi);

            a.ModApi = true;
            back = AttemptFormat.Parse(AttemptFormat.Write(a).Split((char)10));
            Assert.True(back.ModApi);
            Assert.Equal("A, B +1 more", back.Mods);
        }

        [Fact]
        public void OldRunsHaveNoMods()
        {
            Assert.Equal("", AttemptFormat.Parse(AttemptFormat.Write(OneSample()).Split((char)10)).Mods);
        }

        // ---- T-0414 F5-F9 ----

        [Fact]
        public void ALookIsDueFirstThenOnAnyChange()
        {
            var c = new ModCounts();
            Assert.True(c.Due(119, 122, 90, false));    // the first look
            Assert.False(c.Due(119, 122, 90, false));
            Assert.True(c.Due(119, 122, 91, false));    // a one-shot Assembly.Load(bytes): no event, one more assembly (v0.24.398)
            Assert.False(c.Due(119, 122, 91, false));
            Assert.True(c.Due(120, 122, 91, false));    // a Harmony patch
            Assert.True(c.Due(120, 123, 91, false));    // a MonoMod hook
            Assert.True(c.Due(120, 123, 91, true));     // a load event
            Assert.False(c.Due(120, 123, 91, false));
        }

        private static ulong Sig(params int[] identities)
        {
            ulong s = ModCounts.EmptySignature;
            foreach (int id in identities) s = ModCounts.FoldAssembly(s, id, @"G:\Game\Managed\A" + id + ".dll", id * 7);
            return s;
        }

        [Fact]
        public void TheAssemblySignatureSeesTheSameObjectLosingItsFile()
        {
            // Live v0.24.400: Assembly.Load(bytes) under a loaded name kept the
            // same object (identity unchanged, 51 entries) and emptied Location.
            const string File = @"G:\SteamLibrary\steamapps\common\The Forest\BepInEx\plugins\RedTeamProbe.dll";
            ulong other = ModCounts.FoldAssembly(ModCounts.EmptySignature, 11, @"G:\Game\Managed\UnityEngine.dll", 5);
            ulong before = ModCounts.FoldAssembly(other, 4242, File, 77);
            ulong after = ModCounts.FoldAssembly(other, 4242, "", 77);
            Assert.NotEqual(before, after);
            Assert.NotEqual(before, ModCounts.FoldAssembly(other, 4242, File, 78));   // another module version id
            Assert.Equal(before, ModCounts.FoldAssembly(other, 4242, File, 77));
            Assert.Equal(ModCounts.FoldAssembly(other, 4242, "", 77), ModCounts.FoldAssembly(other, 4242, null, 77));

            var c = new ModCounts();
            Assert.True(c.Due(119, 122, before, false));
            Assert.False(c.Due(119, 122, before, false));
            Assert.True(c.Due(119, 122, after, false));
        }

        [Fact]
        public void TheCodeChangeTextNamesNewAndGoneEntries()
        {
            Assert.Null(ExternalMods.ChangeText(new[] { "a.dll" }, new[] { "a.dll" }));
            Assert.Equal("other code loaded during the attempt: RedTeamProbe (loaded from memory)",
                         ExternalMods.ChangeText(new[] { "a.dll" }, new[] { "a.dll", "RedTeamProbe (loaded from memory)" }));
            Assert.Equal("other code changed during the attempt: now Extra (loaded from memory); no longer Extra.dll",
                         ExternalMods.ChangeText(new[] { "Extra.dll" }, new[] { "Extra (loaded from memory)" }));
            Assert.Equal("other code changed during the attempt: no longer Extra.dll",
                         ExternalMods.ChangeText(new[] { "Extra.dll", "b.dll" }, new[] { "b.dll" }));
        }

        [Fact]
        public void TheAssemblySignatureSeesASwapUnderTheSameCount()
        {
            // Live v0.24.399: Assembly.Load(bytes) under a loaded name swapped
            // the domain's entry - 51 assemblies before and after.
            ulong before = Sig(11, 22, 33, 44);
            Assert.NotEqual(before, Sig(11, 22, 99, 44));      // one swapped, same count
            Assert.NotEqual(before, Sig(11, 22, 33, 44, 55));  // one added
            Assert.NotEqual(before, Sig(11, 22, 33));          // one gone
            Assert.Equal(before, Sig(44, 33, 22, 11));         // the order does not count
            Assert.NotEqual(Sig(0), Sig());                    // an identity of 0 still counts
            Assert.NotEqual(Sig(-1), Sig(1));

            var c = new ModCounts();
            Assert.True(c.Due(119, 122, before, false));
            Assert.False(c.Due(119, 122, Sig(44, 33, 22, 11), false));
            Assert.True(c.Due(119, 122, Sig(11, 22, 99, 44), false));
        }

        [Fact]
        public void AddedNamesWhatTurnedUp()
        {
            Assert.Equal(new[] { "RedTeamProbe (loaded from memory)" },
                         ExternalMods.Added(new[] { "a.dll" }, new[] { "a.dll", "RedTeamProbe (loaded from memory)" }));
            Assert.Empty(ExternalMods.Added(new[] { "a.dll" }, new[] { "a.dll" }));
            Assert.Equal(new[] { "a.dll" }, ExternalMods.Added(null, new[] { "a.dll", "a.dll" }));
            Assert.Empty(ExternalMods.Added(new[] { "a.dll" }, null));
        }

        [Fact]
        public void PatchOwnerReadsTheNewShapes()
        {
            Assert.Equal("redteam.cheat", ExternalMods.PatchOwner("ItemDatabase.ItemIdByName (by redteam.cheat)"));
            Assert.Equal("com.deter.forestoverlay.cheat",
                         ExternalMods.PatchOwner("ItemDatabase.ItemIdByName (by com.deter.forestoverlay.cheat, from RedTeamProbe)"));
            Assert.Equal("code with no file", ExternalMods.PatchOwner("ItemDatabase.ItemIdByName (a detour, not Harmony: code with no file)"));
            Assert.Equal("RedTeamProbe", ExternalMods.PatchOwner("ItemDatabase.ItemIdByName (a detour, not Harmony: RedTeamProbe)"));
            Assert.Equal("", ExternalMods.PatchOwner("could not list the detours: x"));
        }

        [Fact]
        public void TheKnownInMemoryFourAreSkippedOthersListed()
        {
            Assert.True(ExternalMods.IsKnownInMemory("Rewired_Windows"));
            Assert.True(ExternalMods.IsKnownInMemory("Rewired_Config_Manager"));
            Assert.True(ExternalMods.IsKnownInMemory("Rewired_Config_ManagerA"));
            Assert.True(ExternalMods.IsKnownInMemory("MonoMod.Utils.GetManagedSizeHelper"));
            Assert.False(ExternalMods.IsKnownInMemory("RedTeamProbe"));
            Assert.False(ExternalMods.IsKnownInMemory("rewired_windows"));
            Assert.Equal("RedTeamProbe (loaded from memory)", ExternalMods.InMemoryEntry("RedTeamProbe"));
        }

        private const string Managed = @"G:\SteamLibrary\steamapps\common\The Forest\TheForest_Data\Managed";
        private const string Core = @"G:\SteamLibrary\steamapps\common\The Forest\BepInEx\core";
        private const string Patchers = @"G:\SteamLibrary\steamapps\common\The Forest\BepInEx\patchers";

        [Fact]
        public void ACleanInstallsFilesAreTrusted()
        {
            Assert.Equal(49, ExternalMods.ManagedFiles.Length);
            Assert.True(ExternalMods.IsTrustedFile(Managed + @"\Assembly-CSharp.dll", Managed, Core));
            Assert.True(ExternalMods.IsTrustedFile("g:/steamlibrary/steamapps/common/the forest/theforest_data/managed/unityengine.dll", Managed + "\\", Core));
            Assert.True(ExternalMods.IsTrustedFile(Core + @"\0Harmony.dll", Managed, Core));
            Assert.True(ExternalMods.IsTrustedFile(Core + @"\Mono.Cecil.Rocks.dll", Managed, Core));
            Assert.True(ExternalMods.IsTrustedFile(Core + @"\MonoMod.RuntimeDetour.dll", Managed, Core));
        }

        [Fact]
        public void AnyOtherFileInTheTrustedFoldersIsNot()
        {
            Assert.False(ExternalMods.IsTrustedFile(Managed + @"\RedTeamExtra.dll", Managed, Core));
            Assert.False(ExternalMods.IsTrustedFile(Managed + @"\sub\Assembly-CSharp.dll", Managed, Core));
            Assert.False(ExternalMods.IsTrustedFile(Core + @"\Cheat.dll", Managed, Core));
            Assert.False(ExternalMods.IsTrustedFile(Core + @"\Assembly-CSharp.dll", Managed, Core));   // a Managed name in core
            Assert.False(ExternalMods.IsTrustedFile(@"G:\Elsewhere\UnityEngine.dll", Managed, Core));
            Assert.False(ExternalMods.IsTrustedFile("", Managed, Core));
        }

        [Fact]
        public void OnlyOurPatchersOwnPathIsOurs()
        {
            Assert.True(ExternalMods.IsOurPatcher(Patchers + @"\ForestOverlay.Updater.dll", Patchers));
            Assert.True(ExternalMods.IsOurPatcher("g:/steamlibrary/steamapps/common/the forest/bepinex/patchers/forestoverlay.updater.dll", Patchers + "\\"));
            Assert.False(ExternalMods.IsOurPatcher(Patchers + @"\redteam\ForestOverlay.Updater.dll", Patchers));
            Assert.False(ExternalMods.IsOurPatcher(@"G:\SteamLibrary\steamapps\common\The Forest\BepInEx\plugins\ForestOverlay.Updater.dll", Patchers));
            Assert.False(ExternalMods.IsOurPatcher(Patchers + @"\RedTeamPatcher.dll", Patchers));
        }
    }
}
