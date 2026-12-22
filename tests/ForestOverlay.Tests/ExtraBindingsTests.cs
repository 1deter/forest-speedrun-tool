using System;
using System.Collections.Generic;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    public class ExtraBindingsTests
    {
        // A few KeyCode names, as the game side's Enum check would accept them.
        private static readonly string[] Keys = { "J", "K", "Space", "LeftShift", "F5" };

        private static string KeyName(string s)
        {
            foreach (string k in Keys)
                if (string.Equals(k, s, StringComparison.OrdinalIgnoreCase)) return k;
            return null;
        }

        private static List<ExtraBinding> P(string text, List<string> skipped = null)
        {
            return ExtraBindings.Parse(text, KeyName, skipped);
        }

        [Fact]
        public void Parse_Format_RoundTrip()
        {
            const string text = "Jump=WheelUp, Crouch=Mouse3, Vertical-=K";
            List<ExtraBinding> list = P(text);
            Assert.Equal(3, list.Count);
            Assert.Equal(text, ExtraBindings.Format(list));
            Assert.Equal(text, ExtraBindings.Format(P(ExtraBindings.Format(list))));
        }

        [Fact]
        public void SameInputOnAnotherAction_IsDroppedOnParse()
        {
            List<string> skipped = new List<string>();
            List<ExtraBinding> list = P("Jump=K, Crouch=K, Vertical-=K, Vertical-=K, Run=J", skipped);
            Assert.Equal("Jump=K, Run=J", ExtraBindings.Format(list));
            Assert.Equal(3, skipped.Count);
        }

        [Fact]
        public void Clashing_FindsOtherActionOnly()
        {
            List<ExtraBinding> list = P("Jump=K");
            Assert.Null(ExtraBindings.Clashing(list, ExtraBindings.Make("Jump", false, "K", KeyName)));
            Assert.NotNull(ExtraBindings.Clashing(list, ExtraBindings.Make("Crouch", false, "K", KeyName)));
            Assert.Null(ExtraBindings.Clashing(list, ExtraBindings.Make("Crouch", false, "J", KeyName)));
        }

        [Fact]
        public void Clashing_OnePoleAndTheOtherOfOneAxisClash()
        {
            List<ExtraBinding> list = P("Vertical=K");
            Assert.Null(ExtraBindings.Clashing(list, ExtraBindings.Make("Vertical", false, "K", KeyName)));
            Assert.NotNull(ExtraBindings.Clashing(list, ExtraBindings.Make("Vertical", true, "K", KeyName)));
        }

        [Fact]
        public void SameSlot_NeedsSameActionAndSide()
        {
            Assert.True(ExtraBindings.SameSlot("Jump", false, "jump", false));
            Assert.False(ExtraBindings.SameSlot("Vertical", false, "Vertical", true));
            Assert.False(ExtraBindings.SameSlot("Jump", false, "Run", false));
        }

        [Fact]
        public void MouseButtons_AreElements3To9()
        {
            for (int i = 0; i <= 6; i++)
            {
                ExtraBinding b = P("Jump=Mouse" + i)[0];
                Assert.Equal(BindInput.MouseButton, b.Kind);
                Assert.Equal(3 + i, b.Element);
                Assert.Equal("Mouse" + i, b.Input);
                Assert.True(b.IsMouse);
            }
            Assert.Equal("Mouse3", P("Jump=mouse3")[0].Input);   // any case, saved canonical
        }

        [Fact]
        public void WheelTokens_AreElement2_UpAndDown()
        {
            ExtraBinding up = P("Jump=WheelUp")[0];
            ExtraBinding down = P("Jump=wheeldown")[0];
            Assert.Equal(BindInput.Wheel, up.Kind);
            Assert.Equal(2, up.Element);
            Assert.False(up.WheelDown);
            Assert.Equal(2, down.Element);
            Assert.True(down.WheelDown);
            Assert.Equal("WheelDown", down.Input);
        }

        [Fact]
        public void Keys_AreCanonical_AndHaveNoElement()
        {
            ExtraBinding b = P("Jump=leftshift")[0];
            Assert.Equal(BindInput.Key, b.Kind);
            Assert.Equal("LeftShift", b.Input);
            Assert.Equal(-1, b.Element);
            Assert.False(b.IsMouse);
        }

        [Fact]
        public void AxisSuffix_MinusIsNegative_PlusIsDefault()
        {
            List<ExtraBinding> list = P("Vertical-=K, Vertical+=J, Mouse X=Space");
            Assert.True(list[0].Negative);
            Assert.Equal("Vertical", list[0].Action);
            Assert.False(list[1].Negative);
            Assert.Equal("Vertical", list[1].Action);
            Assert.Equal("Mouse X", list[2].Action);   // a name with a space
            Assert.Equal("Vertical-=K, Vertical=J, Mouse X=Space", ExtraBindings.Format(list));
        }

        [Fact]
        public void Duplicates_AreDropped_SidesAreDifferent()
        {
            List<ExtraBinding> list = P("Jump=J, jump=J, Jump+=j, Jump-=Space, Jump=K");
            Assert.Equal("Jump=J, Jump-=Space, Jump=K", ExtraBindings.Format(list));
            Assert.False(ExtraBindings.AddUnique(list, ExtraBindings.Make("Jump", false, "J", KeyName)));
            Assert.True(ExtraBindings.AddUnique(list, ExtraBindings.Make("Jump", false, "WheelUp", KeyName)));
            Assert.Equal(4, list.Count);
        }

        [Fact]
        public void Garbage_IsSkippedAndReported_NeverThrows()
        {
            List<string> skipped = new List<string>();
            List<ExtraBinding> list = P("Jump=J, nonsense, =K, Jump=, Jump=NotAKey, Jump=Mouse7, Jump=Mouse, ,,  Crouch=Mouse3 ", skipped);
            Assert.Equal("Jump=J, Crouch=Mouse3", ExtraBindings.Format(list));
            Assert.Equal(new[] { "nonsense", "=K", "Jump=", "Jump=NotAKey", "Jump=Mouse7", "Jump=Mouse" }, skipped.ToArray());
            Assert.Empty(P("-=J"));   // a sign with no action
        }

        [Fact]
        public void Empty_IsAnEmptyList()
        {
            Assert.Empty(P(""));
            Assert.Empty(P(null));
            Assert.Empty(P("  ,  "));
            Assert.Equal("", ExtraBindings.Format(new List<ExtraBinding>()));
            Assert.Equal("", ExtraBindings.Format(null));
        }

        [Fact]
        public void InputLabel_NamesMouseAndWheel()
        {
            Assert.Equal("Mouse wheel up", ExtraBindings.InputLabel("WheelUp"));
            Assert.Equal("Mouse wheel down", ExtraBindings.InputLabel("WheelDown"));
            Assert.Equal("Left mouse", ExtraBindings.InputLabel("Mouse0"));
            Assert.Equal("Mouse 4", ExtraBindings.InputLabel("Mouse3"));
            Assert.Equal("J", ExtraBindings.InputLabel("J"));
        }

        [Fact]
        public void Holds_LightsTheActionOfAHeldKeyOrATurnedWheel()
        {
            // T-1008 (author QA 2026-12-19 #21): a remap to Jump lights Jump on the input overlay
            List<ExtraBinding> list = P("Jump=WheelUp,Crouch=K,Horizontal-=J");
            Assert.True(ExtraBindings.Holds(list, i => false, 1f, "Jump", false));
            Assert.False(ExtraBindings.Holds(list, i => false, -1f, "Jump", false));   // the other way
            Assert.False(ExtraBindings.Holds(list, i => false, 0f, "Jump", false));
            Assert.True(ExtraBindings.Holds(list, i => i == 1, 0f, "Crouch", false));
            Assert.False(ExtraBindings.Holds(list, i => i == 1, 0f, "Jump", false));
            Assert.True(ExtraBindings.Holds(list, i => i == 2, 0f, "Horizontal", true));
            Assert.False(ExtraBindings.Holds(list, i => i == 2, 0f, "Horizontal", false));   // its side only
            Assert.False(ExtraBindings.Holds(list, i => true, 0f, "", false));
            Assert.False(ExtraBindings.Holds(null, i => true, 0f, "Jump", false));
        }

        [Fact]
        public void TheEnterThatPickedTheActionIsNotItsKey()
        {
            PickingEnter p = new PickingEnter();
            p.Picked(100, true);
            Assert.False(p.Binds(100, true));    // the same press, the same frame
            Assert.False(p.Binds(101, true));    // still down
            Assert.True(p.Binds(110, false));    // let go
            Assert.True(p.Binds(120, true));     // pressed again: a key like any other
        }

        [Fact]
        public void AnEnterWhoseStateTrailsItsEventStillWaitsForTheRelease()
        {
            PickingEnter p = new PickingEnter();
            p.Picked(100, true);
            Assert.False(p.Binds(100, false));
            Assert.False(p.Binds(101, true));
            Assert.True(p.Binds(102, false));
        }

        [Fact]
        public void AfterAClickEnterBindsAtOnce()
        {
            PickingEnter p = new PickingEnter();
            p.Picked(100, true);
            p.Picked(200, false);
            Assert.True(p.Binds(200, true));
        }
    }
}
