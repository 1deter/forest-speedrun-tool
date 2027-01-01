using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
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
        //
        // On the ground (T-1347, author 2026-12-22: the wait "puts the player
        // incorrectly into a free-fall state"). Grounded is cleared at the
        // end of every fixed step and only a collision sets it again; a
        // kinematic body gets none (IL). So one step without contact after
        // the restore's placement started a fall (HandleStartJumping: the
        // jump pose 0.2 s later), the lock kept the landing from ever
        // running, and the release landed him, with the sound. Where there
        // is ground right under the capsule the hold ends that fall with the
        // game's own soft landing, and the release tells the game he stands.
        // With none he is in the air: his fall stays, as captured.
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
                    _onGround = false;
                    _landings = 0;
                    _bodyAirTime = _jumpingTimerField != null ? (float)_jumpingTimerField.GetValue(fpc) : 0f;
                }
                Rigidbody body = fpc.GetComponent<Rigidbody>();
                try { StandStill(bridge, fpc); }
                catch (Exception ex) { StandFailed(bridge, ex); }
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
                return first && !_onGround && _jumpTimerStartedField != null && (bool)_jumpTimerStartedField.GetValue(fpc);
            }
            catch (Exception ex)
            {
                bridge.Log.LogWarning("Holding the body failed: " + ex.Message);
                return false;
            }
        }

        /// There is ground right under him.
        public static bool StandsOnGround(this GameBridge bridge)
        {
            Component fpc = bridge.Fpc;
            return fpc != null && !RopeClimb.IsOnRope() && GroundUnder(bridge, fpc);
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
                if (_jumpingTimerField != null) _jumpingTimerField.SetValue(fpc, _onGround ? 0f : _bodyAirTime);
                try { ReleaseOnGround(fpc); }
                catch (Exception ex) { StandFailed(bridge, ex); }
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

        // --- standing through the hold (T-1347) ---------------------------------

        private const float GroundWithin = 0.15f;  // m under the capsule that still is standing
        private const float CastSkin = 0.05f;      // the cast starts this far up, and as much thinner

        private static bool _onGround;             // there is ground right under him where he is held
        private static Vector3 _groundAt;          // where that was found
        private static int _landings;
        private static readonly RaycastHit[] _groundHits = new RaycastHit[16];
        private static MethodInfo _landed;         // HandleLanded()
        private static PropertyInfo _grounded;     // Grounded
        private static FieldInfo _prevGroundedField, _allowJumpField, _headBobAir;
        private static Func<object, bool> _jumpingGet, _jumpTimerOnGet;
        private static FieldInfo _playerAnimator;  // static LocalPlayer.Animator
        private static Component _headBob;

        /// A frame of the hold: looks for the ground until it is there (a cave's
        /// or a load's floor may come late), and ends a fall that began although
        /// he stands on it. Not on a rope: hanging is not falling or standing.
        private static void StandStill(GameBridge bridge, Component fpc)
        {
            Vector3 at = fpc.transform.position;
            if (_onGround && (at - _groundAt).sqrMagnitude > 0.0025f) _onGround = false;
            if (!_onGround)
            {
                if (RopeClimb.IsOnRope() || !GroundUnder(bridge, fpc)) return;
                _onGround = true;
                _groundAt = at;
            }
            if (_landed == null || _jumpingGet == null || _jumpTimerOnGet == null) return;
            if (!_jumpingGet(fpc) && !_jumpTimerOnGet(fpc)) return;

            // Judged as nothing: EndFall's zeroes, again (a contact since may have written them).
            if (_prevVelocityField != null) _prevVelocityField.SetValue(fpc, 0f);
            if (_prevVelocityXZField != null) _prevVelocityXZField.SetValue(fpc, Vector3.zero);
            if (_jumpingTimerField != null) _jumpingTimerField.SetValue(fpc, 0f);
            _landed.Invoke(fpc, null);
            // HandleLanded leaves the pose while jumpCoolDown is on.
            Animator a = _playerAnimator != null ? _playerAnimator.GetValue(null) as Animator : null;
            if (a != null) a.SetBool("jumpBool", false);
            if (_landings++ == 0) bridge.Log.LogInfo("Hold: a fall had begun at a spot on the ground - ended, he stands.");
        }

        // Never in the way of the hold itself: he is held and let go all the same.
        private static bool _standFailed;

        private static void StandFailed(GameBridge bridge, Exception ex)
        {
            if (_standFailed) return;
            _standFailed = true;
            bridge.Log.LogWarning("Hold: standing him on the ground failed: " + (ex.InnerException ?? ex).Message);
        }

        private static bool GroundUnder(GameBridge bridge, Component fpc)
        {
            CapsuleCollider c = fpc.GetComponent<CapsuleCollider>();
            if (c == null) return false;
            bool cave = bridge.IsInCaves();   // there the game takes the terrain away from him
            Vector3 centre = fpc.transform.TransformPoint(c.center) + Vector3.up * CastSkin;
            Vector3 half = Vector3.up * Mathf.Max(0f, c.height * 0.5f - c.radius);
            int layer = fpc.gameObject.layer, mask = 0;
            for (int i = 0; i < 32; i++)
                if (i != layer && !Physics.GetIgnoreLayerCollision(layer, i)) mask |= 1 << i;
            int n = Physics.CapsuleCastNonAlloc(centre - half, centre + half, c.radius - CastSkin, Vector3.down, _groundHits,
                                                GroundWithin + 2f * CastSkin, mask, QueryTriggerInteraction.Ignore);
            Transform root = fpc.transform.root;
            for (int i = 0; i < n && i < _groundHits.Length; i++)
            {
                RaycastHit h = _groundHits[i];
                if (h.collider == null || h.collider.transform.root == root || (cave && h.collider is TerrainCollider)) continue;
                if (h.distance > 0f) return true;   // 0: a wall he already leans on, not ground
            }
            return false;
        }

        /// The hold ends: the wait was no air time for the landing sound
        /// (FirstPersonHeadBob: over 0.4 s since airborneStartTime), in the air
        /// as well; on the ground he stands from the first step on - else that
        /// step reads "not grounded", which starts a jump or, at the next
        /// contact, a landing.
        private static void ReleaseOnGround(Component fpc)
        {
            if (_headBob == null) _headBob = FindHeadBob(fpc);
            if (_headBob != null && _headBobAir != null) _headBobAir.SetValue(_headBob, Time.time);
            if (!_onGround) return;
            if (_grounded != null) _grounded.SetValue(fpc, true, null);
            if (_prevGroundedField != null) _prevGroundedField.SetValue(fpc, true);
            // The fall's start took the jump away 0.25 s later (disableAllowJump) until the
            // next contact: a jump as the first input must not be lost to that.
            MonoBehaviour body = fpc as MonoBehaviour;
            if (body != null) body.CancelInvoke("disableAllowJump");
            if (_allowJumpField != null) _allowJumpField.SetValue(fpc, true);
        }

        // The body, which carries the camera, is no plain child of the player:
        // ForceLocalPosZero.LateUpdate keeps its own world position and eases it
        // to the player's (SmoothDamp, 0.06 s), so at time scale 0 it never
        // comes along (T-1355, IL and live). ForcedUpdate puts it there at once;
        // the speed it had goes to zero too, as in the game's own snap branch.
        private static Type _bodyFollowType;
        private static MethodInfo _bodySnap;
        private static FieldInfo _bodySpeed;
        private static bool _snapFailed;

        /// The body and the camera where the player is, now.
        public static void SnapView(this GameBridge bridge)
        {
            try
            {
                Component fpc = bridge.Fpc;
                if (fpc == null) return;
                ResolveFall(fpc.GetType());
                Animator a = _playerAnimator != null ? _playerAnimator.GetValue(null) as Animator : null;
                // Switched off (a cutscene, a ride): then the body is a plain child.
                Behaviour follow = a != null ? a.GetComponent("ForceLocalPosZero") as Behaviour : null;
                if (follow == null || !follow.enabled) return;
                if (_bodyFollowType != follow.GetType())
                {
                    _bodyFollowType = follow.GetType();
                    _bodySnap = _bodyFollowType.GetMethod("ForcedUpdate", Inst, null, Type.EmptyTypes, null);
                    _bodySpeed = _bodyFollowType.GetField("velRef", Inst);
                    if (_bodySnap == null) bridge.Log.LogWarning("Hold: the body's snap was not found - the picture may stay behind while a spot waits.");
                }
                if (_bodySnap == null) return;
                _bodySnap.Invoke(follow, null);
                if (_bodySpeed != null) _bodySpeed.SetValue(follow, Vector3.zero);
            }
            catch (Exception ex)
            {
                if (_snapFailed) return;
                _snapFailed = true;
                bridge.Log.LogWarning("Hold: moving the picture to the player failed: " + (ex.InnerException ?? ex).Message);
            }
        }

        private static Component FindHeadBob(Component fpc)
        {
            Type t = GameBridge.FindGameType("FirstPersonHeadBob");
            if (t == null) return null;
            FieldInfo air = t.GetField("airborneStartTime", Inst);
            _headBobAir = air != null && air.FieldType == typeof(float) ? air : null;
            return fpc.transform.root.GetComponentInChildren(t, true);
        }

        private static void ResolveFall(Type t)
        {
            if (t == _fpcType) return;
            _fpcType = t;
            _prevVelocityField = t.GetField("prevVelocity", Inst);
            _prevVelocityXZField = t.GetField("prevVelocityXZ", Inst);
            _jumpingTimerField = t.GetField("jumpingTimer", Inst);
            _jumpTimerStartedField = t.GetField("jumpTimerStarted", Inst);
            _jumpingGet = FastField.Instance<bool>(t.GetField("jumping", Inst));
            _jumpTimerOnGet = FastField.Instance<bool>(_jumpTimerStartedField);
            _landed = t.GetMethod("HandleLanded", Inst, null, Type.EmptyTypes, null);
            _grounded = t.GetProperty("Grounded", Inst);
            if (_grounded != null && _grounded.GetSetMethod(true) == null) _grounded = null;
            _prevGroundedField = t.GetField("prevGrounded", Inst);
            _allowJumpField = t.GetField("allowJump", Inst);
            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            _playerAnimator = local != null ? local.GetField("Animator", Stat) : null;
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

        /// `p` lies under the terrain as a cave floor does: the test SyncCaveState makes for a
        /// teleport from the surface.
        public static bool UnderGround(Vector3 p)
        {
            Terrain terrain = Terrain.activeTerrain;
            return terrain != null && CaveRules.InCave(terrain.SampleHeight(p), p.y, false);
        }

        /// Call BEFORE moving the player to `destination`. Returns what was
        /// done, for the status line.
        public static string SyncCaveState(this GameBridge bridge, Vector3 destination)
        {
            string cave = bridge.SyncCaveFlag(destination);
            return cave.Length > 0 ? cave : SolidGround(bridge, destination);
        }

        // The sinkhole's trigger (CaveTriggers with IsOutsideArea) only turns
        // the player's terrain collision off; it never sends InACave (IL,
        // docs/game-notes.md). So IsInCaves stays false, a
        // teleport out to the surface had nothing to switch, and the player
        // fell through the ground there (T-1593). Unity 5.6 cannot read an
        // ignored pair back, so every move to the surface asks for solid
        // ground, with the call NotInACave makes - not the message, which
        // would set the enemy families up again at each restart.
        private static MethodInfo _ignoreTerrain;    // PlayerStats.IgnoreCollisionWithTerrain(bool)
        private static bool _ignoreTerrainResolved;

        /// Says so only when the player comes out of the sinkhole or from under the terrain.
        private static string SolidGround(GameBridge bridge, Vector3 destination)
        {
            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null || !CaveRules.NeedsSolidGround(terrain.SampleHeight(destination), destination.x, destination.y, destination.z, bridge.IsInCaves())) return "";
            try
            {
                UnityEngine.Object stats = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Stats") as UnityEngine.Object;
                if (stats == null) return "";
                if (!CloseTerrain(bridge, stats)) return "";

                Component fpc = bridge.Fpc;
                if (fpc == null) return "";
                Vector3 from = fpc.transform.position;
                return CaveRules.NeedsSolidGround(terrain.SampleHeight(from), from.x, from.y, from.z, false) ? "" : "ground solid again";
            }
            catch (Exception ex)
            {
                bridge.Log.LogWarning("Making the ground solid failed: " + (ex.InnerException ?? ex).Message);
                return "";
            }
        }

        // At once, for the body and the head; one of them that is switched off just then is skipped (IL).
        private static bool CloseTerrain(GameBridge bridge, UnityEngine.Object stats)
        {
            if (!_ignoreTerrainResolved)
            {
                _ignoreTerrainResolved = true;
                _ignoreTerrain = stats.GetType().GetMethod("IgnoreCollisionWithTerrain", Inst, null, new[] { typeof(bool) }, null);
                if (_ignoreTerrain == null)
                    bridge.Log.LogWarning("PlayerStats.IgnoreCollisionWithTerrain not found - a teleport out of the sinkhole falls through the ground.");
            }
            if (_ignoreTerrain == null) return false;
            _ignoreTerrain.Invoke(stats, new object[] { false });
            return true;
        }

        /// Before a surface state is loaded over a player in a cave, or a replay's cave: the load puts them in
        /// place some frames before the surface state is sent, and they dropped into the open ground
        /// meanwhile (T-2855). False when it could not be done.
        public static bool GroundForLoad(this GameBridge bridge)
        {
            try
            {
                UnityEngine.Object stats = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Stats") as UnityEngine.Object;
                return stats != null && CloseTerrain(bridge, stats);
            }
            catch (Exception ex)
            {
                bridge.Log.LogWarning("Making the ground solid failed: " + (ex.InnerException ?? ex).Message);
                return false;
            }
        }

        /// The cave state alone, as the game's own teleport switches it: for noclip's flight,
        /// where nothing collides and the landing is a SyncCaveState.
        public static string SyncCaveFlag(this GameBridge bridge, Vector3 destination)
        {
            ResolveCave(bridge.Log);
            if (_gotoCave == null) return "cave switch unavailable";

            Terrain terrain = Terrain.activeTerrain;
            if (terrain == null) return "";

            bool inCaves = bridge.IsInCaves();
            bool destInCave = CaveRules.InCave(terrain.SampleHeight(destination), destination.y, inCaves);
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

        /// The cave mouths' black as the player's cave state has it (CaveDoorWalk: a door's walk
        /// switches it before the state). "" when there were none.
        public static string MouthsAsState(this GameBridge bridge) { return CaveBlack(bridge.Log, bridge.IsInCaves()); }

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
