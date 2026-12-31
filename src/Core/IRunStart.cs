using System;
using ForestOverlay.Data;

namespace ForestOverlay.Core
{
    // A run spot's start through the game's own load (T-0469; decisions.md
    // *Refactor and race build*: "Runs start from the centralised preset
    // saves, through the game's own load"). Not the savestate restore: no
    // fix-ups after the load, nothing practice. Game/RunStartLoad is it;
    // the Practice module's Restart on a run spot calls it, run mode reads
    // Busy and the hash of what loaded from Data/RunPreset.
    public interface IRunStart
    {
        /// Loads `preset` (from the title screen through the menu's own
        /// load, in game through Resume as the death reload does). `done`
        /// gets null once in game, else why not - also when it could not
        /// start (then at once).
        void Start(RunPreset preset, Action<string> done);

        /// A run start's load is under way.
        bool Busy { get; }

        /// The player can move: past every loading screen and the plane.
        bool PlayerHasControl { get; }
    }
}
