using System.Collections;
using System.Collections.Generic;
using ForestOverlay.Data;
using ForestOverlay.Game;
using Xunit;

namespace ForestOverlay.Tests
{
    // What a console command needs of the console, read from its code (T-1443): on a console of our own.
    public class ConsoleCodeTests
    {
        public class Behaviour
        {
            public object StartCoroutine(IEnumerator e) { return e; }
            public void Invoke(string name, float after) { }
        }

        public static class Out { public static int Sum; }

#pragma warning disable 0649, 0169, 0414
        public class Console : Behaviour
        {
            public static Console Instance;
            private static readonly List<string> Table = new List<string>();
            private static List<string> _late;
            private readonly List<string> _made = new List<string>();
            private object _woken, _fromScene, _lamp;
            private int _count, _wokenCount;
            private bool _fps;

            private void Awake() { Instance = this; Fill(); _wokenCount = 3; }
            private void Fill() { _woken = new object(); _late = new List<string>(); }
            private void OnGUI() { Window(); }
            private void Window() { if (_fps) Out.Sum++; }

            private void _plain(string s) { switch (s) { case "on": Out.Sum = 1; break; case "off": Out.Sum = 0; break; } }
            private void _usesMade(string s) { _made.Add(s); Table.Add(s); _count++; }
            private void _makesItself(string s) { if (_lamp == null) _lamp = new object(); Out.Sum = _lamp.GetHashCode(); }
            private void _usesWoken(string s) { Deeper(); }
            private void Deeper() { Out.Sum = _woken.GetHashCode(); }
            private void _usesWokenCount(string s) { Out.Sum = _wokenCount; }
            private void _usesScene(string s) { Out.Sum = _fromScene.GetHashCode(); }
            private void _usesInstance(string s) { Instance._plain(s); }
            private void _usesLate(string s) { _late.Add(s); }
            private void _later(string s) { StartCoroutine(Go()); }
            private void _invokes(object o) { Invoke("Fill", 1f); }
            private void _forItsWindow(string s) { _fps = !_fps; }
            private void _noArgument() { }
            private IEnumerator Go() { yield return null; }
        }
#pragma warning restore 0649, 0169, 0414

        private static readonly ConsoleCode Code = new ConsoleCode(typeof(Console), typeof(Behaviour).FullName);

        [Theory]
        [InlineData("_plain", null)]
        [InlineData("_usesMade", null)]
        [InlineData("_makesItself", null)]
        [InlineData("_usesWoken", "needs _woken")]
        [InlineData("_usesWokenCount", "needs _wokenCount")]
        [InlineData("_usesScene", "needs _fromScene")]
        [InlineData("_usesInstance", "needs Instance")]
        [InlineData("_usesLate", "needs _late")]
        [InlineData("_later", "goes on after the call")]
        [InlineData("_invokes", "goes on after the call")]
        [InlineData("_forItsWindow", "left to the console's window: _fps")]
        public void WhatItsCodeNeedsRulesItOut(string method, string fault)
        {
            Assert.Equal("", Code.Trouble);
            Assert.Equal(fault, ConsoleCommands.Fault(method, Code.Look(Code.Command(method))));
        }

        [Fact]
        public void ACommandTakesOneArgument()
        {
            Assert.Null(Code.Command("_noArgument"));
            Assert.Null(Code.Command("_nothing"));
        }
    }
}
