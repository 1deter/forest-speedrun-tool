using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    public class DriftStateTests
    {
        private static DriftState One(string id, float x)
        {
            DriftState s = new DriftState();
            s.Id = id;
            s.P = new Vector3(x, 41.25f, -900.5f);
            s.R = new Turn(0f, 0.70711f, 0f, 0.70711f);
            return s;
        }

        [Fact]
        public void EachRaftComesBackByItsId()
        {
            string text = DriftState.Write(new List<DriftState> { One("a-1", 10f), One("b-2", -3.5f) });
            List<DriftState> back = DriftState.Parse(text);
            Assert.Equal(2, back.Count);
            Assert.Equal("b-2", back[1].Id);
            Assert.True(back[1].Near(new Vector3(-3.5f, 41.25f, -900.5f), new Turn(0f, 0.70711f, 0f, 0.70711f)));
            Assert.False(back[1].Near(new Vector3(-3.4f, 41.25f, -900.5f), new Turn(0f, 0.70711f, 0f, 0.70711f)));
        }

        [Fact]
        public void BrokenEntriesAndEmptyTextAreLeftOut()
        {
            Assert.Empty(DriftState.Parse(""));
            Assert.Single(DriftState.Parse("x|1,2|0,0,0,1;y|1,2,3|0,0,0,1;z"));
            Assert.Equal("", DriftState.Write(new List<DriftState> { One("a|b", 0f) }));
        }

        [Fact]
        public void TheSavestateKeepsThemAndAnOldOneHasNone()
        {
            string error;
            SavestateFile s = new SavestateFile();
            s.Data = "x";
            Assert.DoesNotContain("rafts", s.Write());
            s.Rafts = DriftState.Write(new List<DriftState> { One("a-1", 10f) });
            SavestateFile back = SavestateFile.Parse(s.Write(), out error);
            Assert.Null(error);
            Assert.Equal(s.Rafts, back.Rafts);
        }
    }
}
