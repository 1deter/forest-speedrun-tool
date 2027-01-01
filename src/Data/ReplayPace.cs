namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // How fast the game's own time runs under a replay (author, 2026-12-22:
    // "there's 3 things i noticed that are moving while the replay is
    // finished/paused"; T-1216, Game/WorldPace): at the replay's speed, and
    // not at all while its clock stands. Pure: in the tests.
    // ------------------------------------------------------------------
    public static class ReplayPace
    {
        /// Leave the game's time scale as it is this frame.
        public const float Leave = -1f;

        /// `standing`: the replay's clock does not run (paused, at its end,
        /// its playhead held). `settling`: something the game does in its own
        /// time is still under way (the start's enemies being placed, a cave
        /// streaming in): it gets its time, or it would never be done, and a
        /// faster scale (`now`) is its own, a cutscene's fast-forward.
        /// `fading`: a standing replay lacks only a cave's light, which fades in
        /// game time (Data/ReplayWorld.LightBehind): that goes fast, after the rest.
        /// `pauseMenu`: the game's pause menu is up and stops time itself.
        public static float Scale(bool standing, float speed, bool settling, bool pauseMenu, float now, bool fading = false)
        {
            if (pauseMenu) return Leave;
            if (settling) return now < 1f ? 1f : Leave;
            return !standing ? speed : fading ? Fast : 0f;
        }

        /// A fade's pace: as fast as a new game's start goes, where faster was seen to end otherwise (game-notes *Above x10*).
        public const float Fast = 10f;
        private const float FastFrame = 0.1f;   // the game's seconds a frame of it may move

        /// Time.maximumDeltaTime meanwhile: Unity takes it times the scale, so a long frame would be seconds of the game's
        /// time. Never below a step of the physics, or Unity makes it that.
        public static float FastCap(float fixedStep) { return System.Math.Max(fixedStep, FastFrame / Fast); }

        public enum Sound { On, Muted, Paused }

        /// The world's sounds with `scale`, what Scale said. A replay that stands is silent always: paused where the world
        /// stands too; while the game settles something they are muted, or all that began meanwhile would come at once later (T-2808).
        public static Sound Sounds(bool standing, bool pauseMenu, float scale)
        {
            if (!standing || pauseMenu) return Sound.On;
            return scale == 0f ? Sound.Paused : Sound.Muted;
        }

        /// The physics step for a time scale: finer in slow motion, or things
        /// that fall would move five times a second at a tenth of the speed.
        public static float FixedStep(float normal, float scale)
        {
            return scale > 0f && scale < 1f ? normal * scale : normal;
        }
    }
}
