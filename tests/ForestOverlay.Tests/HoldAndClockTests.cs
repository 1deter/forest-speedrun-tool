using System.Collections.Generic;
using ForestOverlay.Data;
using UnityEngine;
using Xunit;

namespace ForestOverlay.Tests
{
    // T-1389: the restart hold and the clock that waits for the first input, frame by frame in
    // the order the plugin runs them - the first-input reading (WorldEvents), the timer's frame
    // (which ticks the hold), then practice (the auto-restart, the hold again).
    public class HoldAndClockTests
    {
        private sealed class Game : ITimerEvents, ITimerSink
        {
            private readonly FirstInputGate _gate = new FirstInputGate();
            private readonly RestartHold _hold = new RestartHold();
            private readonly RunTimer _timer = new RunTimer();
            private readonly Segment _spot = new Segment();
            private int _events, _frame, _ticked = -1;
            private bool _down, _placed;

            public Game()
            {
                _spot.Id = "spot";
                _spot.Start.Kind = TriggerKind.Event;
                _spot.Start.EventName = TriggerParser.FirstInput;
                _spot.End.Kind = TriggerKind.Manual;
                _gate.Forget();
            }

            public bool Holding { get { return _hold.Holding; } }
            public bool Running { get { return _timer.Recorder.State == RunRecorder.RunState.Running; } }
            public float Clock { get { return _timer.Recorder.Elapsed; } }

            // `far`: the placement moved him over 2 m, so the next reading is not the game's.
            public void Frame(bool down, bool place, bool placeFirst, bool far)
            {
                _frame++;
                _down = down;
                if (place && placeFirst) Place();   // a hotkey, before the readings
                bool jumped = _placed && far;
                _placed = false;
                if (_gate.Update(down && !jumped, jumped, _frame * 0.01f)) _events++;
                _timer.Frame(Vector3.zero, 0f, 0.01f, false, null, this, _frame, this);
                TickHold();
                if (place && !placeFirst) { Place(); TickHold(); }
            }

            private void Place()
            {
                _placed = true;
                _hold.Cancel();
                _timer.Arm(_spot, "r", Vector3.zero, null, _events, this);
                _gate.Rearm(true);
                Assert.True(_hold.Begin(true));
                _ticked = -1;
            }

            private void TickHold()
            {
                if (!_hold.Holding || _ticked == _frame) return;
                _ticked = _frame;
                bool waits = _timer.Recorder.State == RunRecorder.RunState.Armed;
                if (_down && waits) _gate.Rearm(true);
                _hold.Update(RestartHold.InputEnds(_down, waits), false, false, true);
            }

            int ITimerEvents.Count { get { return _events; } }
            string ITimerEvents.NameAt(int i) { return TriggerParser.FirstInput; }
            bool ITimerEvents.CompanionAt(int i) { return false; }
            void ITimerSink.RefreshInventory() { }
            void ITimerSink.EventSeen(int index, Vector3 position) { }
            void ITimerSink.Started() { }
            void ITimerSink.Split(int row, float t) { }
            void ITimerSink.EndBlocked(int next, Trigger outstanding) { }
            void ITimerSink.Finished() { }
            void ITimerSink.AutoSplit(string why) { }
            float ITimerSink.ClockDt(float dt) { TickHold(); return _hold.ClockDt(dt); }
        }

        public static IEnumerable<object[]> Orders()
        {
            for (int press = 0; press <= 16; press++)
                for (int release = press + 1; release <= 18; release++)
                    for (int way = 0; way < 4; way++)
                        yield return new object[] { press, release, (way & 1) != 0, (way & 2) != 0 };
        }

        [Theory]
        [MemberData(nameof(Orders))]
        public void HeIsNeverFreeWithTheClockWaiting(int press, int release, bool placeFirst, bool far)
        {
            const int placed = 10;
            Game g = new Game();
            for (int f = 0; f < 40; f++)
            {
                bool down = (f >= press && f < release) || f == 30 || f == 31;   // let go, then a second press
                g.Frame(down, f == placed, placeFirst, far);
                if (f < placed) continue;
                Assert.True(g.Holding != g.Running, "frame " + f + ": holding " + g.Holding + ", running " + g.Running);
                if (!g.Running) Assert.Equal(0f, g.Clock);
                // Held a while past the placement: that is the first input. Let go before: he waits.
                if (f == 29 && release > placed + 3) Assert.True(g.Running);
                if (f == 29 && release <= placed) Assert.True(g.Holding);
            }
            Assert.True(g.Running && g.Clock > 0f);
        }
    }
}
