using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Patches that make the game allocate less (Next up 6). Every managed
    // allocation brings the next garbage collection closer, and each one
    // is a 90+ ms frame (the Boehm pause over a ~280 MB heap). Measured
    // with the allocation tracker (v0.24.91, Slot 1 surface, standing
    // still, ~200 fps): ~420 KB/s. These cut ~250 KB/s of it.
    //
    // Each one is behaviour-preserving (the game computes and draws the
    // same things), has its own switch (`[Performance]`, on by default,
    // the Developer tab, Dev build, T-0807), applies and removes live, and logs one line.
    //
    // 1. Overlay layout (ours): Unity runs an IMGUI layout pass - a new
    //    GUILayoutGroup, its list and a RectOffset - for every OnGUI
    //    behaviour with useGUILayout on, every frame. The overlay uses no
    //    GUILayout; only GUI.Window needs the pass, so it is on only while
    //    one of our windows is showing, and while a new-game start's cover
    //    is up (without the pass our OnGUI draws under the game's IMGUI fade;
    //    T-0949, gotcha 134; Data/HudGate.NeedsLayout, read by Plugin.Update).
    // 2. Post-processing layout: PostProcessingBehaviour.OnGUI acts on
    //    Repaint only (the Scion eye-adaptation switch, debug textures by
    //    GUI.DrawTexture) - its layout pass is pure waste, per camera.
    // 3. Ocean comparer: Ceto.ProjectedGrid.m_grids is a Dictionary keyed
    //    by the MESH_RESOLUTION enum with the default comparer, which on
    //    this Mono boxes the key on every lookup (~21 a frame: Update and
    //    every camera's OceanOnPostRender). Same dictionary, a comparer
    //    that compares the enum's int without boxing; hash = the value,
    //    as the default's, so even the iteration order is unchanged.
    // 4. Atmosphere arrays: TheForestAtmosphere.UpdateShaderParameters
    //    (per camera, per frame) allocates two Vector3[4] that
    //    Camera.CalculateFrustumCorners fills completely before they are
    //    read, and that never leave the method. A transpiler hands it two
    //    kept arrays instead.
    // 5. Asset unloads merged: entering a cave, GreebleZonesManager and
    //    SceneUnloadInCave each ask ResourcesHelper.UnloadUnusedAssets for
    //    a sweep 0.1 s after their scenes unload - two full walks of every
    //    loaded object at once (bridge, 2026-09-26: 660 ms and 1.02 s,
    //    frames of 361 / 368 ms). A request while a sweep is still running
    //    gets that sweep's operation (callers only wait on it). The
    //    operation waits in Unity's queue and does its whole walk in its
    //    last frame (IntegrateMainThread, game-notes T-0612, T-0950), so a
    //    scene that unloads while it waits is swept with it: the second
    //    sweep that used to follow for it only repeated the ~0.36 s frame
    //    at every cave entry on foot (T-1713). Often the first walk is over
    //    before the second call gets its turn (5 of 11 entries), which
    //    by the frames was queued by then (seen since: 11 of 11 entries froze once): so while the other loader's DelayedCleanUp is queued the
    //    first is left out, and the second walks for both (T-2090,
    //    Data/SweepTurn; should it never come, the first runs after all).
    // 7, 13, 14. REMOVED in T-0473 (author 2026-11-17): the experimental
    //    save-load hand-over, half-rate sun shadows and no grass bending in caves.
    // 8. The endgame load of our restores in the background (on by
    //    default: the restore holds the player anyway; the game's own
    //    trigger crossing is untouched) - EndgameLoader.PatchStream.
    // 9. The endgame load in play in the background: only with the practice
    //    file, never in an official run (T-0816, T-2210; in runs too from
    //    v0.24.111 to v0.24.507). The game's own load behind the vault door
    //    (a ~5 s frozen frame inside the door's cutscene) goes async too;
    //    the player is pinned if it outlasts the cutscene. Same transpiler
    //    as 8. Why not in runs: where Time.maximumDeltaTime is 0.3333 (no
    //    save loaded since the game started) the frozen frame counts as a
    //    third of a second only, so with the game's own load control comes
    //    back 4.45 s later (2026-12-24; after a save load no difference).
    //    For the moderators: T-0868. Off while GameLoads is on.
    // 10. The endgame-animation sweep at load (IL, 2026-09-26): on every
    //    game-scene load animClipMemoryManager.Start -> UnloadEndGameAnimation
    //    starts three AnimationLoadManager.UnloadAnimation coroutines
    //    (refreshAssets false) and, in the same frame, a full
    //    ResourcesHelper.UnloadUnusedAssets - 1.05-1.20 s, one frame of
    //    550-800 ms, inside the load. Each coroutine first waits on a
    //    Resources.LoadAsync of the "<clip> Empty" placeholder and only then
    //    swaps the clip out, so the sweep runs while the three clips are
    //    still referenced and cannot free them. A transpiler removes that
    //    one `call UnloadUnusedAssets; pop`; the coroutines run as before.
    //    A/B (bridge, v0.24.109, Full loads of phantom-a, off/on/on/off):
    //    Unity objects after the load 497431 / 497250 / 497458 / 497451 -
    //    the sweep frees nothing; "in game after" 5.4 / 5.0 / 5.2 / 5.7 s.
    //    The big frame at that point stays (766-917 ms with it on): it is
    //    the new scene's own start-up; the sweep only added to it. On by
    //    default since v0.24.110 (key renamed so v0.24.109's saved "off"
    //    does not keep it off).
    // 11-12. Cameras that draw what nobody sees (raw FPS, v0.24.116):
    //    the terrain's leftover grass camera off, the endgame's plane
    //    screen rendered only when the screen is drawn - Game/CameraTrim.
    //    Each camera costs the main thread ~0.25 ms a frame whatever it
    //    draws; these are frame time, not garbage.
    //    Not done: skipping the action-icon camera mid-frame (v0.24.119,
    //    withdrawn in v0.24.120) - disabling the last screen camera in an
    //    earlier camera's onPreCull left the picture frozen (game-notes).
    // 15. REMOVED in v0.24.210 (author: changes physics noticeably, maks).
    //    Was: physics at 30 Hz - the game's own hidden
    //    "Low Quality Physics" option (PlayerPreferences.SetLowQualityPhysics:
    //    fixedDeltaTime 1/30 instead of 1/60; treeHitTrigger and RaftPush
    //    read the flag and adapt). Its widget is gone from the options menu;
    //    the game still reads the saved pref at startup and has the console
    //    command `physics30Fps`. A save load resets fixedDeltaTime
    //    (LevelLoader.Load), so it is applied again whenever the step is back
    //    at exactly 1/60 (never over PlayMaker's ScaleTime slow motion).
    //    Measured: 5.26 -> 4.98 ms a frame here (a step in 32% -> 15% of
    //    frames); a physics step costs ~1.8 ms on sxczurass's i5.
    // 16. The sun post-process material (T-0149): in the endgame the game
    //    switches SunshinePostprocess off and on every frame and each
    //    OnEnable leaks a new Material; a prefix keeps the live one (at the
    //    end of the class).
    // 17. A restore's last read kept (T-0202): the state file parsed and
    //    its level data decompressed + deserialized are kept for the next
    //    restore of the same state, and LoadNow is handed the decompressed
    //    bytes in place of the text (it decompresses the text into the same
    //    bytes and only reads them, IL). Data/KeptRead says when it is the
    //    same state. ~7 MB less garbage a restore.
    // 18. The old plane wrecks' nav cutters (T-0202): an in-place restore
    //    re-creates the wreck and the overlay removes the old one; its
    //    navCubeCutter sat at the scene root and outlived it - one more
    //    navmesh obstacle at the same spot per restore. Removed with their
    //    wreck (SavestateBridge.ClearOldPlaneHulls); the navmesh is as a
    //    load leaves it (bridge: NodeHash the same with and without).
    // 19. The restore's own asset sweep (T-0279): an in-place restore
    //    force-unloads the greeble zones and the surface scenes and loads
    //    them again a moment later; each Unload queues
    //    Invoke("DelayedCleanUp", 0.1) -> ResourcesHelper.UnloadUnusedAssets,
    //    a 320-490 ms frame every surface Quick load that only frees memory
    //    the scenes take back. The restore cancels the invokes its own
    //    unload queued (SavestateBridge.ForceUnloadStreaming); one already
    //    queued by the game (entering a cave) is left alone.
    //    T-0504: a scene whose load is still in flight when the restore
    //    force-unloads has nothing to unload (Unload() acts only once
    //    _loadedSceneRoot is set), so nothing is queued to cancel; when the
    //    load lands, the scheduler's CheckInCave (_forcedUnload still true)
    //    unloads it and queues the sweep. So the restore also holds a window
    //    (Data/SweepWindow) in which a DelayedCleanUp of anything not already
    //    sweeping is refused by a prefix on both loaders' DelayedCleanUp.
    // 20. The re-created plane wreck's navmesh updates (T-0278): the new
    //    wreck's nav cut and the old one's removal each recalculated the
    //    same box with the same cutter in it (~180 ms + ~7.7 MB each) -
    //    skipped while a wreck at the same pose keeps the cut
    //    (Game/WreckNav, Data/WreckCuts).
    // 21. A checkpoint state's capture (T-0072): LevelSerializer's
    //    SerializeLevel(bool) wraps the level's bytes in UnloadUnusedAssets
    //    and two or three GC.Collect, and the streaming unload queues a
    //    DelayedCleanUp sweep - ~0.8 s of frames that only free memory.
    //    The capture takes SerializeLevel(false, null)'s bytes (the same
    //    data), cancels its own sweep, and builds the text on a worker.
    // 22. A checkpoint state's snapshots (T-0072): the keepers' notes before
    //    the serialize (~15 scene searches, ~0.14 s) run over several
    //    frames, ~4 ms of work or one step a frame (SavestateModule
    //    SnapshotsSpread); pickups last, the frame before the serialize.
    // 23. The game's separate particle camera off, ON by default (T-0198):
    //    the main camera draws layer 1 itself - Game/CameraTrim (6).
    // 24-27. Four small garbage makers, exact (T-0203): the ocean's spectrum
    //    key, the cave spawn sort, the terrain texture read, the fish spawn
    //    check - Game/GarbagePatches.
    // 28. A save load's 0.5 s wait at timeScale 1, not 0.1 (T-0793): only
    //    with the practice file (T-2210), off while GameLoads is on -
    //    Game/LoadWaitSpeed.
    // 29. The title's prefab request made while the title idles (T-0795): Dev
    //    build only, off, until the tester's A/B - Game/TitlePrefabs.
    // 30. An in-place restore's work in the seconds after it (T-1046): the
    //    lookups kept through its own streaming reload (SceneCache), the
    //    captured families set up once and at once instead of the game's
    //    roll first and ours 1.5 s on (SetupHold), the leftover pickups
    //    found in one search right after the restore, not four 0.5 s on.
    // 31. The held map's fade without garbage (T-1711): Game/CaveMapFade.
    // 32. A cave entry's asset sweep (T-1712): Dev build only, off. The
    //    surface scenes' unload asks for the same clean-up as in 19, one
    //    frame of 376-430 ms about a second after the door; skipped, their
    //    ~45 MB stay in memory until the game's next sweep (T-0950).
    // ------------------------------------------------------------------
    public sealed class PerfPatches
    {
        /// Fix 1, read by Plugin.Update: only lay out our OnGUI while a
        /// window of ours is showing.
        public static bool OverlayLayout;

        /// Fixes 17 / 18, read by the savestate restore (T-0202).
        public static bool RestoreKeepLastRead;
        public static bool RestoreRemoveWreckCutters;
        /// Fix 19, read by the savestate restore (T-0279).
        public static bool RestoreSkipStreamingSweep;
        /// Fix 30, read by the savestate restore (T-1046).
        public static bool RestoreLessLateWork;
        /// Fix 19's window (T-0504): sweeps refused while a restore / lean
        /// capture holds the streaming unloaded. Opened by SavestateBridge.
        public static readonly ForestOverlay.Data.SweepWindow SweepWindow = new ForestOverlay.Data.SweepWindow();
        /// Fix 21, read by a checkpoint state's capture (T-0072).
        public static bool CheckpointCaptureLean;
        /// Fix 22, read by a checkpoint state's capture (T-0072).
        public static bool CheckpointCaptureSpread;

        private sealed class Fix
        {
            public string Key;
            public string Label;
            public ConfigEntry<bool> Cfg; // null = no switch
            public bool PracticeOnly;     // off while the practice file is not loaded
            public bool LoadTime;         // changes how long a load holds the player: off while GameLoads is on
            public Func<string> Apply;    // "" = applied, else why not
            public Action Remove;
            public bool Applied;
            public string Status = "off";
            public string Note = "";      // what it changes, shown under it
        }

        private readonly ManualLogSource _log;
        private readonly Harmony _harmony;
        private readonly List<Fix> _fixes = new List<Fix>();
        private readonly CameraTrim _cameras;
        private readonly ConfigEntry<bool> _gameLoads;

        public PerfPatches(ManualLogSource log, ConfigFile config, string harmonyId)
        {
            _log = log;
            _harmony = new Harmony(harmonyId + ".perf");
            _cameras = new CameraTrim(log, _harmony);
            _gameLoads = config.Bind("Performance", "GameLoadTimes", false,
                "Practice tool only: leave the vault door's freeze and the long wait in save loads as the game has them, as in an " +
                "official run. Off = both are shortened. An official run always has the game's own.");

            Add(config, "OverlayLayoutOnlyForWindows", "Overlay: no GUI layout pass without a window",
                "Skip Unity's GUI layout pass for the overlay while none of its windows is open and no run start is covering the screen (saves ~40 KB/s of garbage).",
                delegate { OverlayLayout = true; return ""; }, delegate { OverlayLayout = false; });
            Add(config, "PostProcessingNoLayout", "Post-processing: no GUI layout pass",
                "Skip Unity's GUI layout pass for the game's post-processing, which never uses it (saves ~80-110 KB/s of garbage).",
                ApplyPostProcessing, RemovePostProcessing);
            Add(config, "OceanNoBoxing", "Ocean: look up grids without boxing",
                "Give the ocean's grid table a comparer that does not box its keys (saves ~80 KB/s of garbage).",
                ApplyOcean, RemoveOcean);
            Add(config, "AtmosphereReuseArrays", "Atmosphere: reuse two arrays per camera",
                "Let the atmosphere reuse the two small arrays it fills every frame per camera (saves ~30 KB/s of garbage).",
                ApplyAtmosphere, RemoveAtmosphere);
            Add(config, "MergeAssetUnloads", "Loads: merge overlapping asset clean-ups",
                "When the game asks for an unused-asset clean-up while one is still running (entering a cave asks twice), " +
                "share the running one instead of walking everything again, and leave one out while the next is already asked for " +
                "(saves a ~0.4 s hitch on entering a cave).",
                ApplyUnloads, RemoveUnloads);
            Add(config, "VRSwitcherNoLayout", "VR switcher: no GUI layout pass",
                "Skip Unity's GUI layout pass for the game's VR switcher, which draws nothing outside VR (saves ~50 KB/s of garbage).",
                ApplyVrSwitcher, RemoveVrSwitcher);
            Add(config, "EndgameAsyncForRestores", "Savestates: load the endgame area in the background",
                "When a savestate restore loads the endgame area (a Full load of a state captured with it, or a Quick load that needs it), " +
                "load it in the background while the restore holds you, instead of the game's one ~5 s frozen frame. " +
                "The game's own load when you walk in during play is unchanged.",
                delegate { return EndgameLoader.PatchStream(_harmony, _log, false); }, delegate { EndgameLoader.UnpatchStream(_harmony, false); });
            // Practice file only, no key (T-2210; the author, 2026-12-24): in a new game it
            // gives control back 4.45 s earlier, and the speedrun.com moderators have not ruled on it
            // (T-0868). A runner's opt-in for runs = PracticeOnly off here, and its own row.
            // On by default from v0.24.111 to v0.24.507: a saved value is dropped, not carried over.
            DropKey(config, "EndgameAsyncAtVaultDoor");
            Add(null, "EndgameAsyncAtVaultDoor", "Endgame: load it in the background at the vault door",
                "The game's own load of the endgame area after the vault door opens runs in the background during the door's cutscene, " +
                "instead of freezing the picture for one ~5 s frame. If the load outlasts the cutscene you are held in place until it " +
                "is in. A load started outside the cutscene (walking back through the endgame's load trigger) is the game's own.",
                delegate { return EndgameLoader.PatchStream(_harmony, _log, true); }, delegate { EndgameLoader.UnpatchStream(_harmony, true); });
            _fixes[_fixes.Count - 1].PracticeOnly = true;
            _fixes[_fixes.Count - 1].LoadTime = true;
            Add(config, "SkipEndgameAnimSweepAtLoad", "Loads: skip the endgame-animation clean-up",
                "Every save load, the game starts unloading three endgame animations and, in the same frame, walks every loaded asset " +
                "to free unused ones (~1 s, one frame of 0.5-0.8 s) - before the animations are actually unloaded, so that walk frees " +
                "nothing (measured: the same number of objects after the load). Skip that one walk; the animations are unloaded as " +
                "before (saves ~0.4 s per load).",
                ApplyAnimSweep, RemoveAnimSweep);
            Add(config, "TerrainGrassCameraOff", "Grass: switch off the terrain's unused grass camera",
                "The terrain carries a second grass-bending camera that draws, every frame, into a picture nothing uses - the grass " +
                "bends from the game's own camera that follows you. Switch the unused one off (each camera costs every frame, " +
                "~0.25 ms here; more on a slower processor).",
                _cameras.ApplyGrass, _cameras.RemoveGrass);
            Add(config, "EndgameScreenOnDemand", "Endgame: draw the plane screen only when it is on screen",
                "While the endgame area is loaded, a camera draws a small scene for one screen in the control room every frame - a " +
                "screen that is off until the end-crash ending (the game meant to switch the camera by distance, but its switch " +
                "skips cameras). Draw it only in frames where that screen is being drawn (~0.35 ms a frame here while the endgame " +
                "is loaded).",
                _cameras.ApplyScreen, _cameras.RemoveScreen);
            // Off by default since T-0485 (author, 2026-11-23): out of bounds
            // through Cave 6 the game still says "in cave" with the surface
            // in view, so the ground vanished. The old key CaveSurfaceOff was
            // on by default; its saved true is dropped, not carried over (a
            // saved true cannot be told from the old default).
            Add(config, "CaveSurfaceHide", "Caves: don't draw the ground and distant trees above you",
                "Changes the picture: while you are in a cave (not the endgame), the game's camera stops drawing the surface's " +
                "ground and its distant-tree pictures, which it kept drawing under the rock where you cannot see them. The " +
                "difference: looking out of a cave mouth or up a sinkhole, and out of bounds after a cave clip, the ground and " +
                "distant trees outside are missing until you leave the cave. Picture only - nothing you can touch or that enemies " +
                "use changes. Back in the frame you leave. Saves ~0.25 ms a frame in caves here. Off = the game's own drawing.",
                _cameras.ApplyCaveSurface, _cameras.RemoveCaveSurface, false);
            ConfigEntry<bool> oldCaveSurface = config.Bind("Performance", "CaveSurfaceOff", false, "Replaced by Performance.CaveSurfaceHide.");
            if (oldCaveSurface.Value)
                _log.LogInfo("Performance: the old cave-surface switch (on by default before v0.24.402) is gone - the ground is drawn in caves again; 'Caves: don't draw the ground' is off.");
            config.Remove(oldCaveSurface.Definition);
            config.Save();
            _fixes[_fixes.Count - 1].Note = "Changes the picture: from inside a cave, the ground and distant trees outside the mouth " +
                                            "are not drawn. Saves ~0.25 ms a frame in caves.";
            Add(config, "ParticlesInMainCamera", "Particles: draw them in the main camera",
                "Visual only: the game draws flames, sheens, building ghosts, blood, rain and waterfalls with a second camera of its " +
                "own, a separate render every frame. Switch that camera off and let the main camera draw them. They may look a " +
                "little different (drawn before the sun's light-scatter effect). Saves ~0.3-0.4 ms a frame here. Off = the game's " +
                "own drawing.",
                _cameras.ApplyParticles, _cameras.RemoveParticles, true);
            _fixes[_fixes.Count - 1].Note = "Changes the picture a little: flames, rain and other particles are drawn by the main " +
                                            "camera, before the sun's light-scatter effect. Saves ~0.3-0.4 ms a frame.";
            // 15 was physics at 30 Hz: removed (author, 2026-10-02 - maks found
            // it changes the game's physics noticeably). ClearPhysics30 undoes
            // it once for anyone who had it on.
            ClearPhysics30(config);

            // Only with the practice file (T-0816): Quick loads need it, and in a run it
            // may give enemies their new paths sooner than the game does. The Release
            // build has no key for it, so an old config cannot switch it on in a run.
#if DEV
            ConfigFile navConfig = config;
#else
            ConfigFile navConfig = null;
            DropKey(config, "NavRemovalOwnArea");
#endif
            Add(navConfig, "NavRemovalOwnArea", "Buildings removed: recalculate enemy paths only where they stood",
                "When a building (or the plane wreck) goes, the game recalculates enemy paths over the area it stood on - but it never " +
                "forgets earlier removals, so each one covers every place anything was removed since the game started, up to most " +
                "of the map (16 s of background work measured, during which enemies cannot find new paths and the next load waits). " +
                "Forget the earlier areas once their own recalculation is queued; each removal then covers its own place. " +
                "Removals at the same moment far apart (a Quick load deleting buildings across the map) are recalculated place by " +
                "place, not as one box over everything between them.",
                ApplyNavRemoval, RemoveNavRemoval);
            _fixes[_fixes.Count - 1].PracticeOnly = true;
            Add(config, "SunPostProcessKeepMaterial", "Endgame: stop the sun post-process making a material every frame",
                "While you are in the endgame area, two of the game's scripts switch the sun's post-process off and on again every " +
                "frame, and each switch-on makes a new material that is only freed when a load takes you out of the area - one a " +
                "frame, over a million after an hour of restarting a spot in the lab. Keep the material it already has.",
                ApplySunshineBlit, RemoveSunshineBlit);
            Add(config, "RestoreKeepLastRead", "Savestates: keep the last state read for the next restore",
                "Restarting the same spot or savestate read the state file, unpacked it and read the level inside it again every " +
                "time. Keep the last one read and use it while the file is unchanged (any capture over it reads it anew) - ~7 MB " +
                "less garbage a restore, so fewer collection pauses.",
                delegate { RestoreKeepLastRead = true; return ""; }, delegate { RestoreKeepLastRead = false; });
            Add(config, "RestoreRemoveWreckCutters", "Savestates: remove the old plane wreck's path blocker with it",
                "An in-place restore brings back a new plane wreck and removes the old one, but the old one's invisible blocker for " +
                "enemy paths stayed behind - one more on the same spot after every restore. Remove it with its wreck; the live wreck " +
                "keeps its own, so enemy paths are as after a load.",
                delegate { RestoreRemoveWreckCutters = true; return ""; }, delegate { RestoreRemoveWreckCutters = false; });
            Add(config, "RestoreSkipStreamingSweep", "Savestates: skip the asset clean-up a restore sets off",
                "A savestate restore unloads the nearby world detail and scenes for a moment and loads them straight back; the " +
                "unload made the game walk every loaded asset to free unused ones - the restore's longest frame (~0.3-0.5 s) - " +
                "freeing memory the scenes take back a moment later. Skip that walk for the restore's own unload; the game's " +
                "clean-ups on entering a cave are unchanged.",
                ApplyStreamingSweep, RemoveStreamingSweep);
            Add(config, "RestoreLessLateWork", "Savestates: finish a restore at once",
                "After a savestate restore the tool went on for seconds: it searched the whole world again and again and set the " +
                "cannibals up twice, each a small stutter while you already play. Do it once, as part of the restore itself.",
                delegate { RestoreLessLateWork = true; return ""; }, delegate { RestoreLessLateWork = false; });
            Add(config, "RestoreMapAtOnce", "Savestates: draw the held map at once",
                "After a savestate restore the game faded the map you carry back in cell by cell, making megabytes of garbage a " +
                "frame for a second; clearing it up froze the game twice for ~0.18 s just as you set off. Draw the finished map " +
                "in one go.",
                delegate { return CaveMapRedraw.Apply(_harmony, _log); }, delegate { CaveMapRedraw.Remove(_harmony); });
            Add(config, "CaveMapFadeNoGarbage", "Caves: fade the held map in without garbage",
                "Entering or leaving a cave, the game redraws the map you carry and copies the whole drawing twice per cell per " +
                "frame for a second, only to count its points; clearing that up froze the game up to four times for ~0.1 s. " +
                "Count the points without the copies; the map looks and fades the same.",
                delegate { return CaveMapFade.Apply(_harmony); }, delegate { CaveMapFade.Remove(_harmony); });
            Add(config, "CheckpointCaptureLean", "Checkpoint states: capture without the save's memory clean-up",
                "Capture at checkpoints took each state through the game's save text, which first walks every loaded asset to " +
                "free unused ones (a ~0.35 s frame) and runs two or three full garbage collections (~0.08 s each), and its " +
                "unload of the nearby world detail set off one more asset walk a moment later - all mid-run. Take the same level " +
                "data without them (the game's own bytes; the text is built on a worker thread).",
                delegate { CheckpointCaptureLean = true; return ""; }, delegate { CheckpointCaptureLean = false; });
            Add(config, "CheckpointCaptureSpread", "Checkpoint states: note the capture's extras over several frames",
                "Before the level is saved, a capture notes what the save leaves out (pickups on the ground, held items, doors, " +
                "elevators, cut bushes, enemies...) - each a search of the whole scene, ~0.14 s in one frame. For a checkpoint " +
                "state mid-run, spread them over the frames before it (a few ms each); the state is then a few frames after the " +
                "checkpoint, not on it (the resumed clock counts them).",
                delegate { CheckpointCaptureSpread = true; return ""; }, delegate { CheckpointCaptureSpread = false; }, true);
            Add(config, "RestoreSkipSameWreckNav", "Savestates: no enemy-path recalculation for the re-created plane wreck",
                "A savestate restore brings back a new plane wreck where the old one stands, and the game recalculated enemy " +
                "paths around it twice - for the new wreck and for the old one going - each a ~0.2 s frame and ~8 MB of garbage, " +
                "with the same result as before (the same wreck at the same place). Skip both while a wreck at the same place " +
                "keeps its path blocker; a wreck anywhere else, or the first one after a load, is recalculated as the game does.",
                delegate { return WreckNav.Apply(_harmony, _log); }, WreckNav.Remove);
            Add(config, "OceanReuseConditionKey", "Ocean: reuse the wave spectrum's key",
                "Every second frame the ocean makes a new key object for its wave spectrum only to compare it with the one it has. " +
                "While the wind, wave age and spectrum are unchanged, hand back the key it already made (~4 KB/s of garbage).",
                delegate { return GarbagePatches.ApplyOcean(_harmony); }, delegate { GarbagePatches.RemoveOcean(_harmony); });
            Add(config, "CaveSpawnSortNoClosure", "Caves: sort the enemy spawns without making objects",
                "In caves the game sorts its enemy spawn points by distance to you many times a second, making two small objects " +
                "each time. Do the same sort with one kept comparison (the same order; ~7 KB/s of garbage in caves).",
                delegate { return GarbagePatches.ApplyCaveSort(_harmony); }, delegate { GarbagePatches.RemoveCaveSort(_harmony); });
            Add(config, "TerrainTextureCache", "Terrain: remember the ground texture under each spot",
                "Every physics step the game reads the terrain's texture weights under you (a new array each time) to pick the " +
                "footstep and ground surface. Keep the answer for each 6.8 m cell of the terrain (~4 KB/s of garbage).",
                delegate { return GarbagePatches.ApplyTerrain(_harmony); }, delegate { GarbagePatches.RemoveTerrain(_harmony); });
            Add(config, "FishSpawnNoIdleCoroutine", "Fish: skip the spawn check's idle coroutine",
                "Each fish pond checks every 4 s how far you are and, when nothing changes, ends. The game starts a coroutine for " +
                "that check; do the check directly and start the coroutine only when fish spawn or go (~3 KB/s of garbage; single " +
                "player only).",
                delegate { return GarbagePatches.ApplyFish(_harmony); }, delegate { GarbagePatches.RemoveFish(_harmony); });

            // 28 (T-0793): practice file only, no key (T-2210). Not in runs: every load would
            // be ~4 s shorter, and the streamed scenes get 0.5 s of real time instead of 5
            // before the hand-over. The parity sampler judged no field different, at n 3 only.
            DropKey(config, "SaveLoadWaitAtFullSpeed");
            Add(null, "SaveLoadWaitAtFullSpeed", "Loads: run the half-second wait at normal speed",
                "Every save load of a Standard game waits 0.5 s of game time at a tenth of normal speed - 5 s of real time in which " +
                "only the world's streamed detail keeps arriving. Run that wait at normal speed (the game sets it itself right after): " +
                "the same game time and physics steps, ~4 s less per Continue, death reload and Full load. Single player only.",
                delegate { return LoadWaitSpeed.Apply(_harmony, _log); }, delegate { LoadWaitSpeed.Remove(_harmony); });
            _fixes[_fixes.Count - 1].PracticeOnly = true;
            _fixes[_fixes.Count - 1].LoadTime = true;

#if DEV
            // 29 (T-0795): Dev build only, off, until the tester's A/B: the
            // 1.77 s Resources.LoadAsync of the menu's loader made at the
            // title while it idles, handed to the loader at Continue.
            Add(config, "TitlePrefabsWhileIdle", "Loads: prepare the title's prefab list while the title idles",
                "A load from the title screen freezes about 1.8 s while the game asks for its list of saved-object prefabs. Ask " +
                "for it once the title screen has sat 3 s with no input, before your first key or click there (the same freeze, at the title) and give the game that answer when " +
                "you load. Nothing changes in game.",
                delegate { return TitlePrefabs.Apply(_harmony, _log); }, delegate { TitlePrefabs.Remove(_harmony); }, false);
            _fixes[_fixes.Count - 1].Note = "Dev build, under test (T-0795): ~1.8 s off a load from the title.";

            // 32 (T-1712): Dev build only, off: it takes a freeze out of play,
            // so whether runs may have it is a question for the author.
            Add(config, "CaveEntrySkipSweep", "Caves: skip the asset clean-up on the way in",
                "About a second after you enter a cave the game walks every loaded asset to free the surface's (one frame of ~0.4 s). " +
                "Skip that walk; the ~45 MB go at the game's next clean-up.",
                ApplyCaveSweep, RemoveCaveSweep, false);
            _fixes[_fixes.Count - 1].Note = "Dev build, under test (T-1712): no ~0.4 s freeze after a cave's door.";
#endif

            for (int i = 0; i < _fixes.Count; i++)
                if (IsOn(i)) Set(_fixes[i], true);
        }

        private void Add(ConfigFile config, string key, string label, string description, Func<string> apply, Action remove)
        {
            Add(config, key, label, description + " Behaviour-preserving; off = the game's own code.", apply, remove, true);
        }

        private void Add(ConfigFile config, string key, string label, string description, Func<string> apply, Action remove, bool defaultOn)
        {
            Fix f = new Fix();
            f.Key = key;
            f.Label = " " + label;   // the toggle's text, built once
            f.Cfg = config != null ? config.Bind("Performance", key, defaultOn, description) : null;
            f.Apply = apply;
            f.Remove = remove;
            _fixes.Add(f);
        }

        /// A key nothing reads any more, taken out of the config file.
        private void DropKey(ConfigFile config, string key)
        {
            ConfigEntry<bool> old = config.Bind("Performance", key, false, "Not read any more.");
            if (old.Value) _log.LogInfo("Performance: the saved 'on' of '" + key + "' is dropped - the key is not read any more.");
            config.Remove(old.Definition);
            config.Save();
        }

        public int Count { get { return _fixes.Count; } }
        public string Label(int i) { return _fixes[i].Label; }
        public bool IsOn(int i)
        {
            Fix f = _fixes[i];
            return FixRule.On(f.Cfg == null || f.Cfg.Value, f.PracticeOnly, Core.PracticePack.Loaded, f.LoadTime, _gameLoads.Value);
        }

        /// The loads as an official run has them (T-2210; Settings, practice file only):
        /// the LoadTime fixes off, for a runner who practises with the game's own.
        public bool GameLoads
        {
            get { return _gameLoads.Value; }
            set
            {
                if (_gameLoads.Value == value) return;
                _gameLoads.Value = value;
                _log.LogInfo("Performance: load times as in official runs " + (value ? "on." : "off."));
                for (int i = 0; i < _fixes.Count; i++) if (_fixes[i].LoadTime) Set(_fixes[i], IsOn(i));
            }
        }

        /// False = no switch of its own (the Developer tab leaves it out).
        public bool HasSwitch(int i) { return _fixes[i].Cfg != null; }
        public string Status(int i) { return _fixes[i].Status; }
        public string Note(int i) { return _fixes[i].Note; }
        /// The GUI switch (and the bridge): on / off, saved, applied live.
        public void Toggle(int i)
        {
            Fix f = _fixes[i];
            if (f.Cfg == null) return;
            f.Cfg.Value = !f.Cfg.Value;
            Set(f, IsOn(i));
        }

        /// Dev (bridge): every live script with an OnGUI that still gets
        /// Unity's layout pass (useGUILayout on, enabled) - what is left
        /// of the per-frame GUILayoutGroup garbage.
        public string ListLayoutUsers()
        {
            Dictionary<string, int> found = new Dictionary<string, int>();
            UnityEngine.Object[] all = UnityEngine.Object.FindObjectsOfType(typeof(MonoBehaviour));
            for (int i = 0; i < all.Length; i++)
            {
                MonoBehaviour mb = all[i] as MonoBehaviour;
                if (mb == null || !mb.enabled || !mb.useGUILayout) continue;
                bool hasGui = false;
                for (Type t = mb.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                    if (t.GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                                    null, Type.EmptyTypes, null) != null) { hasGui = true; break; }
                if (!hasGui) continue;
                string key = mb.GetType().FullName + " on '" + mb.gameObject.name + "'";
                int n;
                found.TryGetValue(key, out n);
                found[key] = n + 1;
            }
            if (found.Count == 0) return "none";
            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, int> kv in found) parts.Add(kv.Key + (kv.Value > 1 ? " x" + kv.Value : ""));
            return string.Join("; ", parts.ToArray());
        }

        /// Once a frame (DebugViewModule).
        public void Tick(PlayerRef player, GameEvents events)
        {
            EndgameLoader.Tick(player, events);
            _cameras.Tick();
#if DEV
            TitlePrefabs.Tick();
#endif
            TickOwedSweep();
        }

        public void Shutdown()
        {
            for (int i = 0; i < _fixes.Count; i++) if (_fixes[i].Applied) Set(_fixes[i], false);
        }

        private void Set(Fix f, bool on)
        {
            if (on == f.Applied) return;
            try
            {
                if (on)
                {
                    string why = f.Apply();
                    f.Applied = why.Length == 0;
                    f.Status = f.Applied ? "on" : "not applied: " + why;
                    if (f.Applied && f.Key == "RestoreSkipStreamingSweep" && _sweepNote.Length > 0) f.Status = "on, " + _sweepNote;
                }
                else
                {
                    f.Remove();
                    f.Applied = false;
                    f.Status = "off";
                }
            }
            catch (Exception ex)
            {
                f.Applied = false;
                f.Status = "failed: " + (ex.InnerException ?? ex).Message;
            }
            _log.LogInfo("Performance patch '" + f.Key + "': " + f.Status + ".");
        }

        private static Type GameType(string name)
        {
            return GameBridge.FindGameType(name);
        }

        // ------------------------------------------------------------------
        // 15. Physics at 30 Hz - removed in v0.24.210. It switched on the
        // game's hidden "Low Quality Physics" (PlayerPreferences
        // .SetLowQualityPhysics), whose saved pref the game reads at startup
        // and whose widget is gone from the options menu: someone who had the
        // switch on and saved the options could be left at 30 Hz with no way
        // back. Once, for a config that had it on: set 60 Hz and clear the pref.
        private void ClearPhysics30(ConfigFile config)
        {
            try
            {
                ConfigEntry<bool> old = config.Bind("Performance", "Physics30Hz", false,
                    "Removed in v0.24.210 (it changed the game's physics). Left false; nothing reads it.");
                if (!old.Value) return;
                old.Value = false;
                Type t = GameType("PlayerPreferences");
                MethodInfo set = t == null ? null : t.GetMethod("SetLowQualityPhysics", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(bool) }, null);
                if (set != null) set.Invoke(null, new object[] { false });
                if (PlayerPrefs.GetInt("LowQualityPhysics", 0) != 0) PlayerPrefs.SetInt("LowQualityPhysics", 0);
                _log.LogInfo("Performance: the removed 30 Hz physics switch was on - physics back at 60 Hz (fixed step " +
                             Time.fixedDeltaTime.ToString("0.0000") + " s).");
            }
            catch (Exception ex) { _log.LogWarning("Performance: clearing the old 30 Hz physics switch failed: " + ex.Message); }
        }

        // ------------------------------------------------------------------
        // 2. Post-processing
        private const string PostType = "UnityEngine.PostProcessing.PostProcessingBehaviour";
        private MethodInfo _postEnable;

        private string ApplyPostProcessing()
        {
            Type t = GameType(PostType);
            if (t == null) return PostType + " not found";
            _postEnable = t.GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (_postEnable == null) return "OnEnable not found";
            _harmony.Patch(_postEnable, postfix: new HarmonyMethod(typeof(PerfPatches).GetMethod("PostEnablePostfix", BindingFlags.Static | BindingFlags.NonPublic)));
            SetLayout(t, false);
            return "";
        }

        private void RemovePostProcessing()
        {
            if (_postEnable != null) _harmony.Unpatch(_postEnable, HarmonyPatchType.Postfix, _harmony.Id);
            Type t = GameType(PostType);
            if (t != null) SetLayout(t, true);
        }

        private static void SetLayout(Type t, bool layout)
        {
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(t);
            for (int i = 0; i < all.Length; i++)
            {
                MonoBehaviour mb = all[i] as MonoBehaviour;
                if (mb != null) mb.useGUILayout = layout;
            }
        }

        private static void PostEnablePostfix(MonoBehaviour __instance)
        {
            try { if (__instance != null) __instance.useGUILayout = false; }
            catch (Exception) { }
        }

        // ------------------------------------------------------------------
        // 5. Asset unloads
        private MethodInfo _unloadMethod;
        private static PerfPatches _self;
        private static AsyncOperation _unloadRunning;

        private string ApplyUnloads()
        {
            Type t = GameType("TheForest.Utils.ResourcesHelper");
            if (t == null) return "ResourcesHelper not found";
            _unloadMethod = t.GetMethod("UnloadUnusedAssets", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (_unloadMethod == null || _unloadMethod.ReturnType != typeof(AsyncOperation)) return "UnloadUnusedAssets not found";
            _self = this;
            _harmony.Patch(_unloadMethod,
                new HarmonyMethod(typeof(PerfPatches).GetMethod("UnloadPrefix", BindingFlags.Static | BindingFlags.NonPublic)),
                new HarmonyMethod(typeof(PerfPatches).GetMethod("UnloadPostfix", BindingFlags.Static | BindingFlags.NonPublic)));
            // One walk for the two: without these it still merges what overlaps.
            Type scene = GameType("TheForest.Utils.Scene");
            const BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            _greebles = scene != null ? scene.GetField("GreebleZonesManager", stat) : null;
            _loaders = scene != null ? scene.GetField("SceneLoaders", stat) : null;
            string missing = PatchSweeps();
            if (missing.Length == 0 && (_greebles == null || _loaders == null)) missing = "Scene.GreebleZonesManager / SceneLoaders";
            _oneSweep = missing.Length == 0;
            if (!_oneSweep) _log.LogWarning("Performance: " + missing + " not found - two asset clean-ups in a row are merged only while they overlap.");
            return "";
        }

        private void RemoveUnloads()
        {
            if (_unloadMethod != null) _harmony.Unpatch(_unloadMethod, HarmonyPatchType.All, _harmony.Id);
            if (Turn.Due(false)) Resources.UnloadUnusedAssets();
            _oneSweep = false;
            UnpatchSweeps();
        }

        private static bool _oneSweep;
        private static FieldInfo _greebles, _loaders;   // Scene.GreebleZonesManager, Scene.SceneLoaders (IL)
        private static readonly ForestOverlay.Data.SweepTurn Turn = new ForestOverlay.Data.SweepTurn();

        // Whether a loader other than this one has its clean-up queued.
        private static bool SweepQueued(object but)
        {
            if (Queued(_greebles.GetValue(null), but)) return true;
            Array loaders = _loaders.GetValue(null) as Array;
            if (loaders != null)
                for (int i = 0; i < loaders.Length; i++) if (Queued(loaders.GetValue(i), but)) return true;
            return false;
        }

        private static bool Queued(object loader, object but)
        {
            MonoBehaviour mb = loader as MonoBehaviour;
            return mb != null && !ReferenceEquals(mb, but) && mb.IsInvoking("DelayedCleanUp");
        }

        private void TickOwedSweep()
        {
            if (!Turn.Owed) return;
            bool queued = false;
            try { queued = SweepQueued(null); }
            catch (Exception) { }
            if (!Turn.Due(queued)) return;
            _unloadRunning = Resources.UnloadUnusedAssets();
            _log.LogInfo("Performance: the asset clean-up left for a later one runs now - the later one did not come.");
        }

        private static bool UnloadPrefix(ref AsyncOperation __result)
        {
            try
            {
                if (_unloadRunning == null || _unloadRunning.isDone) return true;
                __result = _unloadRunning;
                if (_self != null) _self._log.LogInfo("Performance: asset clean-up merged into the one running.");
                return false;
            }
            catch (Exception) { return true; }
        }

        private static void UnloadPostfix(AsyncOperation __result)
        {
            if (__result == null) return;
            Turn.Swept();
            _unloadRunning = __result;
        }

        // ------------------------------------------------------------------
        // 19. The restore's own asset sweep (T-0279, T-0504)
        private readonly List<MethodInfo> _sweepMethods = new List<MethodInfo>();

        private string _sweepNote = "", _sweepMissing = "";
#pragma warning disable 0649   // set in the Dev build only
        private static bool _caveSweepOff;   // 32 is on
#pragma warning restore 0649

        private string ApplyStreamingSweep()
        {
            _sweepNote = "";
            RestoreSkipStreamingSweep = true;
            string missing = PatchSweeps();
            // The cancel path in the restore still works without the prefixes,
            // so the fix stays on (and removable); say what is not covered.
            if (missing.Length > 0)
                _log.LogWarning("Performance: " + missing + " not found - a scene load still in flight at a restore is not covered by 'RestoreSkipStreamingSweep' (game updated?).");
            if (missing.Length > 0) _sweepNote = missing + " missing: a load in flight at a restore is not covered";
            return "";
        }

        private void RemoveStreamingSweep()
        {
            RestoreSkipStreamingSweep = false;
            SweepWindow.Close();
            UnpatchSweeps();
        }

        // Both loaders' DelayedCleanUp, for 5, 19 and 32; what was not found.
        private string PatchSweeps()
        {
            if (_sweepMethods.Count > 0) return _sweepMissing;
            _sweepMissing = "";
            string[] types = { "GreebleZonesManager", "TheForest.World.SceneUnloadInCave" };
            for (int i = 0; i < types.Length; i++)
            {
                Type t = GameType(types[i]);
                MethodInfo m = t == null ? null : t.GetMethod("DelayedCleanUp", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (m == null) { _sweepMissing += (_sweepMissing.Length > 0 ? ", " : "") + types[i] + ".DelayedCleanUp"; continue; }
                _harmony.Patch(m, new HarmonyMethod(typeof(PerfPatches).GetMethod("SweepPrefix", BindingFlags.Static | BindingFlags.NonPublic)));
                _sweepMethods.Add(m);
            }
            return _sweepMissing;
        }

        // Once none needs them.
        private void UnpatchSweeps()
        {
            if (RestoreSkipStreamingSweep || _caveSweepOff || _oneSweep) return;
            for (int i = 0; i < _sweepMethods.Count; i++) _harmony.Unpatch(_sweepMethods[i], HarmonyPatchType.Prefix, _harmony.Id);
            _sweepMethods.Clear();
        }

        private static bool SweepPrefix(MonoBehaviour __instance)
        {
            try
            {
                if (SweepWindow.Blocks(__instance.GetInstanceID(), Time.realtimeSinceStartup)) return false;
#if DEV
                if (ForestOverlay.Data.SweepWindow.SkipsEntry(_caveSweepOff, _caveSweepOff && _sweepInCaves()))
                {
                    _sweepLog.LogInfo("Performance: skipped a cave entry's asset clean-up (" + (++CaveSweepsSkipped) + " this session).");
                    return false;
                }
#endif
                if (_oneSweep && Turn.Waits(SweepQueued(__instance)))
                {
                    if (_self != null) _self._log.LogInfo("Performance: asset clean-up left to the one queued after it.");
                    return false;
                }
                return true;
            }
            catch (Exception) { return true; }
        }

#if DEV
        // 32. A cave entry's asset sweep (T-1712)
        private static Func<bool> _sweepInCaves;
        private static ManualLogSource _sweepLog;
        public static int CaveSweepsSkipped { get; private set; }

        private string ApplyCaveSweep()
        {
            PropertyInfo p = null;
            Type lp = GameType("TheForest.Utils.LocalPlayer");
            if (lp != null) p = lp.GetProperty("IsInCaves", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo get = p != null ? p.GetGetMethod(true) : null;
            if (get == null || get.ReturnType != typeof(bool)) return "LocalPlayer.IsInCaves not found";
            _sweepInCaves = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), get);
            _sweepLog = _log;
            string missing = PatchSweeps();
            if (missing.Length > 0) { UnpatchSweeps(); return missing + " not found"; }
            _caveSweepOff = true;
            return "";
        }

        private void RemoveCaveSweep()
        {
            _caveSweepOff = false;
            UnpatchSweeps();
        }
#endif

        // ------------------------------------------------------------------
        // 10. The endgame-animation sweep at load
        private MethodInfo _animUnload;
        private static int _animSweepFound;
        public static int AnimSweepsSkipped { get; private set; }

        private string ApplyAnimSweep()
        {
            Type t = GameType("animClipMemoryManager");
            if (t == null) return "animClipMemoryManager not found";
            _animUnload = t.GetMethod("UnloadEndGameAnimation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (_animUnload == null) return "UnloadEndGameAnimation not found";
            _self = this;
            _animSweepFound = 0;
            _harmony.Patch(_animUnload,
                postfix: new HarmonyMethod(typeof(PerfPatches).GetMethod("AnimSweepPostfix", BindingFlags.Static | BindingFlags.NonPublic)),
                transpiler: new HarmonyMethod(typeof(PerfPatches).GetMethod("AnimSweepTranspiler", BindingFlags.Static | BindingFlags.NonPublic)));
            if (_animSweepFound == 1) return "";
            // Not the code this was written for: the game's own code back.
            _harmony.Unpatch(_animUnload, HarmonyPatchType.All, _harmony.Id);
            return "expected one clean-up call, found " + _animSweepFound + " (game updated?)";
        }

        private void RemoveAnimSweep()
        {
            if (_animUnload != null) _harmony.Unpatch(_animUnload, HarmonyPatchType.All, _harmony.Id);
        }

        /// `call ResourcesHelper.UnloadUnusedAssets; pop` -> two nops
        /// (labels stay on the instructions).
        private static IEnumerable<CodeInstruction> AnimSweepTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            int found = 0;
            for (int i = 0; i + 1 < list.Count; i++)
            {
                MethodInfo m = list[i].operand as MethodInfo;
                if (list[i].opcode != OpCodes.Call || m == null || m.Name != "UnloadUnusedAssets" ||
                    m.DeclaringType == null || m.DeclaringType.Name != "ResourcesHelper") continue;
                if (list[i + 1].opcode != OpCodes.Pop) continue;
                list[i].opcode = OpCodes.Nop;
                list[i].operand = null;
                list[i + 1].opcode = OpCodes.Nop;
                found++;
            }
            _animSweepFound = found;
            return list;
        }

        private static void AnimSweepPostfix()
        {
            AnimSweepsSkipped++;
            if (_self != null)
                _self._log.LogInfo("Performance: skipped the endgame-animation asset clean-up at load (" + AnimSweepsSkipped + " this session).");
        }

        // ------------------------------------------------------------------
        // 6. VR switcher (same as 2)
        // --- NavRemovalOwnArea -------------------------------------------
        // sceneTracker.startDummyNavRemove (from setupNavRemoveRoot.OnDestroy)
        // adds the removed thing's bounds to dummyNavBounds, waits 7 s and
        // queues one graph update over ALL of dummyNavBounds - and clears
        // only dummyNavStructures, never the bounds (IL). Every removal
        // re-covers every earlier one: a Quick load's wreck removal took a
        // 988 x 930 m update, 16.2 s (v0.24.142 PathfindingWatch lines).
        // A prefix clears the list when no batch is pending: a batch keeps
        // merging what goes within its 7 s, as the game meant, and areas
        // already recalculated are not recalculated again (same navmesh).
        //
        // v0.24.177: the batch itself is one box too (Encapsulate), however
        // far apart its removals are. A Quick load from another save deletes
        // buildings across the map within the 7 s: one update of 1536 x
        // 1406 m (Tom's logs, v0.24.173 - queued shortly before both of his
        // sessions that ended in a native crash; 16-60 s of background work
        // on a slower PC). The prefix now runs the batch with the game's own
        // steps (wait 7 s, the dummyRootNavRemove prefab, doRootNavRemove -
        // navRemoveRoot.startRemove queues the update) but gathers by place:
        // a removal joins a waiting batch only while it stays within
        // NavBatchSpan, else it starts its own. Same areas recalculated,
        // none of the land between them.
        private MethodInfo _dummyNavRemove;
        private static FieldInfo _dummyNavBounds;     // List<Bounds>
        private static FieldInfo _doingDummyNav;      // bool
        private static FieldInfo _astarActive;        // static AstarPath.active
        private const float NavBatchSpan = 150f;      // m, x / z
        private const float NavBatchWait = 7f;        // s, the game's

        private sealed class NavBatch
        {
            public Bounds Area;
            public Vector3 Pos;
            public int Tracker;               // the sceneTracker whose coroutine it is
            public float Since;               // game time, as its wait
            public readonly List<int> Roots = new List<int>();
        }

        private static readonly List<NavBatch> _navBatches = new List<NavBatch>();
        private static int _navWaveBatches;           // batches since none was waiting
        private static int _navWaveRemovals;
        private static Bounds _navWaveArea;           // what the game would have made one box of

        private string ApplyNavRemoval()
        {
            Type t = GameType("sceneTracker");
            if (t == null) return "sceneTracker not found";
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            _dummyNavRemove = t.GetMethod("startDummyNavRemove", inst);
            _dummyNavBounds = t.GetField("dummyNavBounds", inst);
            _doingDummyNav = t.GetField("doingDummyNavUpdate", inst);
            if (_dummyNavRemove == null || _dummyNavBounds == null || _doingDummyNav == null) return "startDummyNavRemove / its fields not found";
            Type astar = GameType("AstarPath");
            _astarActive = astar != null ? astar.GetField("active", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) : null;
            if (_astarActive == null) return "AstarPath.active not found";
            ParameterInfo[] ps = _dummyNavRemove.GetParameters();
            if (ps.Length != 3 || ps[0].ParameterType != typeof(GameObject) || ps[1].ParameterType != typeof(Vector3) ||
                ps[2].ParameterType != typeof(Bounds) || _dummyNavRemove.ReturnType != typeof(IEnumerator))
                return "startDummyNavRemove is not (GameObject, Vector3, Bounds) -> IEnumerator";
            _self = this;
            _harmony.Patch(_dummyNavRemove, prefix: new HarmonyMethod(typeof(PerfPatches).GetMethod("DummyNavRemovePrefix", BindingFlags.Static | BindingFlags.NonPublic)));
            return "";
        }

        private void RemoveNavRemoval()
        {
            if (_dummyNavRemove != null) _harmony.Unpatch(_dummyNavRemove, HarmonyPatchType.Prefix, _harmony.Id);
        }

        private static bool DummyNavRemovePrefix(object __instance, GameObject __0, Vector3 __1, Bounds __2, ref IEnumerator __result)
        {
            try
            {
                // A re-created wreck's old one (WreckNav, fix 20): no update.
                if (WreckNav.SkipsRemoval(__0) != null) { __result = Nothing(); return false; }
                // The game's own batch from before the switch went on: join it.
                if ((bool)_doingDummyNav.GetValue(__instance)) return true;
                System.Collections.IList list = _dummyNavBounds.GetValue(__instance) as System.Collections.IList;
                if (list != null && list.Count > 0)
                {
                    int n = list.Count;
                    list.Clear();
                    if (_self != null) _self._log.LogInfo("Performance: building removal - " + n + " earlier removal area(s) dropped from the game's list " +
                                 "(already recalculated); this one covers its own place.");
                }
                int id = __0 != null ? __0.GetInstanceID() : 0;
                // A load ends the old world's coroutine: its batch never runs, so nothing may join it.
                UnityEngine.Object owner = __instance as UnityEngine.Object;
                int tracker = owner != null ? owner.GetInstanceID() : 0;
                for (int i = _navBatches.Count - 1; i >= 0; i--)
                    if (!NavBatchRule.Waiting(_navBatches[i].Tracker, tracker, Time.time - _navBatches[i].Since, NavBatchWait)) _navBatches.RemoveAt(i);
                NavBatch join = null;
                for (int i = 0; i < _navBatches.Count; i++)
                {
                    NavBatch nb = _navBatches[i];
                    if (id != 0 && nb.Roots.Contains(id)) { __result = Nothing(); return false; }   // the game's "already listed"
                    if (join == null && WithinSpan(nb.Area, __2)) join = nb;
                }
                if (_navBatches.Count == 0) { _navWaveBatches = 0; _navWaveRemovals = 0; _navWaveArea = __2; }
                else _navWaveArea.Encapsulate(__2);
                _navWaveRemovals++;
                if (join != null)
                {
                    join.Area.Encapsulate(__2);
                    if (id != 0) join.Roots.Add(id);
                    __result = Nothing();
                    return false;
                }
                NavBatch batch = new NavBatch { Area = __2, Pos = __1, Tracker = tracker, Since = Time.time };
                if (id != 0) batch.Roots.Add(id);
                _navBatches.Add(batch);
                _navWaveBatches++;
                __result = RunNavBatch(batch);
                return false;
            }
            catch (Exception)
            {
                return true;   // the game's own batch
            }
        }

        private static bool WithinSpan(Bounds area, Bounds add)
        {
            area.Encapsulate(add);
            return area.size.x <= NavBatchSpan && area.size.z <= NavBatchSpan;
        }

        private static IEnumerator Nothing()
        {
            yield break;
        }

        /// The game's batch for one place: wait, then its own dummy object
        /// queues the update (navRemoveRoot.startRemove).
        private static IEnumerator RunNavBatch(NavBatch batch)
        {
            yield return new WaitForSeconds(NavBatchWait);
            _navBatches.Remove(batch);
            UnityEngine.Object astar = _astarActive.GetValue(null) as UnityEngine.Object;
            GameObject prefab = astar != null ? Resources.Load("dummyRootNavRemove") as GameObject : null;
            if (prefab != null)
            {
                GameObject nav = (GameObject)UnityEngine.Object.Instantiate(prefab, batch.Pos, Quaternion.identity);
                nav.SendMessage("doRootNavRemove", batch.Area);
            }
            if (_navBatches.Count == 0 && _navWaveBatches > 1 && _self != null)
                _self._log.LogInfo("Performance: building removals - " + _navWaveRemovals + " at once recalculated in " + _navWaveBatches +
                                   " places instead of one area of " + _navWaveArea.size.x.ToString("0") + " x " +
                                   _navWaveArea.size.z.ToString("0") + " m.");
        }

        private const string VrType = "VRSwitcher";
        private MethodInfo _vrEnable;

        private string ApplyVrSwitcher()
        {
            Type t = GameType(VrType);
            if (t == null) return VrType + " not found";
            if (UsesLayout(t)) return "its OnGUI uses GUILayout / GUI.Window";
            _vrEnable = t.GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) ??
                        t.GetMethod("Awake", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null) ??
                        t.GetMethod("Start", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (_vrEnable != null)
                _harmony.Patch(_vrEnable, postfix: new HarmonyMethod(typeof(PerfPatches).GetMethod("PostEnablePostfix", BindingFlags.Static | BindingFlags.NonPublic)));
            SetLayout(t, false);
            return "";
        }

        private void RemoveVrSwitcher()
        {
            if (_vrEnable != null) _harmony.Unpatch(_vrEnable, HarmonyPatchType.Postfix, _harmony.Id);
            Type t = GameType(VrType);
            if (t != null) SetLayout(t, true);
        }

        // A guard for the layout switches: an OnGUI that calls GUILayout or
        // GUI.Window needs the pass. Reads the IL's call targets.
        private static bool UsesLayout(Type t)
        {
            MethodInfo gui = t.GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (gui == null) return false;
            MethodBody body = gui.GetMethodBody();
            if (body == null) return true;
            byte[] il = body.GetILAsByteArray();
            for (int i = 0; i + 4 < il.Length; i++)
            {
                if (il[i] != 0x28 && il[i] != 0x6F) continue;   // call / callvirt
                int token = BitConverter.ToInt32(il, i + 1);
                MethodBase m;
                try { m = gui.Module.ResolveMethod(token); }
                catch (Exception) { continue; }
                if (m == null || m.DeclaringType == null) continue;
                if (m.DeclaringType.Name == "GUILayout" || m.DeclaringType.Name == "GUILayoutUtility" ||
                    (m.DeclaringType == typeof(GUI) && (m.Name == "Window" || m.Name == "ModalWindow"))) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------
        // 3. Ocean
        private const string GridType = "Ceto.ProjectedGrid";
        private FieldInfo _grids;
        private MethodInfo _gridEnable;
        private static object _comparer;          // IEqualityComparer<MESH_RESOLUTION>
        private static FieldInfo _gridsStatic;

        private string ApplyOcean()
        {
            Type t = GameType(GridType);
            if (t == null) return GridType + " not found";
            _grids = t.GetField("m_grids", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (_grids == null || !_grids.FieldType.IsGenericType) return "m_grids not found";
            Type[] args = _grids.FieldType.GetGenericArguments();
            if (args.Length != 2 || !args[0].IsEnum || Enum.GetUnderlyingType(args[0]) != typeof(int)) return "m_grids is not keyed by an int enum";
            _comparer = Activator.CreateInstance(typeof(IntEnumComparer<>).MakeGenericType(args[0]));
            _gridsStatic = _grids;
            _gridEnable = t.GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (_gridEnable == null) return "OnEnable not found";
            _harmony.Patch(_gridEnable, new HarmonyMethod(typeof(PerfPatches).GetMethod("GridEnablePrefix", BindingFlags.Static | BindingFlags.NonPublic)));
            SwapAll(t, _comparer);
            return "";
        }

        private void RemoveOcean()
        {
            if (_gridEnable != null) _harmony.Unpatch(_gridEnable, HarmonyPatchType.Prefix, _harmony.Id);
            Type t = GameType(GridType);
            if (t != null && _grids != null) SwapAll(t, null);
        }

        private void SwapAll(Type t, object comparer)
        {
            UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(t);
            for (int i = 0; i < all.Length; i++) Swap(all[i], comparer);
        }

        // Replaces the table with a copy under the given comparer (null =
        // the default). Contents and their order are kept.
        private static void Swap(object grid, object comparer)
        {
            IDictionary old = _gridsStatic.GetValue(grid) as IDictionary;
            if (old == null) return;
            PropertyInfo cmp = old.GetType().GetProperty("Comparer");
            object current = cmp != null ? cmp.GetValue(old, null) : null;
            if (comparer != null ? ReferenceEquals(current, comparer) : !(current is IIntEnumComparer)) return;
            Type dictType = old.GetType();
            object copy = comparer != null
                ? Activator.CreateInstance(dictType, new object[] { comparer })
                : Activator.CreateInstance(dictType);
            IDictionary dst = (IDictionary)copy;
            foreach (DictionaryEntry e in old) dst.Add(e.Key, e.Value);
            _gridsStatic.SetValue(grid, copy);
        }

        private static void GridEnablePrefix(object __instance)
        {
            try { if (_comparer != null) Swap(__instance, _comparer); }
            catch (Exception) { }
        }

        // ------------------------------------------------------------------
        // 4. Atmosphere
        private const string AtmosType = "TheForestAtmosphere";
        private MethodInfo _atmosUpdate;
        private static int _atmosReplaced;
        public static readonly Vector3[] CornersA = new Vector3[4];
        public static readonly Vector3[] CornersB = new Vector3[4];

        private string ApplyAtmosphere()
        {
            Type t = GameType(AtmosType);
            if (t == null) return AtmosType + " not found";
            _atmosUpdate = t.GetMethod("UpdateShaderParameters", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (_atmosUpdate == null) return "UpdateShaderParameters not found";
            _atmosReplaced = 0;
            _harmony.Patch(_atmosUpdate, transpiler: new HarmonyMethod(typeof(PerfPatches).GetMethod("AtmosTranspiler", BindingFlags.Static | BindingFlags.NonPublic)));
            if (_atmosReplaced == 2) return "";
            // Not the code this was written for: the game's own code back.
            _harmony.Unpatch(_atmosUpdate, HarmonyPatchType.Transpiler, _harmony.Id);
            return "expected 2 new Vector3[4], found " + _atmosReplaced + " (game updated?)";
        }

        private void RemoveAtmosphere()
        {
            if (_atmosUpdate != null) _harmony.Unpatch(_atmosUpdate, HarmonyPatchType.Transpiler, _harmony.Id);
        }

        // `ldc.i4.4; newarr Vector3` -> `ldsfld CornersA` (then CornersB).
        private static IEnumerable<CodeInstruction> AtmosTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            FieldInfo[] kept = { typeof(PerfPatches).GetField("CornersA"), typeof(PerfPatches).GetField("CornersB") };
            int found = 0;
            for (int i = 0; i + 1 < list.Count; i++)
            {
                if (list[i].opcode != OpCodes.Ldc_I4_4 || list[i + 1].opcode != OpCodes.Newarr) continue;
                if (!ReferenceEquals(list[i + 1].operand, typeof(Vector3))) continue;
                if (found < kept.Length)
                {
                    // Keep the first instruction's labels on the load.
                    list[i].opcode = OpCodes.Ldsfld;
                    list[i].operand = kept[found];
                    list[i + 1].opcode = OpCodes.Nop;
                    list[i + 1].operand = null;
                }
                found++;
            }
            _atmosReplaced = found;
            return list;
        }

        // ------------------------------------------------------------------
        // 16. The sun post-process material (T-0149, bridge 2026-10-08).
        // In the endgame the `Sunshine` object (under TimeAndWeather) is
        // inactive, so its OnDisable destroyed PostScatterMaterial and
        // Sunshine.RequiresPostprocessing is false. Every frame
        // SunshineCamera.Update then switches the camera's
        // SunshinePostprocess off and ImageEffectOptimizer.Update switches
        // it on again; its OnEnable makes `blitMaterial = new
        // Material(Shader.Find("Hidden/Post FX/Blit"))` and OnDisable never
        // destroys it - one Material a frame, freed only by the next
        // Resources.UnloadUnusedAssets (leaving the area, a load). In-place
        // restarts in the lab never run one: 1.47M Materials in the
        // author's session. The prefix keeps the live material instead:
        // the same shader, and nothing ever writes a property on it (IL:
        // only the command buffer's Blit reads it), so the picture is the
        // same; MainTexID was set by the first OnEnable.
        private MethodInfo _sunshineEnable;

        /// Bridge: how many switch-ons kept the material this session.
        public static int SunshineBlitKept;

        private string ApplySunshineBlit()
        {
            Type t = GameType("SunshinePostprocess");
            if (t == null) return "SunshinePostprocess not found";
            const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            _sunshineEnable = t.GetMethod("OnEnable", inst, null, Type.EmptyTypes, null);
            if (_sunshineEnable == null) return "OnEnable not found";
            FieldInfo mat = t.GetField("blitMaterial", inst);
            if (mat == null || mat.FieldType != typeof(Material)) return "blitMaterial not found";
            _self = this;
            _harmony.Patch(_sunshineEnable, prefix: new HarmonyMethod(typeof(PerfPatches).GetMethod("SunshineEnablePrefix", BindingFlags.Static | BindingFlags.NonPublic)));
            return "";
        }

        private void RemoveSunshineBlit()
        {
            if (_sunshineEnable != null) _harmony.Unpatch(_sunshineEnable, HarmonyPatchType.Prefix, _harmony.Id);
        }

        private static bool SunshineEnablePrefix(Material ___blitMaterial)
        {
            try
            {
                if (___blitMaterial == null) return true;   // the first switch-on, or it was destroyed: the game's own
                SunshineBlitKept++;
                if (SunshineBlitKept == 1 && _self != null)
                    _self._log.LogInfo("Performance: the sun post-process was switched on again - kept its material instead of " +
                                       "making a new one (the game does this every frame in the endgame).");
                return false;
            }
            catch (Exception) { return true; }
        }
    }

    /// Marks our comparer, whatever its enum.
    public interface IIntEnumComparer { }

    /// Compares an int-based enum by value without boxing it. The IL for
    /// "return the argument" reads an enum as its int.
    public sealed class IntEnumComparer<T> : IEqualityComparer<T>, IIntEnumComparer
    {
        private readonly Func<T, int> _value;

        public IntEnumComparer()
        {
            DynamicMethod dm = new DynamicMethod("EnumValue", typeof(int), new[] { typeof(T) }, typeof(IntEnumComparer<T>).Module, true);
            ILGenerator il = dm.GetILGenerator();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ret);
            _value = (Func<T, int>)dm.CreateDelegate(typeof(Func<T, int>));
        }

        public bool Equals(T a, T b) { return _value(a) == _value(b); }
        public int GetHashCode(T v) { return _value(v); }
    }
}
