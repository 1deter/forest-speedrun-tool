using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The input the run file's GameActions does not read itself (T-0474):
    // a TAS replay (Game/TasInput) and the bridge's injected input
    // (Game/InputInject), in the order a replay > the real hands +
    // injected. In the Dev practice file only; set on GameActions.Other
    // when InputInject installs, null otherwise.
    // ------------------------------------------------------------------
    public sealed class InputSeam : IOtherInput
    {
        public static readonly InputSeam Instance = new InputSeam();

        public OtherInputMode Mode
        {
            get
            {
                TasInput.Mode mode = TasInput.Current;
                if (mode == TasInput.Mode.Blocking) return OtherInputMode.Blocking;
                if (mode == TasInput.Mode.Playing) return OtherInputMode.Replacing;
                return InputInject.State.Any ? OtherInputMode.Adding : OtherInputMode.None;
            }
        }

        public bool Held(string name, int sign)
        {
            if (TasInput.Current == TasInput.Mode.Playing) return TasInput.ReplayHeld(name, sign);
            int frame = Time.frameCount;
            float now = Time.realtimeSinceStartup, v;
            if (sign > 0 && InputInject.State.Held(name, frame, now)) return true;
            return InputInject.State.TryAxis(name, frame, now, out v) && (sign > 0 ? v > 0.1f : v < -0.1f);
        }

        public float Axis(string name)
        {
            return TasInput.Current == TasInput.Mode.Playing ? TasInput.ReplayAxis(name) : 0f;
        }
    }
}
