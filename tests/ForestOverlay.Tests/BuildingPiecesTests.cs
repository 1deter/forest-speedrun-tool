using System.Collections.Generic;
using System.Text;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class BuildingPiecesTests
    {
        private static readonly Vector3 One = new Vector3(1f, 1f, 1f);

        private static Attempt With(params BuildingPieces[] pieces)
        {
            RunRecorder r = new RunRecorder();
            r.Arm(Vector3.zero, "s-test");
            r.ForceStart(Vector3.zero);
            r.Tick(new Vector3(1f, 0f, 0f), 2f, 0.5f);
            foreach (BuildingPieces p in pieces)
            {
                RunBuilding b = default(RunBuilding);
                b.State = RunBuilding.Built; b.Kind = "Ex_WallChunk"; b.P = new Vector3(5f, 6f, 7f); b.Size = One; b.Pieces = p;
                Assert.True(r.RecordBuilding(b));
            }
            r.Tick(new Vector3(2f, 0f, 0f), 2f, 0.5f);
            return r.Finish();
        }

        private static BuildingPieces Wall(int logs)
        {
            BuildingPieces p = new BuildingPieces();
            for (int i = 0; i < logs; i++) p.Add(i % 3 == 2 ? "Cut | log" : "Log", new Vector3(-1.254f, i * 0.9f, 0.001f), new Vector3(0f, 90.04f, 359.96f), i == 1 ? new Vector3(1f, 1f, 1.5f) : i == 4 ? new Vector3(0.8f, 0.8f, 0.8f) : One);
            return p;
        }

        [Fact]
        public void ALaterReadReplacesTheFirstInTheSameObject()
        {
            BuildingPieces first = Wall(1), later = Wall(5);
            first.Take(later);
            later.Clear();
            Assert.Equal(5, first.Items.Count);
            Assert.Equal(2, first.Meshes.Count);
            first.Take(first);
            Assert.Equal(5, first.Items.Count);
        }

        [Fact]
        public void PiecesRoundTripWithTheirBuilding()
        {
            Attempt back = AttemptFormat.Parse(AttemptFormat.Write(With(Wall(5), null, Wall(1))).Split('\n'));
            Assert.Equal(3, back.Buildings.Count);
            Assert.Null(back.Buildings[1].Pieces);
            Assert.Single(back.Buildings[2].Pieces.Items);
            BuildingPieces p = back.Buildings[0].Pieces;
            Assert.Equal(5, p.Items.Count);
            Assert.Equal(new[] { "Log", "Cut   log" }, p.Meshes);   // a separator never splits a line
            BuildingPiece second = p.Items[1];                        // grouped by mesh, in order
            Assert.Equal(-1.25f, second.P.x, 3);
            Assert.Equal(0.9f, second.P.y, 3);
            Assert.Equal(90f, second.Euler.y, 3);
            Assert.Equal(1.5f, second.Scale.z, 3);
            Assert.Equal(1f, second.Scale.x, 3);
            Assert.Equal(0.8f, p.Items[3].Scale.x, 3);
            Assert.Equal(1, p.Items[4].Mesh);
        }

        [Fact]
        public void APieceCostsAboutThirtyBytes()
        {
            BuildingPieces p = new BuildingPieces();
            for (int i = 0; i < 30; i++) p.Add("Log", new Vector3(-12.34f, 1.23f + i, 3.21f), new Vector3(359.9f, 123.4f, 271.8f), One);
            StringBuilder sb = new StringBuilder();
            p.Write(sb, "\n", s => s);
            Assert.InRange(sb.Length, 30 * 20, 30 * 40);
        }

        [Fact]
        public void ABuildingWithTooManyPiecesStopsAtTheMost()
        {
            BuildingPieces p = new BuildingPieces();
            for (int i = 0; i < BuildingPieces.Max; i++) Assert.True(p.Add("Log", Vector3.zero, Vector3.zero, One));
            Assert.False(p.Add("Log", Vector3.zero, Vector3.zero, One));
            Assert.False(new BuildingPieces().Add("", Vector3.zero, Vector3.zero, One));
        }

        [Fact]
        public void BrokenPiecesAndStrayLinesAreLeftOut()
        {
            string text = AttemptFormat.Write(With(Wall(1)));
            int at = text.IndexOf("bp|");
            Assert.True(at > 0);
            string broken = text.Substring(0, at) + "bp|Log|1,2|a,b,c,d,e,f|NaN,0,0,0,0,0|1,2,3,4,5,6\nbp|\n" + text.Substring(at);
            Attempt back = AttemptFormat.Parse(broken.Split('\n'));
            Assert.Equal(2, back.Buildings[0].Pieces.Items.Count);
            Assert.Equal(3f, back.Buildings[0].Pieces.Items[0].P.z, 3);

            // With no building before it.
            string stray = text.Replace(text.Substring(text.IndexOf("b|"), at - text.IndexOf("b|")), "");
            Assert.NotNull(AttemptFormat.Parse(stray.Split('\n')));
        }
    }
}
