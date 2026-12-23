using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    /// The game's cards over the inventory in a run (Data/UiTrack, T-1281).
    public class UiTrackTests
    {
        private static UiState Text(string text, float x)
        {
            return new UiState { Text = text, Pic = "", W = 120, H = 24, P = new Vector3(x, -3.5f, 0f), Sx = 1f, Sy = 0.5f, Color = 0xffee0080 };
        }

        [Fact]
        public void TheCountOverABlueprintStaysOnItsPlaceInTheWorld()
        {
            UiTrack u = new UiTrack();
            int count = u.Add(UiTrack.Blueprint, 5u);
            Vector3 first = new Vector3(647.123f, 60f, -676f), second = first + new Vector3(1f, 0f, 0f), other = new Vector3(600f, 61f, -600f);
            for (int i = 0; i <= 60; i++) u.Follow(1f + i / 60f, UiTrack.Blueprint, first, i == 0);
            u.Draw(1f, count, Text("0/93", 0f));
            Assert.Equal(2, u.Count);                              // it stood still
            u.Follow(2f + 1f / 60f, UiTrack.Blueprint, second, false);   // two keys: it stayed until the frame before
            u.Follow(2.03f, UiTrack.Blueprint, second + new Vector3(0.01f, 0f, 0f), false);
            u.Hide(3f, count);
            u.Follow(9f, UiTrack.Blueprint, other, true);                // another blueprint later
            u.Draw(9f, count, Text("1/7", 0f));
            Assert.Equal(7, u.Count);

            Attempt a = new Attempt { AnchorLabel = "x", Ui = u };
            a.Samples.Add(new RunSample());
            UiTrack r = AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')).Ui;
            Vector3 p;
            Assert.False(r.FollowAt(UiTrack.Blueprint, 0.9f, out p));
            Assert.False(r.FollowAt(UiTrack.Trap, 2f, out p));
            Assert.True(r.FollowAt(UiTrack.Blueprint, 1.9f, out p));
            Assert.Equal(647.12f, p.x, 2);
            Assert.True(r.FollowAt(UiTrack.Blueprint, 2f + 0.5f / 60f, out p));
            Assert.InRange(p.x, 647.3f, 647.95f);                        // on its way
            Assert.True(r.FollowAt(UiTrack.Blueprint, 8.9f, out p));
            Assert.Equal(648.12f, p.x, 2);                               // not on its way to the other one
            Assert.True(r.FollowAt(UiTrack.Blueprint, 9f, out p));
            Assert.Equal(-600f, p.z, 2);
            Assert.True(r.HasAny(true));
            Assert.False(r.HasAny(false));
            Assert.Equal("1/7", r.States[r.StateAt(count, 9.5f)].Text);
        }

        [Fact]
        public void TheGamesLinesNameTheirKindsAndStandWhereTheyAre()
        {
            UiTrack u = new UiTrack();
            u.Kind("05 Got Item");
            u.Kind("30 Build | Mission");
            u.Kind("05 Got Item");
            u.Kind("");
            int name = u.Add(UiTrack.Lines, 5u);
            u.Draw(1f, name, Text("3 STICK COLLECTED", 0f));
            u.Hide(3f, name);
            Assert.True(UiTrack.InWorld(UiTrack.Lines));     // with the HUD's others, not the bag's
            Assert.False(UiTrack.Follows(UiTrack.Lines));    // on nothing in the world
            Assert.Equal(UiTrack.Pause, UiTrack.Cards - 1);
            Assert.True(UiTrack.InWorld(UiTrack.Pause));     // by the same stage as the HUD's
            Assert.False(UiTrack.Follows(UiTrack.Pause));
            u.Tell(UiTrack.Lines, "/x#0");
            Assert.Null(u.WhereOf(UiTrack.Lines));

            Attempt a = new Attempt { AnchorLabel = "x", Ui = u };
            a.Samples.Add(new RunSample());
            UiTrack r = AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')).Ui;
            Assert.Equal(new[] { "05 Got Item", "30 Build | Mission" }, r.Kinds.ToArray());
            Assert.True(r.HasAny(true));
            Assert.False(r.HasAny(false));
            Assert.Equal(-1, r.StateAt(name, 0.9f));
            Assert.Equal("3 STICK COLLECTED", r.States[r.StateAt(name, 2f)].Text);
            Assert.Equal(-1, r.StateAt(name, 3.1f));
        }

        [Fact]
        public void OnlyThePartsFoundByTheRunAreLookedUpByItsPath()
        {
            // Every other card is the game's own part of a known name: without a path it must not be looked up by one.
            UiTrack u = new UiTrack();
            for (int card = 0; card < UiTrack.Cards; card++)
            {
                u.Tell(card, "/a#0");
                Assert.Equal(card >= UiTrack.Extra && card < UiTrack.Extra + UiTrack.Extras, UiTrack.Placed(card));
                Assert.Equal(UiTrack.Placed(card), u.WhereOf(card) != null);
            }
            Assert.False(UiTrack.Placed(UiTrack.Lines));
            Assert.False(UiTrack.Placed(UiTrack.Pause));
        }

        [Fact]
        public void ThePauseMenuComesBackWithThePieceItsFadeLeft()
        {
            UiTrack u = new UiTrack();
            int entry = u.Add(UiTrack.Pause, 5u);
            u.Draw(1f, entry, Text("CONTINUE", 0f));
            u.Hide(2f, entry);
            Attempt a = new Attempt { AnchorLabel = "x", Ui = u };
            a.Samples.Add(new RunSample());
            UiTrack r = AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')).Ui;
            Assert.True(r.Has(UiTrack.Pause));
            Assert.True(r.HasAny(true));
            UiState s = r.States[r.StateAt(entry, 1.5f)];
            Assert.Equal("CONTINUE", s.Text);
            Assert.Equal(0xffee0080u, s.Color);
            Assert.Equal(-1, r.StateAt(entry, 2f));
        }

        [Fact]
        public void ACardComesBackAsItWasDrawn()
        {
            UiTrack u = new UiTrack();
            Assert.True(u.Empty);
            int title = u.Add(UiTrack.Item, 0xabcdef01u), bar = u.Add(UiTrack.Item, 7u), arrow = u.Add(UiTrack.Cursor, 9u);
            string words = "Meat \\ 50% | 2 lines\nfresh";
            u.Place(1f, UiTrack.Item, new Vector3(-0.25f, 0.125f, 2f));
            u.Draw(1f, title, Text(words, 10f));
            u.Draw(1f, bar, new UiState { Pic = "bar", Fill = 0.75f, Sx = 1f, Sy = 1f });
            u.Draw(1.5f, title, Text(words, 10f));   // the same: nothing
            u.Hide(2f, title);
            u.Hide(2f, bar);
            u.Hide(2.1f, title);
            u.Draw(3f, title, Text("Stick", 10f));
            u.Draw(4f, title, Text(words, 10f));     // seen before: no new state
            u.Draw(1f, arrow, new UiState());
            Assert.Equal(4, u.States.Count);
            Assert.Equal(title, u.Add(UiTrack.Item, 0xabcdef01u));   // the game built its interface anew
            Assert.Equal("", u.States[3].Pic);

            Attempt a = new Attempt { AnchorLabel = "x", Ui = u };
            a.Samples.Add(new RunSample());
            string file = AttemptFormat.Write(a);
            UiTrack r = AttemptFormat.Parse(file.Split('\n')).Ui;
            Assert.Equal(-1, r.StateAt(title, 0.9f));
            UiState s = r.States[r.StateAt(title, 1.2f)];
            Assert.Equal(words, s.Text);
            Assert.Equal(new Vector3(10f, -3.5f, 0f).x, s.P.x);
            Assert.Equal(0xffee0080u, s.Color);
            Assert.Equal(24, s.H);
            Assert.Equal(0.75f, r.States[r.StateAt(bar, 1.9f)].Fill);
            Assert.Equal(-1, r.StateAt(title, 2.5f));
            Assert.Equal("Stick", r.States[r.StateAt(title, 3.5f)].Text);
            Assert.Equal(words, r.States[r.StateAt(title, 99f)].Text);
            Vector3 p;
            Assert.False(r.PlaceAt(UiTrack.Item, 0.5f, out p));
            Assert.True(r.PlaceAt(UiTrack.Item, 5f, out p));
            Assert.Equal(0.125f, p.y);
            Assert.True(r.Has(UiTrack.Cursor));
            Assert.False(r.Has(UiTrack.Clothes));
            Assert.True(r.HasAny(false));
            Assert.False(r.HasAny(true));
            Attempt plain = new Attempt { AnchorLabel = "x" };
            plain.Samples.Add(new RunSample());
            Assert.Equal(file, AttemptFormat.Write(AttemptFormat.Parse(file.Split('\n'))));
            Assert.Equal(AttemptFormat.Write(plain), ActorSet.StripActors(file));
            foreach (string n in new[] { "u", "uc", "ul", "uw", "us", "up" })
            {
                Assert.True(UiTrack.IsLine(n));
                Assert.False(ActorSet.IsLine(n) || PropSet.IsLine(n) || SoundSet.IsLine(n) || BodySet.IsLine(n) || PromptSet.IsLine(n) || MenuTrack.IsLine(n) || BagTrack.IsLine(n));
            }
        }

        [Fact]
        public void BrokenLinesAreSkipped()
        {
            UiTrack u = new UiTrack();
            foreach (string l in new[]
            {
                "uw|1|0|a", "uw|0|0|zz", "uw|0|0|a", "us|0|t|p|1|1|1|0|0|0|1|1", "us|1|t|p|1|1|1|0|0|0|1|1|ff", "us|0|t|p|1|1|1|0|0|0|1|1|ff",
                "u|1|3|0", "u|x|0|0", "u|2|0|0", "u|1|0|", "u|3|0|9", "up|1|99|0|0|0", "up|1|0|a|0|0", "up|1|0|1|2|3"
            }) u.Parse(l.Split('|'));
            Assert.Single(u.Widgets);
            Assert.Single(u.States);
            Assert.Equal(0, u.StateAt(0, 2f));
            Assert.Equal(-1, u.StateAt(0, 3f));   // a state the file does not hold
            Assert.Equal(3, u.Count);
        }

        [Fact]
        public void ATurnedPieceAndAHoldersCardAreTheSameFromTheFile()
        {
            UiTrack u = new UiTrack();
            int ring = u.Add(UiTrack.Icons, 7u), log = u.Add(UiTrack.Holder + 2, 8u);
            UiState half = new UiState { Pic = "white_circle", Fill = 0.475f, W = 68, H = 68, Sx = 1f, Sy = 1f, Color = 0xffffff23u, Turned = true, Turn = 0f };
            u.Draw(1f, ring, half);
            half.Turn = 180f;
            u.Draw(2f, ring, half);
            half.Turned = false;
            half.Turn = 0f;
            u.Draw(3f, ring, half);
            u.Follow(1f, UiTrack.Holder + 2, new Vector3(5f, 6f, 7f), true);
            u.Draw(1f, log, half);
            Assert.True(UiTrack.Follows(UiTrack.Holder + 2) && UiTrack.InWorld(UiTrack.Holder + 2) && !UiTrack.Follows(UiTrack.Icons));

            Attempt a = new Attempt { AnchorLabel = "x", Ui = u };
            a.Samples.Add(new RunSample());
            UiTrack back = AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')).Ui;
            Assert.Equal(3, back.States.Count);   // not turned is another state than turned by 0
            UiState at1 = back.States[back.StateAt(ring, 1.5f)], at2 = back.States[back.StateAt(ring, 2.5f)];
            Assert.True(at1.Turned && at1.Turn == 0f && at2.Turned && at2.Turn == 180f);
            Assert.False(back.States[back.StateAt(ring, 3.5f)].Turned);
            Vector3 p;
            Assert.True(back.FollowAt(UiTrack.Holder + 2, 2f, out p));
            Assert.Equal(6f, p.y);
            Assert.True(back.StateAt(log, 2f) >= 0);
        }

        [Fact]
        public void AnotherPartOfTheHudIsKnownByItsPlaceInIt()
        {
            UiTrack u = new UiTrack();
            u.Tell(UiTrack.Extra + 1, "/AlwaysOnHud#0/Buildings#0/a|b#1");
            u.Tell(UiTrack.Extra + 1, "/other#0");            // the first word counts
            u.Tell(UiTrack.Holder, "/x#0");                   // known by its number
            int meat = u.Add(UiTrack.Extra + 1, 5u);
            u.Follow(1f, UiTrack.Extra + 1, new Vector3(1f, 2f, 3f), true);
            u.Draw(1f, meat, new UiState { Text = "3", W = 1, H = 1, Sx = 1f, Sy = 1f });
            Attempt a = new Attempt { AnchorLabel = "x", Ui = u };
            a.Samples.Add(new RunSample());
            UiTrack back = AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n')).Ui;
            Assert.Equal("/AlwaysOnHud#0/Buildings#0/a|b#1", back.WhereOf(UiTrack.Extra + 1));
            Assert.Null(back.WhereOf(UiTrack.Extra));
            Assert.Null(back.WhereOf(UiTrack.Holder));
            Assert.True(back.HasAny(true) && UiTrack.Follows(UiTrack.Extra + 1));
            Vector3 p;
            Assert.True(back.FollowAt(UiTrack.Extra + 1, 2f, out p));
            Assert.Equal(3f, p.z);
            back.Parse("uc|999|/x#0".Split('|'));
            back.Parse("uc|27".Split('|'));
            Assert.Equal(AttemptFormat.Write(a), AttemptFormat.Write(AttemptFormat.Parse(AttemptFormat.Write(a).Split('\n'))));
            Assert.Null(back.WhereOf(UiTrack.Extra + 2));
        }
    }
}
