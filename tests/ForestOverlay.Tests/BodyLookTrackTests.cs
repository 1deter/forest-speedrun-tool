using System.Linq;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // ------------------------------------------------------------------
    // How the runner looked (Data/BodyLookTrack, T-1184): the body's visible
    // meshes by name, their wounds and colour - changes only, the la / lp /
    // lk / ls lines, and the look at a time.
    // ------------------------------------------------------------------
    public class BodyLookTrackTests
    {
        private const string Arms = "-1/arms", Top = "-1/clothingParent/top", Armour = "-1/armour/piece3", Axe = "80/Axe";

        private static BodyLookSample Sample(string armsMaterial, bool armour, float[] skin, string top = "TopRed")
        {
            BodyLookSample s = new BodyLookSample();
            s.Add(Arms, true, "ArmsMesh", armsMaterial, skin);
            s.Add(Top, true, top, "Cloth,Buttons", null);
            s.Add(Armour, armour, "Bone", "BoneMat", null);
            return s;
        }

        private static float[] Skin(float damage, float colour) { return new[] { damage, damage, damage, damage, colour, colour, colour }; }

        /// Clean, armour on; bloody at 2 s; the piece breaks at 3; washed over 4 to 5.
        private static BodyLookTrack Fight()
        {
            BodyLookTrack t = new BodyLookTrack();
            for (int i = 0; i <= 180; i++)
            {
                float at = i / 30f;
                float damage = at < 2f ? 0f : at < 4f ? 0.5f : Mathf.Max(0f, 0.5f - (at - 4f) * 0.5f);
                t.Add(at, Sample(at < 2f || at >= 4f ? "Clean" : "Bloody", at < 3f, Skin(damage, 0f)));
            }
            return t;
        }

        private static string MeshAt(BodyLookTrack t, BodyLookTrack.Cursor c, string part)
        {
            int k = c.Key[t.Parts.IndexOf(part)];
            return k < 0 ? "unseen" : t.Keys[k].Mesh < 0 ? "hidden" : t.Names[t.Keys[k].Mesh] + ":" + string.Join(",", t.Keys[k].Materials.Select(m => t.Names[m]).ToArray());
        }

        [Fact]
        public void ChangesOnlyAndTheLookAtATime()
        {
            BodyLookTrack t = Fight();
            Assert.Equal(6, t.Keys.Count);   // three parts, bloody, the piece off, clean
            BodyLookTrack.Cursor c = new BodyLookTrack.Cursor(t);
            c.MoveTo(1f);
            Assert.Equal("ArmsMesh:Clean", MeshAt(t, c, Arms));
            Assert.Equal("TopRed:Cloth,Buttons", MeshAt(t, c, Top));
            Assert.Equal("Bone:BoneMat", MeshAt(t, c, Armour));
            Assert.Equal(-1, c.Skin[0]);     // no wound: no line
            c.MoveTo(3.5f);
            Assert.Equal("ArmsMesh:Bloody", MeshAt(t, c, Arms));
            Assert.Equal("hidden", MeshAt(t, c, Armour));
            Assert.Equal(0.5f, t.Skin[c.Skin[0]].Values[0], 3);
            c.MoveTo(6f);
            Assert.Equal(0f, t.Skin[c.Skin[0]].Values[0], 3);
            Assert.True(c.MoveTo(0.5f));     // back on the bar
            Assert.Equal("ArmsMesh:Clean", MeshAt(t, c, Arms));
            Assert.Equal(-1, c.Skin[0]);
            Assert.False(c.MoveTo(0.6f));
        }

        [Fact]
        public void APartIsNamedWhenItIsFirstSeen()
        {
            BodyLookTrack t = new BodyLookTrack();
            t.Add(0f, Sample("Clean", false, null));
            Assert.DoesNotContain(Armour, t.Parts);
            t.Add(1f, Sample("Clean", true, null, "TopBlue"));
            BodyLookTrack.Cursor c = new BodyLookTrack.Cursor(t);
            c.MoveTo(0.5f);
            Assert.Equal("unseen", MeshAt(t, c, Armour));
            Assert.Equal("TopRed:Cloth,Buttons", MeshAt(t, c, Top));
            c.MoveTo(1f);
            Assert.Equal("Bone:BoneMat", MeshAt(t, c, Armour));
            Assert.Equal("TopBlue:Cloth,Buttons", MeshAt(t, c, Top));
        }

        [Fact]
        public void TheLinesReadBackAsWritten()
        {
            BodyLookTrack t = Fight();
            BodyLookSample held = new BodyLookSample();
            held.Add(Axe, true, "", "AxeBloody", null);
            t.Add(7f, held);
            Attempt a = new Attempt();
            RunSample p; p.T = 0f; p.P = Vector3.zero; p.Speed = 0f;
            a.Samples.Add(p);
            a.Anim = new AnimTrack(1, new string[0]);
            AnimSnapshot snap = new AnimSnapshot();
            snap.Size(1, new string[0]);
            snap.Hash[0] = 111; snap.Rate[0] = 1f;
            a.Anim.AddLayers(0f, snap);
            a.Anim.Look = t;

            string text = AttemptFormat.Write(a);
            Assert.Contains("lp|0|-1/arms\n", text);
            Assert.Contains("lk|3.000|2=-\n", text);
            BodyLookTrack back = AttemptFormat.Parse(text.Split('\n')).Anim.Look;
            Assert.Equal(t.Names, back.Names);
            Assert.Equal(t.Parts, back.Parts);
            Assert.Equal(t.Keys.Count, back.Keys.Count);
            Assert.Equal(t.Skin.Count, back.Skin.Count);
            Assert.Equal(text, AttemptFormat.Write(AttemptFormat.Parse(text.Split('\n'))));
        }

        [Fact]
        public void BrokenLinesAreSkipped()
        {
            BodyLookTrack t = new BodyLookTrack();
            foreach (string line in new[] { "la|0|M", "la|2|X", "lp|0|-1/a", "lp|x|b", "lk|1|0=0,0", "lk|1|0=5", "lk|1|3=-", "lk|1|0=x", "lk|y|0=-", "lk|2|=0|0=-",
                                            "ls|1|0|0.1|0|0|0|1|1|1", "ls|1|0|0.1", "ls|1|4|0|0|0|0|1|1|1", "ls|1|0|a|0|0|0|1|1|1" })
                t.Read(line.Split('|'));
            Assert.Single(t.Names);
            Assert.Single(t.Parts);
            Assert.Equal(2, t.Keys.Count);
            Assert.Single(t.Skin);
            Assert.Null(AttemptFormat.Parse("s|0|0|0|0|0\nanim|1\nak|0|0|111|0|1|1|0".Split('\n')).Anim.Look);
        }

        [Fact]
        public void ANameStandsInALine()
        {
            Assert.Equal("Skin Arm", BodyLookTrack.CleanName("Skin,Arm (Instance) (Instance)"));
            Assert.Equal("a b", BodyLookTrack.CleanName("a|b"));
            Assert.Equal("", BodyLookTrack.CleanName(null));
        }
    }
}
