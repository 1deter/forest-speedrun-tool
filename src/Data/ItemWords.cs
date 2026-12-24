using System;
using System.Collections.Generic;
using System.Text;

namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // Runner words for the game's items (T-0407; T-0863, mock
    // T-0712-lists.html add: MODERN AXE, not AxeModern). Display only:
    // saved settings, caps and run data keep the game's name and id.
    //
    // A name runners call otherwise comes from the table: the 100% list's
    // words (collectibles/100-percent.txt) where it names the item, the
    // tool's own for the rest that read wrong split (word order: AxeRusty
    // -> Rusty axe). Every other name is split into words at an
    // underscore, a capital after a small letter and a digit after a
    // letter, then put in sentence case (AirCanister -> Air canister,
    // CamcorderTape1 -> Camcorder tape 1). Results are kept: no work per
    // frame after the first call for a name.
    // ------------------------------------------------------------------
    public static class ItemWords
    {
        private static readonly Dictionary<string, string> Table = Build();
        private static readonly Dictionary<string, string> Said = new Dictionary<string, string>(StringComparer.Ordinal);

        /// The add field with no item list (I-0126): the reader's own status is not shown (the log has it).
        /// `status`: InventoryReader.CatalogStatus; its two "not there yet" answers, or none, need a game loaded.
        public static string NoList(string status)
        {
            bool notYet = string.IsNullOrEmpty(status) || status.IndexOf("not found yet", StringComparison.Ordinal) >= 0 ||
                          status.IndexOf("none usable", StringComparison.Ordinal) >= 0;
            return notYet ? "Load a game first." : "The game's item list cannot be read.";
        }

        public static string Say(string gameName)
        {
            if (gameName == null) return "";
            string s;
            lock (Said)   // the website asks from many requests at once
            {
                if (Said.TryGetValue(gameName, out s)) return s;
                string key = gameName.Trim();
                if (!Table.TryGetValue(key, out s)) s = Split(key);
                if (Said.Count < 4096) Said[gameName] = s;
                return s;
            }
        }

        /// The same for an item's part of an event's name (Data/BusEvents.Slug): "axe-crafted" -> "Crafted axe".
        public static string SaySlug(string slug)
        {
            string s;
            if (string.IsNullOrEmpty(slug)) return "";
            return Slugs.TryGetValue(slug, out s) ? s : Split(slug.Replace('-', ' '));
        }

        private static readonly Dictionary<string, string> Slugs = BuildSlugs();

        private static Dictionary<string, string> BuildSlugs()
        {
            Dictionary<string, string> t = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> kv in Table) t[BusEvents.Slug(kv.Key)] = kv.Value;
            return t;
        }

        /// The game's name in words, sentence case ("PlasticTorch_ModernBow" -> "Plastic torch modern bow").
        public static string Split(string name)
        {
            if (string.IsNullOrEmpty(name)) return name ?? "";
            StringBuilder sb = new StringBuilder(name.Length + 8);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c == '_' || char.IsWhiteSpace(c))
                {
                    if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' ');
                    continue;
                }
                if (i > 0 && sb.Length > 0 && sb[sb.Length - 1] != ' ')
                {
                    char p = name[i - 1];
                    bool cut = (char.IsUpper(c) && char.IsLower(p))
                            || (char.IsDigit(c) && char.IsLetter(p))
                            || (char.IsUpper(c) && char.IsUpper(p) && i + 1 < name.Length && char.IsLower(name[i + 1]));
                    if (cut) sb.Append(' ');
                }
                sb.Append(c);
            }
            string spaced = sb.ToString().Trim();
            if (spaced.Length == 0) return spaced;
            // sentence case: the first letter capital, every other word's letters small
            // (a word all in capitals, 'CBoard''s C, keeps none: the table names those)
            char[] a = spaced.ToLowerInvariant().ToCharArray();
            a[0] = char.ToUpperInvariant(a[0]);
            return new string(a);
        }

        private static Dictionary<string, string> Build()
        {
            Dictionary<string, string> t = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            // the 100% list's words (collectibles/100-percent.txt)
            t["Axe Plane"] = "Plane axe";
            t["AxeRusty"] = "Rusty axe";
            t["AxeModern"] = "Modern axe";
            t["Axe Climbing"] = "Climbing axe";
            t["TennisRaquet"] = "Tennis racket";
            t["RecurveBow"] = "Modern bow";
            t["BowCross"] = "Crossbow";
            t["MapFull"] = "Map";
            t["PlasticTorch"] = "Flashlight";
            t["Pot"] = "Cooking pot";
            for (int i = 1; i <= 8; i++) t["FlintLock part " + i] = "Gun part " + i;
            t["FlintLock"] = "Flintlock pistol";
            t["MorgueReport"] = "Autopsy report";
            t["shippingManifest"] = "Cargo manifest";
            t["EmailPlane"] = "Bring down a plane email";
            t["EmailPhoto"] = "Megan email";
            t["TerminationLetter"] = "Termination notice";
            t["SketchSinkhole"] = "Latin paper";
            t["MeganDrawingDaddy"] = "Daddy drawing";
            t["MeganDrawingDino"] = "Dinosaur drawing";
            t["MeganDrawingFlower"] = "Flower drawing";
            t["MeganDrawingUnicorn"] = "Unicorn drawing";
            t["MagazineLimestone"] = "Beneath the limestone";
            t["Magazine_science"] = "Ethical scientist";
            t["MagazineCaver"] = "The practical caver";
            t["Magazine_reality"] = "Real! magazine";
            t["Magazine"] = "Yacht magazine";
            t["PhotoCache1"] = "Cache 1 photo";
            t["PhotoCache2"] = "Cache 2 photo";
            t["PhotoCache3"] = "Cache 3 photo";
            t["PhotoCache4"] = "Cache 4 photo";
            t["PhotoCache5"] = "Cache 5 photo";
            t["PhotoCache6"] = "Cache 6 photo";
            t["PhotoCache8"] = "Cache 7 photo";
            t["PhotoCache9"] = "Cache 8 photo";
            t["PolaroidMegan"] = "Megan's school photo";
            t["ArtifactPhoto"] = "Obelisk photo";
            t["PolaroidVagz"] = "Virginia photo";
            t["PolaroidYacht"] = "Yacht photo";
            t["SketchArtifact"] = "Obelisk sketch";
            t["SketchArtifact4"] = "Obelisk drawing";
            t["SketchVagz"] = "Virginia sketch";
            t["PageChurch"] = "Church page";
            t["PageGlider"] = "Glider page";
            t["PageRollercoaster"] = "Rollercoaster page";
            t["PageTower"] = "Tower page";
            t["ToyFull"] = "Assembled toy";
            t["CamcorderTape1"] = "Tape 1 Megan's arrival";
            t["CamcorderTape2"] = "Tape 2 Lunch with Megan";
            t["CamcorderTape3"] = "Tape 3 Opening the artifact";
            t["CamcorderTape4"] = "Tape 4 Side effects";
            t["CamcorderTape5"] = "Tape 5 Armsy breakout";
            t["CamcorderTape6"] = "Tape 6 Second artifact test";
            t["Walkman"] = "Cassette player";
            t["Keycard"] = "Keycard 1";
            t["KeycardElevator"] = "Keycard 2";
            // the tool's words where the split reads wrong (word order, joined words)
            t["SurvivalBook"] = "Survival book";
            t["WalkyTalky"] = "Walkie talkie";
            t["AxeCrafted"] = "Crafted axe";
            t["ClubCrafted"] = "Crafted club";
            t["MedicineCrafted"] = "Crafted medicine";
            t["MedicineCraftedPlus"] = "Crafted medicine plus";
            t["BombTimed"] = "Timed bomb";
            t["RockUpgraded"] = "Upgraded rock";
            t["SpearUpgraded"] = "Upgraded spear";
            t["StickUpgraded"] = "Upgraded stick";
            t["TapeSticky"] = "Sticky tape";
            t["Map_Cave2"] = "Cave 2 map";
            t["CBoard"] = "Circuit board";
            t["BlackBerry"] = "Blackberry";
            t["BlueBerry"] = "Blueberry";
            t["SnowBerry"] = "Snowberry";
            t["ConeFlower"] = "Coneflower";
            t["Seed_Aloe"] = "Aloe seed";
            t["Seed_BlueBerry"] = "Blueberry seed";
            t["Seed_Coneflower"] = "Coneflower seed";
            t["Rabbit Alive"] = "Live rabbit";
            t["Rabbit Dead"] = "Dead rabbit";
            t["PlasticTorch_Bow"] = "Bow flashlight";
            t["PlasticTorch_ModernBow"] = "Modern bow flashlight";
            t["PlasticTorch_Chainsaw"] = "Chainsaw flashlight";
            t["PlasticTorch_Flintlock"] = "Flintlock flashlight";
            string[] heads = { "Boar", "Crocodile", "Deer", "Goose", "Lizard", "rabbit", "Racoon", "Seagul", "Shark", "Squirrel", "Tortoise" };
            for (int i = 0; i < heads.Length; i++)
                t["AnimalHead_" + heads[i]] = char.ToUpperInvariant(heads[i][0]) + heads[i].Substring(1).ToLowerInvariant() + " head";
            t["AnimalHead_Racoon"] = "Raccoon head";   // the game's spellings
            t["AnimalHead_Seagul"] = "Seagull head";
            return t;
        }
    }
}
