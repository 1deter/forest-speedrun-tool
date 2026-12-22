namespace ForestOverlay.Data
{
    // ------------------------------------------------------------------
    // The two surface scenes an in-place restore unloads and loads again
    // (SavestateBridge.ForceUnloadStreaming). The objects Game/SceneCache
    // keeps (the trees, the tree manager, the player's book, the endgame's
    // sections) live in other scenes, so these two coming and going does
    // not make a kept answer wrong (T-1046; the same CoopTreeId count with
    // both loaded and in a cave, game-notes *The frames of an in-place
    // restore*). Pure - tested.
    // ------------------------------------------------------------------
    public static class StreamedScenes
    {
        public const string Greebles = "MainSceneGreebles";
        public const string StorySpots = "MainSceneWorldStorySpots";

        /// A load / unload of this scene leaves the kept lookups valid.
        public static bool KeepsLookups(string scene)
        {
            return scene == Greebles || scene == StorySpots;
        }

        /// One of the endgame's scenes (endgame_streaming,
        /// endgame_animPrefabs): Megan's set-up lives nowhere else.
        public static bool IsEndgame(string scene)
        {
            return scene != null && scene.StartsWith("endgame", System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
