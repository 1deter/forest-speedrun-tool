using System;
using System.Collections.Generic;
using System.Reflection;
using ForestOverlay.Data;
using Xunit;

namespace ForestOverlay.Tests
{
    // Which methods tell of every script of a type as it wakes (Data/WakeHooks, T-2616).
    public class WakeHooksTests
    {
        private class Script { private void Awake() { } }                  // the engine's own base: never looked at
        private class Plant : Script { private void Awake() { } }
        private class Bush : Plant { }                                     // its base's, though that is private
        private class Tree : Plant { protected virtual void Awake() { } }  // its own, which calls no base
        private class Pine : Tree { protected override void Awake() { } }
        private abstract class Shape : Script { }
        private class Mute : Shape { private void Awake(int no) { } private void OnEnable() { } }
        private class Loud : Shape { private void Awake() { } private void OnEnable() { } }
        private class Many<T> : Script { private void Awake() { } }
        private class One : Many<int> { }

        private static readonly Type[] All = { typeof(Plant), typeof(Bush), typeof(Tree), typeof(Pine), typeof(Shape), typeof(Mute), typeof(Loud), typeof(Many<>), typeof(One), null };

        private static List<Type> MadeOf(Type t) { return WakeHooks.Made(new[] { t }, All, typeof(Script))[t]; }

        private static string Names(List<MethodInfo> hooks)
        {
            List<string> names = new List<string>();
            foreach (MethodInfo m in hooks) names.Add(m.DeclaringType.Name + "." + m.Name);
            return string.Join(" ", names);
        }

        [Fact]
        public void EveryClassThatCanStandInTheWorldIsLookedAt()
        {
            Assert.Equal(new[] { typeof(Plant), typeof(Bush), typeof(Tree), typeof(Pine) }, MadeOf(typeof(Plant)));
            Assert.Equal(new[] { typeof(Mute), typeof(Loud) }, MadeOf(typeof(Shape)));
        }

        [Fact]
        public void AClassUnderTwoWantedTypesIsInBoth()
        {
            Dictionary<Type, List<Type>> made = WakeHooks.Made(new[] { typeof(Plant), typeof(Tree) }, All, typeof(Script));
            Assert.Contains(typeof(Pine), made[typeof(Plant)]);
            Assert.Contains(typeof(Pine), made[typeof(Tree)]);
        }

        [Fact]
        public void EachMethodTheEngineCallsIsHookedOnce()
        {
            Assert.Equal("Plant.Awake Tree.Awake Pine.Awake", Names(WakeHooks.For(MadeOf(typeof(Plant)), typeof(Script), "Awake")));
        }

        [Fact]
        public void OneClassWithoutItMeansASearch()
        {
            Assert.Null(WakeHooks.For(MadeOf(typeof(Shape)), typeof(Script), "Awake"));   // with a number it is no wake
            Assert.Equal("Mute.OnEnable Loud.OnEnable", Names(WakeHooks.For(MadeOf(typeof(Shape)), typeof(Script), "OnEnable")));
        }

        [Fact]
        public void ATypeTheGameNeverMakesOrOneOfAGenericClassMeansASearch()
        {
            Assert.Null(WakeHooks.For(new List<Type>(), typeof(Script), "Awake"));
            Assert.Null(WakeHooks.For(new[] { typeof(One) }, typeof(Script), "Awake"));
        }
    }
}
