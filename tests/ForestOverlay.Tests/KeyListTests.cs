using System;
using System.Collections.Generic;
using System.Linq;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class KeyListTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(31)]
        [InlineData(32)]
        [InlineData(33)]
        [InlineData(1000)]
        public void HoldsWhatAListHolds(int n)
        {
            KeyList<AnimYawKey> k = new KeyList<AnimYawKey>();
            List<AnimYawKey> l = new List<AnimYawKey>();
            for (int i = 0; i < n; i++)
            {
                AnimYawKey y = new AnimYawKey { T = i, Yaw = i * 0.5f };
                k.Add(y);
                l.Add(y);
                Assert.Equal(y, k[k.Count - 1]);
            }
            Assert.Equal(l.Count, k.Count);
            Assert.Equal(l, k.ToList());                    // the interface's way (CopyTo)
            int at = 0;
            foreach (AnimYawKey y in k) Assert.Equal(l[at++], y);   // the struct's
            Assert.Equal(n, at);
            for (int i = 0; i < n; i++) Assert.Equal(l[i], k[i]);
            Assert.Throws<ArgumentOutOfRangeException>(() => k[n]);
            Assert.Throws<ArgumentOutOfRangeException>(() => k[-1]);
        }

        [Fact]
        public void AKeyIsReplacedAndAClearedListStartsOver()
        {
            KeyList<int> k = new KeyList<int>();
            k.AddRange(Enumerable.Range(0, 100));
            k[64] = -1;
            Assert.Equal(63, k[63]);
            Assert.Equal(-1, k[64]);
            Assert.Equal(65, k[65]);
            Assert.Equal(64, k.IndexOf(-1));
            Assert.False(k.Contains(64));
            k.Clear();
            Assert.Empty(k);
            Assert.Throws<ArgumentOutOfRangeException>(() => k[0]);
            k.Add(7);
            Assert.Equal(7, k[0]);
            Assert.Single(k);
        }

        [Fact]
        public void AListThatStartsSmallGrowsInPlace()
        {
            KeyList<int> k = new KeyList<int>(4);
            for (int i = 0; i < 100; i++)
            {
                k.Add(i);
                for (int j = 0; j <= i; j++) Assert.Equal(j, k[j]);
            }
            Assert.Equal(Enumerable.Range(0, 100), k);
        }

        // Every List<T> a run can hold, by type: one that is not in this short list of things a run has few of
        // is to be a KeyList, whatever a test's run happens to fill (T-1424).
        [Fact]
        public void EveryListThatGrowsWithARunIsAKeyList()
        {
            SortedSet<string> found = new SortedSet<string>(StringComparer.Ordinal);
            Lists(typeof(Attempt), found, new HashSet<Type>());
            found.ExceptWith(Few);
            Assert.True(found.Count == 0, "to be a KeyList, or named in Few with its reason: " + string.Join(", ", found.ToArray()));
        }

        private static readonly string[] Few =
        {
            // The things themselves, a reference each: actors, bodies, props, parts, buildings, widgets.
            "ActorSet.Actors", "ActorSet._open", "ActorSet._openKeys", "BagTrack.Parts", "BodySet.Bodies", "PartSet.Parts", "SceneSet.Things", "SceneSet.Groups", "PropSet.Props", "PropSet.Blasts",
            "SkyTrack.Lines", "UiTrack.Widgets", "Attempt.Buildings", "BuildingPieces.Items", "BuildingPieces.Meshes",
            // Names and kinds, each once, and what is kept for each.
            "ActorSet.Shapes", "BagTrack.Names", "BodyLookTrack.Names", "BodyLookTrack.Parts", "BodyLookTrack._materials", "BodyLookTrack._mesh",
            "BodyLookTrack._shown", "BodyLookTrack._skin", "HeldFxTrack.Parts", "HeldFxTrack._level", "HeldFxTrack._state", "HeldUpgradeTrack.Holders",
            "PromptSet.Pictures", "PromptSet.PictureLines", "SignSet.Looks", "SignSet.LookLines",
            "SceneSet.Meshes", "SceneSet.Looks", "SoundSet.Names", "SoundSet._first", "SoundSet._runs", "UiTrack.StateLines", "UiTrack.Told", "UiTrack.Kinds",
            "Attempt.Marks",   // capped (RunMarkLog.Cap)
            "BodyTrack.Fires", "BodyTrack.FireMarks",   // capped: 8 flames a body, two marks each (BodyTrack.MaxFires)
            // Scratch, used again: a body's moved bones, a path's readings since its last key, the marks drawn last.
            "BodySet._movedBones", "MovePath._open", "DrawTrack._last",
            // Made for the playback, or at the finish.
            "AnimTrack._byFloat", "AnimTrack._byLayer", "MenuTrack._hand", "PerfSummary.AreaPhases", "PerfSummary.Areas", "PerfSummary.Bursts",
            "PerfSummary.Hitches", "PerfSummary.Loads", "PerfSummary.Settings", "PerfSummary.SplitPhases", "PerfSummary.Splits",
        };

        private static void Lists(Type t, SortedSet<string> found, HashSet<Type> seen)
        {
            while (t.IsArray) t = t.GetElementType();
            if (t.IsGenericType) { foreach (Type a in t.GetGenericArguments()) Lists(a, found, seen); return; }
            if (t.Namespace != "ForestOverlay.Data" || !seen.Add(t)) return;
            foreach (System.Reflection.FieldInfo f in t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            {
                Type of = f.FieldType;
                while (of.IsArray) of = of.GetElementType();
                if (of.IsGenericType && of.GetGenericTypeDefinition() == typeof(List<>)) found.Add(t.Name + "." + f.Name);
                Lists(f.FieldType, found, seen);
            }
        }

        // Eighteen minutes with a line of every kind: nothing that grows with the run stands in one block (T-1424).
        // A thousand keys are 16 to 48 KB. A new list of a run that fails here is to be a KeyList.
        [Fact]
        public void NothingOfALongRunStandsInOneLargeBlock()
        {
            Attempt a = AttemptFormat.Parse(EveryKindTests.Text(1100).Split('\n'));
            List<string> large = new List<string>();
            int blocks = 0;
            Walk(a, "", new HashSet<object>(ReferenceEqualityComparer.Instance), large, ref blocks);
            Assert.True(blocks > 1000, "the walk found the run's keys: " + blocks + " blocks");
            Assert.Empty(large);
        }

        private static void Walk(object o, string at, HashSet<object> seen, List<string> large, ref int blocks)
        {
            if (o == null || o is string || o is Delegate || o.GetType().IsPrimitive || o.GetType().IsEnum || o is DateTime) return;
            Type t = o.GetType();
            if (!t.IsValueType && !seen.Add(o)) return;
            Array array = o as Array;
            if (array != null)
            {
                blocks++;
                // Not the lists of blocks themselves; and a body moves for seconds, not for the whole run as here.
                if (array.Length > 1000 && !t.GetElementType().IsArray && at != ".Bodies.Bodies._items.Keys") large.Add(at + ": " + array.Length + " of " + t.GetElementType().Name);
                if (!t.GetElementType().IsPrimitive) foreach (object x in array) Walk(x, at, seen, large, ref blocks);
                return;
            }
            for (Type b = t; b != null && b != typeof(object); b = b.BaseType)
                foreach (System.Reflection.FieldInfo f in b.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                                                                     System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
                    Walk(f.GetValue(o), at + "." + f.Name, seen, large, ref blocks);
        }

        // What it is for: a fight's keys asked for three times what they take.
        [Fact]
        public void GrowingAsksForLittleMoreThanItHolds()
        {
            KeyList<AnimLayerKey> warm = new KeyList<AnimLayerKey>();
            warm.Add(new AnimLayerKey());
            KeyList<AnimLayerKey> k = new KeyList<AnimLayerKey>();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 4097; i++) k.Add(new AnimLayerKey { T = i });
            long made = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.True(made < 4097 * 48 * 1.1, "made " + made + " for " + 4097 * 48);
        }
    }
}
