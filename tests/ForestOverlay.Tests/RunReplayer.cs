using System;
using System.Collections.Generic;
using ForestOverlay.Data;

namespace ForestOverlay.Tests
{
    /// Plays a finished attempt into a new one as the recorder filled it: Until(t) adds what came up to t.
    internal sealed class RunReplayer
    {
        public readonly Attempt Run = new Attempt();
        private readonly Attempt _from;
        private readonly Dictionary<ActorTrack, ActorTrack> _actors = new Dictionary<ActorTrack, ActorTrack>();

        public RunReplayer(Attempt from) { _from = from; }

        private static void Add<T>(IList<T> to, IList<T> from, float t, Func<T, float> at)
        {
            while (to.Count < from.Count && at(from[to.Count]) <= t) to.Add(from[to.Count]);
        }

        private static void Add(AnimTrack to, AnimTrack from, float t)
        {
            Add(to.LayerKeys, from.LayerKeys, t, k => k.T);
            Add(to.FloatKeys, from.FloatKeys, t, k => k.T);
            Add(to.YawKeys, from.YawKeys, t, k => k.T);
            Add(to.HeldChanges, from.HeldChanges, t, k => k.T);
        }

        public void Until(float t)
        {
            Add(Run.Samples, _from.Samples, t, s => s.T);
            Add(Run.States, _from.States, t, s => s.T);
            Add(Run.Items, _from.Items, t, s => s.T);
            Add(Run.Events, _from.Events, t, s => s.T);
            Add(Run.Buildings, _from.Buildings, t, s => s.T);
            // A building's logs come a second after it; a blueprint has some of its own for three seconds.
            for (int i = 0; i < Run.Buildings.Count; i++)
            {
                RunBuilding b = Run.Buildings[i];
                BuildingPieces made = _from.Buildings[i].Pieces;
                if (made == null) continue;
                if (b.Pieces == made) { b.Pieces = new BuildingPieces(); Run.Buildings[i] = b; }
                if (b.State == RunBuilding.Built) { if (t >= b.T + 1 && b.Pieces.Items.Count == 0) b.Pieces.Take(made); }
                else if (t < b.T + 3) { if (b.Pieces.Items.Count == 0) { b.Pieces.Meshes.Add("ghost"); b.Pieces.Items.Add(new BuildingPiece { Scale = new UnityEngine.Vector3(1, 1, 1) }); } }
                else b.Pieces.Clear();
            }
            Add(Run.Looks, _from.Looks, t, s => s.T);
            if (_from.Anim != null)
            {
                if (Run.Anim == null) Run.Anim = new AnimTrack(_from.Anim.Layers, _from.Anim.Floats);
                Add(Run.Anim, _from.Anim, t);
            }
            if (_from.Keys != null)
            {
                if (Run.Keys == null) Run.Keys = new KeyTrack(_from.Keys.Names);
                Add(Run.Keys.Changes, _from.Keys.Changes, t, k => k.T);
            }
            if (_from.QuickSlots != null)
            {
                if (Run.QuickSlots == null) Run.QuickSlots = new QuickSlotTrack();
                Add(Run.QuickSlots.Samples, _from.QuickSlots.Samples, t, k => k.T);
            }
            if (_from.Actors == null) return;
            if (Run.Actors == null) Run.Actors = new ActorSet();
            for (int i = 0; i < _from.Actors.Actors.Count && _from.Actors.Actors[i].From <= t; i++)
            {
                ActorTrack a = _from.Actors.Actors[i], b;
                if (!_actors.TryGetValue(a, out b))
                {
                    while (Run.Actors.Shapes.Count <= a.Shape) Run.Actors.Shapes.Add(_from.Actors.Shapes[Run.Actors.Shapes.Count]);
                    // Its look comes half a second late, as it does for one first seen with its renderers off.
                    b = new ActorTrack { Id = a.Id, Kind = a.Kind, From = a.From, Shape = a.Shape, Anim = new AnimTrack(a.Anim.Layers, a.Anim.Floats) };
                    _actors[a] = b;
                    Run.Actors.Actors.Add(b);
                }
                if (t >= a.From + 0.5f) b.Look = a.Look;
                Add(b.Pos, a.Pos, t, k => k.T);
                Add(b.Anim, a.Anim, t);
                Add(b.Marks, a.Marks, t, k => k.T);
                Add(b.Looks, a.Looks, t, k => k.T);
            }
            Add(Run.Actors.Breaks, _from.Actors.Breaks, t, k => k.T);
        }

        /// Everything, and the header.
        public void End()
        {
            Until(float.MaxValue);
            Run.AnchorLabel = _from.AnchorLabel; Run.RecordedUtc = _from.RecordedUtc; Run.Duration = _from.Duration; Run.Route = _from.Route;
            Run.Splits = _from.Splits; Run.RunnerId = _from.RunnerId; Run.RunnerName = _from.RunnerName; Run.Channels = _from.Channels;
            Run.HasLoads = _from.HasLoads; Run.Loads = _from.Loads; Run.LoadTime = _from.LoadTime; Run.SplitLoads = _from.SplitLoads;
            Run.HasPlane = _from.HasPlane; Run.Plane = _from.Plane; Run.PlaneYaw = _from.PlaneYaw; Run.ModApi = _from.ModApi; Run.Mods = _from.Mods;
            Run.Perf = _from.Perf;
            Run.Marks.AddRange(_from.Marks);
            if (Run.Actors != null) Run.Actors.FullAt = _from.Actors.FullAt;
        }
    }
}
