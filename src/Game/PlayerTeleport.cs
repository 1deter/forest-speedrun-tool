using System;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The practice file's teleport writes (T-0474 cut 4): ending a fall,
    // pointing the view, the cave state and the current cave. Moved out of
    // GameBridge, which keeps the reads (GetLookPitch, IsInCaves,
    // CurrentCaveId) and the player lock / RebaseLookAngles the run file's
    // window freeze needs. Extension methods on GameBridge, so the practice
    // modules still say `Ctx.Bridge.EndFall()`; the run file cannot call
    // them (it does not reference this file).
    // ------------------------------------------------------------------
    public static class PlayerTeleport
    {
        private const BindingFlags Inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        // The fall in progress (EndFall), on FirstPersonCharacter.
        private static Type _fpcType;
        private static FieldInfo _prevVelocityField;     // Single - last collision's vertical speed
        private static FieldInfo _prevVelocityXZField;   // Vector3
        private static FieldInfo _jumpingTimerField;     // Single - air time
        private static FieldInfo _jumpTimerStartedField; // Boolean - true while in the air

        /// Ends a fall in progress so it cannot hurt on landing (runner,
        /// v0.22.6: a restore in mid-air kept the fall and the landing dealt
        /// damage). FirstPersonCharacter.HandleLanded hurts when
        /// prevVelocity - the vertical speed of the last collision - is
        /// over 28 and jumpingTimer - air time, counted by the
        /// startJumpTimer coroutine and never reset on landing - is over
        /// 0.75 s (over 3.8 s is 1000 damage). Clearing both and the body's
        /// velocity leaves the game's own landing to run as a soft one,
        /// which still stops the timer, the shake and the jump animation.
        /// The coroutine is left running: a real fall after the restore
        /// still counts, from zero. Returns what it ended, or "".
        public static string EndFall(this GameBridge bridge)
        {
            Component fpc = bridge.Fpc;
            if (fpc == null) return "";

            try
            {
                ResolveFall(fpc.GetType());

                bool inAir = _jumpTimerStartedField != null && (bool)_jumpTimerStartedField.GetValue(fpc);
                float air = _jumpingTimerField != null ? (float)_jumpingTimerField.GetValue(fpc) : 0f;

                Rigidbody body = fpc.GetComponent<Rigidbody>();
                float speed = body != null ? body.velocity.magnitude : 0f;
                if (body != null)
                {
                    body.velocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }

                if (_prevVelocityField != null) _prevVelocityField.SetValue(fpc, 0f);
                if (_prevVelocityXZField != null) _prevVelocityXZField.SetValue(fpc, Vector3.zero);
                if (_jumpingTimerField != null) _jumpingTimerField.SetValue(fpc, 0f);
                if (inAir) DeathTools.ArmLandingCancel();

                if (!inAir && speed < 1f) return "";
                return "fall ended (" + (inAir ? air.ToString("F1") + " s in the air, " : "") +
                       speed.ToString("F0") + " m/s)";
            }
            catch (Exception ex)
            {
                bridge.Log.LogWarning("Ending the fall failed: " + ex.Message);
                return "";
            }
        }

        // ------------------------------------------------------------------
        // The body held still (T-0568, the restart hold): the game's
        // LockView makes the rigidbody kinematic ONLY when Grounded (IL), so
        // a player held in the air - a checkpoint captured mid-jump, a
        // sinkhole drop - kept falling with every input locked (bridge
        // 2026-12-09: Locked true, isKinematic false, -37.7 m/s after 1 s;
        // the author's checkpoint fell to y -3800). Kinematic + zero
        // velocity holds him (bridge: 2 s, position unchanged). Re-asserted
        // every frame of the hold: the pause menu's close runs UnLockView,
        // which clears isKinematic again. On release the body is dynamic
        // again at zero speed - what a restore leaves (EndFall ends the
        // saved fall on purpose) - and the startJumpTimer coroutine, which
        // counts air time every frame regardless of the lock, is set back
        // to its value when the hold began, so the wait is not a fall.
        // ------------------------------------------------------------------
        private static bool _bodyHeld;          // a hold is in progress
        private static bool _bodyMadeKinematic; // and it was us who made the body kinematic
        private static float _bodyAirTime;      // jumpingTimer when it began
        private static Vector3 _bodyAt;         // where we made it kinematic

        /// Once a frame while a hold lasts. True on the frame it first
        /// stopped a body in the air (for the log line).
        public static bool HoldBody(this GameBridge bridge)
        {
            Component fpc = bridge.Fpc;
            if (fpc == null) return false;
            try
            {
                ResolveFall(fpc.GetType());
                if (!_bodyHeld)
                {
                    _bodyHeld = true;
                    _bodyMadeKinematic = false;
                    _bodyAirTime = _jumpingTimerField != null ? (float)_jumpingTimerField.GetValue(fpc) : 0f;
                }
                Rigidbody body = fpc.GetComponent<Rigidbody>();
                if (body == null || body.isKinematic) return false;
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
                bool first = !_bodyMadeKinematic;
                // Freed behind us (the pause menu's close: UnLockView) and
                // a physics step or two fell (1 cm, bridge): back to where
                // it was held. Further away = moved on purpose (a restore).
                Vector3 now = body.position;
                if (!first && (now - _bodyAt).sqrMagnitude < 1f) body.position = _bodyAt;
                else _bodyAt = now;
                _bodyMadeKinematic = true;
                // On the ground the game's LockView would have done it too
                // (the hold's first frame runs before the host's lock).
                return first && _jumpTimerStartedField != null && (bool)_jumpTimerStartedField.GetValue(fpc);
            }
            catch (Exception ex)
            {
                bridge.Log.LogWarning("Holding the body failed: " + ex.Message);
                return false;
            }
        }

        /// The hold is over: the body as the game moves it again, at rest.
        public static void ReleaseBody(this GameBridge bridge)
        {
            if (!_bodyHeld) return;
            _bodyHeld = false;
            bool ours = _bodyMadeKinematic;
            _bodyMadeKinematic = false;
            Component fpc = bridge.Fpc;
            if (fpc == null) return;
            try
            {
                ResolveFall(fpc.GetType());
                if (_jumpingTimerField != null) _jumpingTimerField.SetValue(fpc, _bodyAirTime);
                if (!ours) return;   // the game's own lock made it kinematic: UnLockView undoes it
                Rigidbody body = fpc.GetComponent<Rigidbody>();
                if (body == null) return;
                body.isKinematic = false;
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            catch (Exception ex)
            {
                bridge.Log.LogWarning("Releasing the body failed: " + ex.Message);
            }
        }

        private static void ResolveFall(Type t)
        {
            if (t == _fpcType) return;
            _fpcType = t;
            _prevVelocityField = t.GetField("prevVelocity", Inst);
            _prevVelocityXZField = t.GetField("prevVelocityXZ", Inst);
            _jumpingTimerField = t.GetField("jumpingTimer", Inst);
            _jumpTimerStartedField = t.GetField("jumpTimerStarted", Inst);
        }

        // ------------------------------------------------------------------
        // Look angles: why yaw and pitch are written differently is
        // GameBridge's "Look angles" comment (the rotators are resolved
        // there).
        // ------------------------------------------------------------------
        private static Type _rotatorType;
        private static FieldInfo _targetAngles;
        private static FieldInfo _followAngles;
        private static FieldInfo _xOffset;
        private static FieldInfo _fixCameraRotation;

        /// Point the player at a saved view direction.
        ///
        /// Yaw is the body, pitch is the camera - two different transforms,
        /// stored two different ways (see GameBridge).
        public static void ApplyLook(this GameBridge bridge, Transform playerRoot, float yaw, float pitch)
        {
            if (playerRoot != null)
            {
                Vector3 e = playerRoot.eulerAngles;
                e.y = yaw;
                playerRoot.eulerAngles = e;
            }

            // The transform too, so the view is right while the player is
            // still held and the rotator is not running.
            Transform pitchTransform = bridge.PitchTransform;
            if (pitchTransform != null)
            {
                Vector3 c = pitchTransform.localEulerAngles;
                c.x = pitch;
                pitchTransform.localEulerAngles = c;
            }

            SetCameraPitch(bridge, pitch);
            bridge.RebaseLookAngles();
        }

        // Rotation is Euler(-followAngles.x, ...) and followAngles chases
        // targetAngles.x + xOffset, so pitch P means followAngles.x = -P
        // and targetAngles.x = -P - xOffset. fixCameraRotation makes the
        // next update snap followAngles instead of damping towards it.
        private static void SetCameraPitch(GameBridge bridge, float pitch)
        {
            Component rotator = bridge.CameraRotator;
            if (rotator == null) return;
            Type t = rotator.GetType();
            if (t != _rotatorType)
            {
                _rotatorType = t;
                _targetAngles = t.GetField("targetAngles", Inst);
                _followAngles = t.GetField("followAngles", Inst);
                _xOffset = t.GetField("xOffset", Inst);
                _fixCameraRotation = t.GetField("fixCameraRotation", Inst);
            }
            if (_targetAngles == null || _followAngles == null) return;

            try
            {
                float offset = _xOffset != null ? (float)_xOffset.GetValue(rotator) : 0f;

                Vector3 target = (Vector3)_targetAngles.GetValue(rotator);
                target.x = -pitch - offset;
                _targetAngles.SetValue(rotator, target);

                Vector3 follow = (Vector3)_followAngles.GetValue(rotator);
                follow.x = -pitch;
                _followAngles.SetValue(rotator, follow);

                if (_fixCameraRotation != null) _fixCameraRotation.SetValue(rotator, true);
            }
            catch (Exception ex)
            {
                bridge.Log.LogWarning("Could not set camera pitch: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------
        // Cave state on teleport.
        //
        // Walking into a cave, CaveTriggers/CaveDoor send "InACave" to the
        // player: the lighting switches to cave mode (Clock.IsCave),
        // PlayerStats.SetInCave(true), and - the one that matters - the
        // player stops colliding with the terrain, because caves lie under
        // it. A teleport skips all of that, so arriving in a cave left you
        // under the terrain with the cave in its outdoor state: "lands in
        // nothing".
        //
        // The game's own teleport, LocalPlayer.Goto(Vector3), solves it
        // (IL): a target more than 6 m below the terrain surface (3 m if
        // already in a cave) is a cave; it calls GotoCave(inCave), which
        // sends InACave / NotInACave only when the state changes, then
        // zeroes velocity and moves. The same message is all a save load
        // uses to restore an in-cave player. Same rule, same call here.
        // ------------------------------------------------------------------
        private static Type _localPlayerType;
        private static FieldInfo _localPlayerGo;          // static LocalPlayer.GameObject
        private static MethodInfo _gotoCave;
        private static bool _caveResolved;

        // LocalPlayer.ActiveAreaInfo._currentCave (CaveNames): which cave the
        // game thinks the player is in. Only the cave mouths' triggers set
        // it, so a teleport left it alone - and CaveOptimizer then streams
        // EVERY cave's props in (CurrentCave == NotInCaves while in caves,
        // IL). v0.24.193: the teleport sets it from the spot's `cave`.
        private static FieldInfo _areaInfoField;
        private static MethodInfo _setCurrentCave;
        private static bool _currentCaveResolved;

        private static object AreaInfo()
        {
            if (!_currentCaveResolved)
            {
                _currentCaveResolved = true;
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                Type area = GameBridge.FindGameType("TheForest.Player.ActiveAreaInfo");
                if (local != null) _areaInfoField = local.GetField("ActiveAreaInfo", Stat);
                if (area != null) _setCurrentCave = area.GetMethod("SetCurrentCave", Inst);
            }
            if (_areaInfoField == null || _setCurrentCave == null) return null;
            object a = _areaInfoField.GetValue(null);
            return (a as UnityEngine.Object) != null ? a : null;
        }

        /// Sets the game's current cave ("" = none) as a cave mouth does.
        /// Says what changed; "" when nothing did.
        public static string SetCurrentCave(this GameBridge bridge, string caveId)
        {
            try
            {
                object a = AreaInfo();
                if (a == null) return "";
                string now = bridge.CurrentCaveId();
                string want = caveId ?? "";
                if (now == want) return "";
                Type caves = _setCurrentCave.GetParameters()[0].ParameterType;
                object value = null;
                if (want.Length == 0) value = Enum.ToObject(caves, -1);
                else
                    foreach (string n in Enum.GetNames(caves))
                        if (string.Equals(n, want, StringComparison.OrdinalIgnoreCase)) { value = Enum.Parse(caves, n); break; }
                if (value == null) return "unknown cave '" + want + "'";
                _setCurrentCave.Invoke(a, new[] { value });
                return "current cave " + (now.Length == 0 ? "none" : now) + " -> " + (want.Length == 0 ? "none" : want);
            }
            catch (Exception ex) { return "setting the current cave failed: " + ex.Message; }
        }

        /// How far under the terrain a place is in a cave, seen from the surface / from a cave.
        private const float CaveDepthFromSurface = 6f, CaveDepthInCaves = 3f;

        /// `p` lies under the terrain as a cave floor does: the test SyncCaveState makes for a
        /// teleport from the surface.
        public static bool UnderGround(Vector3 p)
        {
            Terrain terrain = Terrain.activeTerrain;
            return terrain != null && terrain.SampleHeight(p) - p.y > CaveDepthFromSurface;
        }

        /// Call BEFORE moving the player to `destination`. Returns what was
        /// done, for the status line.
        public static string SyncCaveState(this GameBridge bridge, Vector3 destination)
        {
            ResolveCave(bridge.Log);
            if (_gotoCave == null) return "cave switch unavailable";

            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return "";

            bool inCaves = bridge.IsInCaves();
            bool destInCave = terrain.SampleHeight(destination) - destination.y > (inCaves ? CaveDepthInCaves : CaveDepthFromSurface);
            if (destInCave == inCaves) return "";

            // Found per call, never kept: a cached LocalPlayer outlived a
            // Full load as a destroyed component whose managed fields
            // (_stats -> mutantController -> RecastGraph, _inventory) held
            // the whole previous world, ~126 MB, until the next cave switch
            // (T-0056).
            Component localPlayer = FindLocalPlayer();
            if (localPlayer == null) return "cave switch: LocalPlayer not found";

            try
            {
                _gotoCave.Invoke(localPlayer, new object[] { destInCave });
                return (destInCave ? "entered cave" : "left cave") + CaveBlack(bridge.Log, destInCave);
            }
            catch (Exception ex)
            {
                bridge.Log.LogWarning("GotoCave failed: " + ex.Message);
                return "cave switch failed";
            }
        }

        /// The live LocalPlayer component. It sits on a child of the static
        /// LocalPlayer.GameObject ('player/ControllerObjects', bridge
        /// 2026-10-18), so the static gives it cheaply; the scene search is
        /// the fallback.
        private static Component FindLocalPlayer()
        {
            try
            {
                GameObject go = _localPlayerGo != null ? _localPlayerGo.GetValue(null) as GameObject : null;
                Component c = go != null ? go.GetComponentInChildren(_localPlayerType, true) : null;
                if (c != null) return c;
                return UnityEngine.Object.FindObjectOfType(_localPlayerType) as Component;
            }
            catch (Exception) { return null; }
        }

        /// Puts the player in or out of cave state UNCONDITIONALLY, by sending
        /// the message cave doors send. GotoCave cannot do this: it acts
        /// only when the IsInCaves flag disagrees, and an in-place restore
        /// can bring the save's flag back without the side effects - the
        /// terrain collision, lighting and streaming stay as they were
        /// (author, v0.22.0: died in a cave, restored outside it, fell
        /// through the terrain). ActiveAreaInfo.OnDeserialized only ever
        /// sends InACave, never NotInACave.
        public static string ForceCaveState(this GameBridge bridge, bool inCave)
        {
            ResolveCave(bridge.Log);
            if (_localPlayerGo == null) return "cave switch unavailable";

            try
            {
                GameObject go = _localPlayerGo.GetValue(null) as GameObject;
                if (go == null) return "cave switch: no player";
                go.SendMessage(inCave ? "InACave" : "NotInACave", SendMessageOptions.DontRequireReceiver);
                return (inCave ? "cave state set (in a cave)" : "surface state set") + CaveBlack(bridge.Log, inCave);
            }
            catch (Exception ex)
            {
                bridge.Log.LogWarning("Cave state switch failed: " + ex.Message);
                return "cave switch failed";
            }
        }

        /// The black walls in the cave mouths (runner Tom, Cheesecake: "the
        /// fake black wall stayed after going in; leaving and re-entering
        /// fixed it"). Each entrance's caveEntranceManager holds a black
        /// backing that hides the cave from outside; walking through a
        /// mouth runs disable- / enableCaveBlackRoutine, which switches
        /// every entrance in Scene.SceneTracker.caveEntrances. GotoCave and
        /// InACave (our teleport and restore) never touch them, so a
        /// teleport in kept the wall up, and one out left the caves
        /// see-through. Does what the walk does; " (N cave mouth(s) ...)"
        /// for the log line, "" when there were none.
        private static string CaveBlack(ManualLogSource log, bool inCave)
        {
            try
            {
                ResolveCaveBlack(log);
                if (_sceneTracker == null || _caveEntrances == null || _disableBlack == null || _enableBlack == null) return "";
                object tracker = _sceneTracker.GetValue(null);
                if (tracker == null) return "";
                System.Collections.IList list = _caveEntrances.GetValue(tracker) as System.Collections.IList;
                if (list == null) return "";
                MethodInfo m = inCave ? _disableBlack : _enableBlack;
                int n = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    UnityEngine.Object e = list[i] as UnityEngine.Object;
                    if (e == null) continue;
                    m.Invoke(e, null);
                    n++;
                }
                if (n == 0) return "";
                return ", " + n + " cave mouth(s) " + (inCave ? "opened" : "blacked out") + " as walking " + (inCave ? "in" : "out") + " does";
            }
            catch (Exception ex)
            {
                return ", cave mouths not switched: " + (ex.InnerException ?? ex).Message;
            }
        }

        private static FieldInfo _sceneTracker;       // static Scene.SceneTracker
        private static FieldInfo _caveEntrances;      // sceneTracker.caveEntrances
        private static MethodInfo _disableBlack, _enableBlack;
        private static bool _caveBlackResolved;

        private static void ResolveCaveBlack(ManualLogSource log)
        {
            if (_caveBlackResolved) return;
            _caveBlackResolved = true;
            Type scene = GameBridge.FindGameType("TheForest.Utils.Scene");
            Type tracker = GameBridge.FindGameType("sceneTracker");
            Type manager = GameBridge.FindGameType("caveEntranceManager");
            if (scene == null || tracker == null || manager == null) return;
            _sceneTracker = scene.GetField("SceneTracker", Stat);
            _caveEntrances = tracker.GetField("caveEntrances", Inst);
            _disableBlack = manager.GetMethod("disableCaveBlack", Inst, null, Type.EmptyTypes, null);
            _enableBlack = manager.GetMethod("enableCaveBlack", Inst, null, Type.EmptyTypes, null);
            log.LogInfo("Cave mouths: tracker:" + (_sceneTracker != null) + " list:" + (_caveEntrances != null) +
                        " black on/off:" + (_enableBlack != null) + "/" + (_disableBlack != null));
        }

        private static void ResolveCave(ManualLogSource log)
        {
            if (_caveResolved) return;
            _caveResolved = true;

            _localPlayerType = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            if (_localPlayerType == null) return;

            BindingFlags any = Inst | Stat;
            _gotoCave = _localPlayerType.GetMethod("GotoCave", any, null, new Type[] { typeof(bool) }, null);
            _localPlayerGo = _localPlayerType.GetField("GameObject", Stat);

            log.LogInfo("Cave switch: GotoCave:" + (_gotoCave != null) + " IsInCaves:" + (_localPlayerType.GetProperty("IsInCaves", any) != null));
        }
    }
}
