using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // Savestates are meant to travel with a segment. The game's data line
    // must come back byte for byte, and a header value must never be able
    // to break the file.
    // ------------------------------------------------------------------
    public class SavestateFileTests
    {
        private static SavestateFile Sample()
        {
            SavestateFile s = new SavestateFile();
            s.Name = "Plane crash start";
            s.Level = "ForestMain_v07";
            s.Difficulty = "Normal";
            s.BaseDifficulty = "Normal";
            s.Created = "2026-09-23 21:04:11";
            s.PluginVersion = "0.20.0";
            s.X = -1000.5f; s.Y = 90.25f; s.Z = 550.125f;
            s.InCave = true;
            s.StreamingUnloaded = true;
            s.Pickups = new System.Collections.Generic.List<string> { "210@1283.2,-70.2,615.0", "57@1.0,2.0,3.0" };
            s.Data = "H4sIAAAAAAAEAO29B2AcSZYlJi9tynt/SvVK1+B0oQiAYBMk2JBAEOzBiM3mkuwdaUcjKasqgcplVmVdZhZAzO2dvPfee++99+==";
            return s;
        }

        // T-0202: a parsed file is kept between restores and each restore
        // gets a copy - no list may be shared, the text must be the same.
        [Fact]
        public void Copy_SharesNoList_WritesTheSame()
        {
            SavestateFile s = Sample();
            s.Held = new List<int> { 48, 80 };
            s.HeldBefore = new List<string> { "0:80" };
            s.Panels = new List<string> { "p1" };
            s.Enemies = new List<string> { "e1" };
            s.Families = new List<string> { "f1" };
            s.CutBushes = new List<string> { "b1" };
            s.Chopped = new List<string> { "1:3:1=0" };
            s.Greebles = new List<string> { "g1" };
            s.CampZones = new List<string> { "z1" };
            s.Broken = new List<string> { "1.0,2.0,3.0" };
            SavestateFile c = s.Copy();
            Assert.Equal(s.Write(), c.Write());
            int lists = 0;
            foreach (System.Reflection.FieldInfo fi in typeof(SavestateFile).GetFields())
            {
                if (!fi.FieldType.IsGenericType || fi.FieldType.GetGenericTypeDefinition() != typeof(List<>)) continue;
                lists++;
                Assert.NotNull(fi.GetValue(s));
                Assert.False(ReferenceEquals(fi.GetValue(s), fi.GetValue(c)), fi.Name + " is shared");
            }
            Assert.Equal(11, lists);
            c.Pickups.Clear();
            Assert.Equal(2, s.Pickups.Count);
        }

        [Fact]
        public void Copy_KeepsNullLists()
        {
            SavestateFile c = new SavestateFile().Copy();
            Assert.Null(c.Pickups);
            Assert.Null(c.Held);
            Assert.Null(c.Greebles);
        }

        [Fact]
        public void EnemiesRoundTripAndAreAbsentFromOldFiles()
        {
            SavestateFile s = Sample();
            s.Enemies = new System.Collections.Generic.List<string> { "0:regularMale@1,2,3/90/130", "1:skinnyFemale@4,5,6/0/80" };
            string error;
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Enemies, back.Enemies);
            Assert.Null(back.Families);

            s.Families = new System.Collections.Generic.List<string> { "0|1,2,3|0|allRegularSpawns|amount_male=2,leader=True" };
            back = SavestateFile.Parse(s.Write(), out error);
            Assert.Equal(s.Families, back.Families);
            Assert.Equal(Sample().Data, back.Data);

            Assert.Null(SavestateFile.Parse(Sample().Write(), out error).Enemies);
        }

        [Fact]
        public void SlidingDoorsRoundTripAndAreEmptyInOldFiles()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).SlidingDoors);

            SavestateFile s = Sample();
            s.SlidingDoors = "Sections/HellCorridor/Elevator_01a/Door/Trigger_Door|0|0|0;Sections/Lab/Door (2)/Trigger_Door|1|2|1";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.SlidingDoors, back.SlidingDoors);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void ElevatorsRoundTripAndAreEmptyInOldFiles()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).Elevators);

            SavestateFile s = Sample();
            s.Elevators = "Sections/HellCorridor/Elevator_01a/Trigger_Elevator|0|-714.8,-433.32,967|0,90,0;" +
                          "Sections/ControlRoom/Elevator_ToSnowCave EG/Elevator_01a (1)/Trigger_Elevator|1|1,2,3|0,0,0";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Elevators, back.Elevators);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void KeypadDoorRoundTripsAndIsEmptyInOldFiles()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).KeypadDoor);

            SavestateFile s = Sample();
            s.KeypadDoor = "EndgameEntrance/keypadDoor_animate/doorTrigger";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.KeypadDoor, back.KeypadDoor);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void SpawnedMarkRoundTripsIsEmptyInOldFilesAndCopies()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).Spawned);

            SavestateFile s = Sample();
            s.Spawned = "3f2a9c1e-41234:-4935808";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Spawned, back.Spawned);
            Assert.Equal(s.Data, back.Data);
            Assert.Equal(s.Spawned, s.Copy().Spawned);
        }

        [Fact]
        public void DroppedLineRoundTripsIsEmptyWhenAbsentAndCopies()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).Dropped);

            SavestateFile s = Sample();
            s.Dropped = "-197640:53@430.11,76.08,-4.12@0,0.7,0,0.7";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Dropped, back.Dropped);
            Assert.Equal(s.Data, back.Data);
            Assert.Equal(s.Dropped, s.Copy().Dropped);
        }

        [Fact]
        public void BushesMarkRoundTripsAndIsEmptyInOldFiles()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).Bushes);

            SavestateFile s = Sample();
            s.Bushes = "3f2a9c1e-41234:7";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Bushes, back.Bushes);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void CutBushesRoundTripAndAreAbsentFromOldFiles()
        {
            string error;
            Assert.Null(SavestateFile.Parse(Sample().Write(), out error).CutBushes);

            SavestateFile s = Sample();
            s.CutBushes = new List<string> { "Nature_Spawned/GreenBush_40@426.3,76.09,-6.78", "Nature_Spawned/Sapling 1 (2)@385,76,285" };
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.CutBushes, back.CutBushes);
            Assert.Equal(s.Data, back.Data);

            s.CutBushes = new List<string>();
            Assert.Empty(SavestateFile.Parse(s.Write(), out error).CutBushes);
        }

        [Fact]
        public void AnimalsRoundTripAndAreNullWhenAbsent()
        {
            string error;
            Assert.Null(SavestateFile.Parse(Sample().Write(), out error).Animals);

            SavestateFile s = Sample();
            s.Animals = "-1234:4@0,0.5,0,0;5678:2@1,0,0.25,0@p";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Animals, back.Animals);
            Assert.Equal(s.Data, back.Data);
            Assert.Equal(s.Animals, s.Copy().Animals);

            s.Animals = "";
            Assert.Null(SavestateFile.Parse(s.Write(), out error).Animals);
        }

        [Fact]
        public void AnimalSpawnLinesRoundTripAndAreNullWhenAbsent()
        {
            string error;
            SavestateFile old = SavestateFile.Parse(Sample().Write(), out error);
            Assert.Null(old.AnimalPoses); Assert.Null(old.AnimalZones); Assert.Null(old.AnimalCounts);

            SavestateFile s = Sample();
            s.AnimalPoses = "5:rabbitGo@3@1,2,3@0,0,0,1";
            s.AnimalZones = "3:8@5,6@12.5,-1";
            s.AnimalCounts = "currRabbitAmount=0;maxRabbitAmount=12";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.AnimalPoses, back.AnimalPoses);
            Assert.Equal(s.AnimalZones, back.AnimalZones);
            Assert.Equal(s.AnimalCounts, back.AnimalCounts);
            Assert.Equal(s.AnimalZones, s.Copy().AnimalZones);
        }

        [Fact]
        public void FoodRoundTripsIsNullInOldFilesAndEmptyIsNotAbsent()
        {
            string error;
            Assert.Null(SavestateFile.Parse(Sample().Write(), out error).Food);

            SavestateFile s = Sample();
            s.Food = "431.1,76.3,-4.4|0,120.5,0|1|r|2.6|3|MeatCook";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Food, back.Food);
            Assert.Equal(s.Food, s.Copy().Food);

            s.Food = "";
            Assert.Equal("", SavestateFile.Parse(s.Write(), out error).Food);
        }

        [Fact]
        public void FiresRoundTripAreNullInOldFilesAndEmptyIsNotAbsent()
        {
            string error;
            Assert.Null(SavestateFile.Parse(Sample().Write(), out error).Fires);

            SavestateFile s = Sample();
            s.Fires = "Cave_FiresAll/C6_Fires/Cave_FireBuilt(Clone)/Trigger@891.2,46.1,73.4;FireBuilt(Clone)/Trigger@431,76.1,-4.5";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Fires, back.Fires);
            Assert.Equal(s.Data, back.Data);
            Assert.Equal(s.Fires, s.Copy().Fires);

            // Captured with no fire lit: "", not an older file's null.
            s.Fires = "";
            back = SavestateFile.Parse(s.Write(), out error);
            Assert.Equal("", back.Fires);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void CampZonesRoundTripAndAreAbsentFromOldFiles()
        {
            string error;
            Assert.Null(SavestateFile.Parse(Sample().Write(), out error).CampZones);

            SavestateFile s = Sample();
            s.CampZones = new List<string> { "Greeble_Coins (1):-14.73,250.04,-1673.89:47807:fffefd", "Greeble_Meds:-15.08,250.01,-1663.52:47816:fdff" };
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.CampZones, back.CampZones);
            Assert.Equal(s.Data, back.Data);

            // Taken in a cave, where the scenes are away: a line, but no zone.
            s.CampZones = new List<string>();
            Assert.Empty(SavestateFile.Parse(s.Write(), out error).CampZones);
        }

        [Fact]
        public void GreeblesRoundTripAndAreAbsentFromOldFiles()
        {
            string error;
            Assert.Null(SavestateFile.Parse(Sample().Write(), out error).Greebles);

            SavestateFile s = Sample();
            s.Greebles = new List<string> { "501.23,76.37,90.30:11525:fdfdfdfd", "-12.00,3.50,0.10:-7:ff" };
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Greebles, back.Greebles);
            Assert.Equal(s.Data, back.Data);
        }

        // T-0273: the stalagmites broken at capture, by where they stood.
        [Fact]
        public void BrokenRoundTripsAndIsAbsentWhenNoneWas()
        {
            string error;
            Assert.Null(SavestateFile.Parse(Sample().Write(), out error).Broken);

            SavestateFile s = Sample();
            s.Broken = new List<string> { SavestateFile.SpotKey(1230.81f, -33.94f, 525.16f), SavestateFile.SpotKey(-0.04f, 9.96f, 447f) };
            Assert.Equal(new List<string> { "1230.8,-33.9,525.2", "0.0,10.0,447.0" }, s.Broken);
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Broken, back.Broken);

            // The spot reads back as the number a live root's place gives.
            long key;
            Assert.True(PositionKey.TryParse(back.Broken[0], 0, out key));
            Assert.Equal(PositionKey.Of(1230.81f, -33.94f, 525.16f), key);

            // None broken writes no line.
            s.Broken = new List<string>();
            Assert.DoesNotContain("broken", s.Write());
        }

        [Fact]
        public void ActiveAreaRoundTripsAndIsEmptyInOldFiles()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).ActiveArea);

            SavestateFile s = Sample();
            s.ActiveArea = "none";
            Assert.Equal("none", SavestateFile.Parse(s.Write(), out error).ActiveArea);
            s.ActiveArea = "Sections/HellCorridor";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.ActiveArea, back.ActiveArea);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void MeganRoundTripsAndIsEmptyInOldFiles()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).Megan);

            SavestateFile s = Sample();
            s.Megan = "seated -397.90 -352.04 396.48 180.00";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Megan, back.Megan);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void BlueprintRoundTripsAndIsEmptyInOldFiles()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).Blueprint);
            Assert.DoesNotContain("blueprint", Sample().Write());

            SavestateFile s = Sample();
            s.Blueprint = "Fire";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal("Fire", back.Blueprint);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void StanceRoundTripsAndIsEmptyInOldFiles()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).Stance);
            Assert.DoesNotContain("stance", Sample().Write());

            SavestateFile s = Sample();
            s.Stance = "crouched";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal("crouched", back.Stance);
            Assert.Equal(s.Data, back.Data);
        }

        // T-0571: the view at capture; old files have none (left as is).
        [Fact]
        public void LookRoundTripsAndIsAbsentInOldFiles()
        {
            string error;
            Assert.False(SavestateFile.Parse(Sample().Write(), out error).HasLook);
            Assert.DoesNotContain("look =", Sample().Write());

            SavestateFile s = Sample();
            s.HasLook = true;
            s.Yaw = 250.5f;
            s.Pitch = -30.25f;
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.True(back.HasLook);
            Assert.Equal(250.5f, back.Yaw, 2);
            Assert.Equal(-30.25f, back.Pitch, 2);
            Assert.Equal(s.Data, back.Data);

            Assert.False(SavestateFile.Parse(s.Write().Replace("look = 250.50 -30.25", "look = oops"), out error).HasLook);
        }

        [Fact]
        public void StoredLogsRoundTripAndAreUnsetInOldFiles()
        {
            string error;
            Assert.Equal(-1, SavestateFile.Parse(Sample().Write(), out error).Logs);
            Assert.DoesNotContain("\nlogs", Sample().Write());

            SavestateFile s = Sample();
            s.Logs = 0;
            Assert.Equal(0, SavestateFile.Parse(s.Write(), out error).Logs);
            s.Logs = 4;
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(4, back.Logs);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void RideRoundTripsAndIsEmptyInOldFiles()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).Ride);
            Assert.DoesNotContain("ride", Sample().Write());

            SavestateFile s = Sample();
            s.Ride = new RideState(RideState.Zipline, new UnityEngine.Vector3(395.89f, 73.88f, -28.38f),
                                   new UnityEngine.Vector3(0.65f, -7.3f, 24.67f)).Write();
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal("zipline 395.89,73.88,-28.38 0.65,-7.3,24.67", back.Ride);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void BlueprintsRoundTripAndAreNullInOldFiles()
        {
            string error;
            Assert.Null(SavestateFile.Parse(Sample().Write(), out error).Blueprints);
            Assert.DoesNotContain("blueprints", Sample().Write());

            SavestateFile s = Sample();
            s.Blueprints = "";
            Assert.Equal("", SavestateFile.Parse(s.Write(), out error).Blueprints);

            s.Blueprints = "a3aabd9b-1c2d:1,1,0;77e0-ff:2";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Blueprints, back.Blueprints);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void WeatherRoundTripsAndIsEmptyInOldFiles()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).Weather);
            Assert.DoesNotContain("weather", Sample().Write());

            SavestateFile s = Sample();
            s.Weather = "state=Raining type=Heavy dice=4,1,0 overcast=1,1 mat=1,2.1684,2.5177 vclouds=0.574 fog=300,300";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Weather, back.Weather);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void RopeRoundTripsAndIsEmptyInOldFiles()
        {
            string error;
            Assert.Equal("", SavestateFile.Parse(Sample().Write(), out error).Rope);
            Assert.DoesNotContain("rope", Sample().Write());

            SavestateFile s = Sample();
            s.Rope = "Caves/CaveRopeClimbDowns/Cave4Rope";
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal("Caves/CaveRopeClimbDowns/Cave4Rope", back.Rope);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void CreativeKeepsTheDifficultyUnderneath()
        {
            SavestateFile s = Sample();
            s.Difficulty = "Creative";
            s.BaseDifficulty = "Peaceful";

            string error;
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);

            Assert.True(back.IsCreative);
            Assert.Equal("Peaceful", back.BaseDifficulty);
        }

        [Fact]
        public void CreativeLoadsPeacefulUnderneathAsTheGameDoes()
        {
            // LevelSerializer.Resume: a "Creative" save is Peaceful, whatever
            // the file's own line says (older files have none).
            Assert.Equal("Peaceful", SavestateFile.LoadDifficultyOf("Creative", ""));
            Assert.Equal("Peaceful", SavestateFile.LoadDifficultyOf("Creative", "Hard"));
            Assert.Equal("Hard", SavestateFile.LoadDifficultyOf("Hard", "Hard"));
            Assert.Equal("Normal", SavestateFile.LoadDifficultyOf("Normal", ""));
            Assert.Equal("", SavestateFile.LoadDifficultyOf("", ""));
            Assert.Equal("", SavestateFile.LoadDifficultyOf(null, null));
        }

        [Fact]
        public void QuickLoadNeedsTheSameModeAndDifficulty()
        {
            SavestateFile s = Sample();
            s.Difficulty = "Normal";
            s.BaseDifficulty = "Normal";

            Assert.Null(s.ModeMismatch("Normal", "Normal"));
            Assert.Contains("this one is Hard", s.ModeMismatch("Hard", "Hard"));
            Assert.Contains("this one is Peaceful", s.ModeMismatch("Peaceful", "Peaceful"));
            Assert.Contains("switches the mode", s.ModeMismatch("Creative", "Peaceful"));
            // Unknown on either side: nothing to compare.
            Assert.Null(s.ModeMismatch("", ""));
            s.Difficulty = "";
            Assert.Null(s.ModeMismatch("Hard", "Hard"));
        }

        [Fact]
        public void CreativeFilesCompareThePeacefulUnderneath()
        {
            SavestateFile s = Sample();
            s.Difficulty = "Creative";
            s.BaseDifficulty = "";   // before v0.24.211

            Assert.Null(s.ModeMismatch("Creative", "Peaceful"));
            Assert.Contains("Peaceful underneath", s.ModeMismatch("Creative", "Hard"));
            Assert.Contains("switches the mode", s.ModeMismatch("Normal", "Normal"));
        }

        [Fact]
        public void OlderFilesHaveNoDifficultyUnderneath()
        {
            SavestateFile s = Sample();
            s.BaseDifficulty = "";
            string text = s.Write();

            string error;
            SavestateFile back = SavestateFile.Parse(text, out error);

            Assert.DoesNotContain("basedifficulty", text);
            Assert.Equal("", back.BaseDifficulty);
            Assert.False(back.IsCreative);
        }

        [Fact]
        public void RoundTripKeepsEveryField()
        {
            string error;
            SavestateFile back = SavestateFile.Parse(Sample().Write(), out error);

            Assert.Null(error);
            Assert.NotNull(back);
            SavestateFile s = Sample();
            Assert.Equal(s.Name, back.Name);
            Assert.Equal(s.Level, back.Level);
            Assert.Equal(s.Difficulty, back.Difficulty);
            Assert.Equal(s.BaseDifficulty, back.BaseDifficulty);
            Assert.Equal(s.Created, back.Created);
            Assert.Equal(s.PluginVersion, back.PluginVersion);
            Assert.Equal(-1000.5f, back.X);
            Assert.Equal(90.25f, back.Y);
            Assert.Equal(550.13f, back.Z, 2);
            Assert.True(back.InCave);
            Assert.True(back.StreamingUnloaded);
            Assert.Equal(s.Pickups, back.Pickups);
            Assert.Equal(s.Data, back.Data);
        }

        [Fact]
        public void V0200FileHasNoPickupsAndKeptStreaming()
        {
            string v0200 = SavestateFile.Magic + "\nname = old\ncave = 1\ndata = abc\n";
            string error;
            SavestateFile back = SavestateFile.Parse(v0200, out error);
            Assert.Null(error);
            Assert.False(back.StreamingUnloaded);
            Assert.Null(back.Pickups);
        }

        [Fact]
        public void EmptyPickupListIsNotAbsent()
        {
            SavestateFile s = Sample();
            s.Pickups = new System.Collections.Generic.List<string>();
            string error;
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.NotNull(back.Pickups);
            Assert.Empty(back.Pickups);
        }

        [Theory]
        [InlineData(210, 1283.23f, -70.24f, 615.02f, "210@1283.2,-70.2,615.0")]
        [InlineData(57, 0f, 0f, 0f, "57@0.0,0.0,0.0")]
        [InlineData(57, -0.04f, 10.26f, 3f, "57@0.0,10.3,3.0")]
        public void PickupKeyIsStableAndCultureFree(int id, float x, float y, float z, string expected)
        {
            System.Globalization.CultureInfo old = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
                Assert.Equal(expected, SavestateFile.PickupKey(id, x, y, z));
            }
            finally { System.Globalization.CultureInfo.CurrentCulture = old; }
        }

        [Fact]
        public void DataWithEqualsSignsSurvives()
        {
            // Base64 padding is '='; the key/value split must use the first
            // '=' only.
            SavestateFile s = Sample();
            s.Data = "abc==";
            string error;
            Assert.Equal("abc==", SavestateFile.Parse(s.Write(), out error).Data);
        }

        [Fact]
        public void CrLfLineEndingsParse()
        {
            string error;
            SavestateFile back = SavestateFile.Parse(Sample().Write().Replace("\n", "\r\n"), out error);
            Assert.Null(error);
            Assert.Equal(Sample().Data, back.Data);
            Assert.Equal("Plane crash start", back.Name);
        }

        [Fact]
        public void NewlineInNameCannotInjectAKey()
        {
            SavestateFile s = Sample();
            s.Name = "evil\ndata = nope";
            string error;
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Equal(Sample().Data, back.Data);
            Assert.Equal("evil data = nope", back.Name);
        }

        [Fact]
        public void WrongHeaderIsRejected()
        {
            string error;
            Assert.Null(SavestateFile.Parse("id = deter/route.x\nname = y\n", out error));
            Assert.Contains("not a ForestOverlay savestate", error);
        }

        [Fact]
        public void MissingDataIsRejected()
        {
            string error;
            Assert.Null(SavestateFile.Parse(SavestateFile.Magic + "\nname = x\n", out error));
            Assert.Equal("no data line", error);
        }

        [Fact]
        public void EmptyIsRejected()
        {
            string error;
            Assert.Null(SavestateFile.Parse("", out error));
            Assert.NotNull(error);
        }

        [Fact]
        public void UnknownKeysAreIgnored()
        {
            string error;
            SavestateFile back = SavestateFile.Parse(Sample().Write() + "future = 1\n", out error);
            Assert.Null(error);
            Assert.Equal(Sample().Data, back.Data);
        }

        // What the game closing mid-write leaves beside a start state.
        [Theory]
        [InlineData("a/lab.fosave.tmp", "a/lab.fosave")]
        [InlineData("a/lab.cp2.fosave.BAK", "a/lab.cp2.fosave")]
        [InlineData("a/lab.fosave", null)]
        [InlineData("a/lab.cp2.txt.tmp", null)]
        public void AnInterruptedWriteNamesItsSavestate(string file, string expected)
        {
            Assert.Equal(expected, SafeFile.TargetOf(file, SavestateFile.Extension));
        }

        [Theory]
        [InlineData("Plane crash start", "Plane-crash-start")]
        [InlineData("cave 5: keycard?", "cave-5-keycard")]
        [InlineData("a/b\\c", "a-b-c")]
        [InlineData("  ..  ", "savestate")]
        [InlineData("", "savestate")]
        [InlineData(null, "savestate")]
        public void SafeFileName(string name, string expected)
        {
            Assert.Equal(expected, SavestateFile.SafeFileName(name));
        }
    }
}
