using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The practice side of a death (T-0474, out of Game/DeathHooks so the
    // run file holds no death tool): the revive, no stagger and the landing
    // cancel, god mode on / off, the blood clear. Installed once by the
    // practice file's entry (Practice/Pack) before its modules are built;
    // Core's DeathHooks keeps the death patch, its decision and the counts,
    // and calls in here through its hooks (Revive, BodyKept, ChainStarted,
    // Forgotten) - null without the practice file.
    // ------------------------------------------------------------------
    public static class DeathTools
    {
        private static ManualLogSource _log;
        private static Harmony _harmony;
        private static bool _installed;

        private static FieldInfo _bloodAmount;
        private static FieldInfo _bloodRatio;
        private static readonly object BoxedZero = 0f;
        private static readonly object BoxedOne = 1f;

        public static void Install(ManualLogSource log, string harmonyId)
        {
            if (_installed) return;
            _installed = true;
            _log = log;
            Type bleed = GameBridge.FindGameType("BleedBehavior");
            if (bleed != null)
            {
                BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                _bloodAmount = bleed.GetField("BloodAmount", stat);
                _bloodRatio = bleed.GetField("BloodReductionRatio", stat);
            }

            DeathHooks.Revive = Revive;
            DeathHooks.BodyKept = BodyKept;
            DeathHooks.ChainStarted = DeathSequence.Started;
            DeathHooks.Forgotten = DeathSequence.Forget;

            try
            {
                _harmony = new Harmony(harmonyId + ".deathtools");
                PatchLanding();
                PatchShark();
                PatchDamage();
            }
            catch (Exception ex) { _log.LogWarning("DeathHooks: landing hook unavailable: " + ex.Message); }
        }

        // PlayerStats.HitShark (IL, 2026-12-22, T-0451) takes 55 a bite and calls DeathInWater itself at no
        // health: past CheckDeath, so past god mode (the death itself: DeathHooks, T-1598).
        private static void PatchShark()
        {
            Type stats = GameBridge.FindGameType("PlayerStats");
            MethodInfo bite = stats != null ? stats.GetMethod("HitShark", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) : null;
            if (bite == null) { _log.LogWarning("DeathHooks: PlayerStats.HitShark not found - a shark can still kill a player in noclip."); return; }
            _harmony.Patch(bite, new HarmonyMethod(typeof(DeathTools).GetMethod("SharkPrefix", BindingFlags.Static | BindingFlags.NonPublic)));
        }

        private static bool SharkPrefix() { return !DeathHooks.Unharmed && !DeathHooks.Held(); }
        private static bool UnharmedPrefix() { return !DeathHooks.Unharmed; }

        /// Held unharmed takes no damage without the game's god mode (false: a game update hid HealthChange).
        public static bool Shields;

        // All damage goes through PlayerStats.HealthChange(float amount), negative (IL, 2026-12-22; Fell
        // aside, the death hooks have it). Hit and Explosion are skipped whole too: their screen blood,
        // knock-back, spent armour and infection are harm as well. Healing still works. So is hitFromEnemy, a
        // cannibal's way to Hit: round it are blood on the player's own skin (setSkinDamage), the
        // sounds of a hit or a block, and the block's reaction (IL, 2026-12-22; T-2251).
        private static void PatchDamage()
        {
            Type stats = GameBridge.FindGameType("PlayerStats");
            if (stats == null) return;
            BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo change = stats.GetMethod("HealthChange", inst, null, new[] { typeof(float) }, null);
            if (change == null) { _log.LogWarning("DeathHooks: PlayerStats.HealthChange(float) not found - noclip and replays use god mode, which refills health."); return; }
            _harmony.Patch(change, new HarmonyMethod(typeof(DeathTools).GetMethod("HealthChangePrefix", BindingFlags.Static | BindingFlags.NonPublic)));
            Shields = true;
            HarmonyMethod skip = new HarmonyMethod(typeof(DeathTools).GetMethod("UnharmedPrefix", BindingFlags.Static | BindingFlags.NonPublic));
            MethodInfo[] all = stats.GetMethods(inst | BindingFlags.DeclaredOnly);
            MethodInfo update = stats.GetMethod("Update", inst, null, Type.EmptyTypes, null);
            _bloodNow = FastField.Static<float>(_bloodAmount);
            _setBlood = FastField.StaticSetter<float>(_bloodAmount);
            if (update != null && _bloodNow != null && _setBlood != null)
                _harmony.Patch(update, new HarmonyMethod(typeof(DeathTools).GetMethod("StatsUpdatePrefix", BindingFlags.Static | BindingFlags.NonPublic)),
                               new HarmonyMethod(typeof(DeathTools).GetMethod("StatsUpdatePostfix", BindingFlags.Static | BindingFlags.NonPublic)));
            else _log.LogWarning("DeathHooks: PlayerStats.Update or BleedBehavior.BloodAmount not found - thirst still reddens the screen in noclip or a replay.");
            bool enemy = false;
            for (int i = 0; i < all.Length; i++)
            {
                int args = all[i].GetParameters().Length;
                if (all[i].Name == "hitFromEnemy") { _harmony.Patch(all[i], skip); enemy = true; }
                if ((all[i].Name == "Hit" && args == 3) || (all[i].Name == "Explosion" && args == 2)) _harmony.Patch(all[i], skip);
            }
            if (!enemy) _log.LogWarning("DeathHooks: PlayerStats.hitFromEnemy not found - a cannibal's hit in noclip or a replay still bloodies the player's skin.");
        }

        private static Func<float> _bloodNow;
        private static Action<float> _setBlood;

        // Thirst's damage is a Hit, skipped, and then 0.6 of screen blood by PlayerStats.Update itself (IL, 2026-12-24; T-2252).
        private static void StatsUpdatePrefix(out float __state) { __state = DeathHooks.Unharmed ? _bloodNow() : -1f; }
        private static void StatsUpdatePostfix(float __state) { if (__state >= 0f && _bloodNow() > __state) _setBlood(__state); }

        private static bool HealthChangePrefix(float __0) { return !(DeathHooks.Unharmed && __0 < 0f); }

        private static FieldInfo _healthField;

        /// The live player's health; 0 with no player.
        public static float HealthNow()
        {
            object stats = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Stats");
            UnityEngine.Object live = stats as UnityEngine.Object;
            if (live == null) return 0f;
            if (_healthField == null) _healthField = stats.GetType().GetField("Health", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return _healthField != null && _healthField.FieldType == typeof(float) ? (float)_healthField.GetValue(stats) : 0f;
        }

        // The practice revive: full health and a clean screen; the module
        // then teleports to the practice spot.
        private static void Revive(object stats)
        {
            _revives++;
            DeathHooks.RestoreHealth(stats);
            _log.LogInfo("Death: revived (practice).");
        }

        // A death skipped with this body kept (an in-game quick-load): its
        // fall's hard landing is cancelled as a revive's is.
        private static void BodyKept() { _revives++; }

        // ------------------------------------------------------------------
        // A revive from a fall still played the hard landing: stagger, 1 s
        // frozen, slow look (author). FirstPersonCharacter.HandleLanded
        // applies the fall damage with PlayerStats.Hit - where the revive
        // happens - and THEN, for a hard landing: Animator
        // "landHeavyTrigger", HitReactions.StartCoroutine("doHardfallRoutine")
        // (clampInputVal = 0 and velocity zeroed every frame for 1 s),
        // MainRotator.rotationSpeed = 0.55, CanJump = false, arm layers
        // (1-4) weighted to 0, and Invoke("resetAnimSpine", 1), whose
        // smoothEnableSpine fades layers 1 and 4 back in over 0.5 s and then
        // sets jumpCoolDown = false, CanJump = true,
        // HitReactions.disableControllerFreeze(), rotationSpeed = 5. When a
        // revive happened inside this call, the postfix stops the routine
        // and the trigger and applies that END state at once, cancelling the
        // delayed reset so it cannot fade the arms out again. v0.22.5 did
        // only the first part: no stagger, but no jump and arms down for
        // about a second (author).
        private static int _revives;

        /// Practice toggles (author, 2026-09-23), each on its own and not
        /// tied to a death - the answer for Creative too, where the player
        /// never dies. NoStagger cancels every hard landing the way a fall
        /// revive does; NoBlood is applied per tick by the Deaths module.
        public static bool NoStagger;
        private static bool _jumpLandBefore;

        /// A restore or teleport that caught the player in the air (EndFall)
        /// arms this: the next landing is that fall's, and its stagger is
        /// cancelled even with NoStagger off - the damage already is (runner
        /// maks, v0.24.13). Any landing disarms it; it expires after 30 s.
        private static bool _landingArmed;
        private static float _landingArmedAt;

        public static void ArmLandingCancel()
        {
            _landingArmed = true;
            _landingArmedAt = Time.realtimeSinceStartup;
        }

        private static FieldInfo _hitReactions;     // static LocalPlayer.HitReactions
        private static FieldInfo _animator;         // static LocalPlayer.Animator
        private static FieldInfo _mainRotator;      // static LocalPlayer.MainRotator
        private static FieldInfo _clampInput;       // FirstPersonCharacter.clampInputVal
        private static FieldInfo _rotationSpeed;    // SimpleMouseRotator.rotationSpeed
        private static FieldInfo _canJump;          // FirstPersonCharacter.CanJump
        private static FieldInfo _jumpLand;         // FirstPersonCharacter.jumpLand
        private static FieldInfo _jumpCoolDown;     // FirstPersonCharacter.jumpCoolDown
        private static MethodInfo _unfreeze;        // playerHitReactions.disableControllerFreeze()
        private static readonly int BodyIdle = Animator.StringToHash("Base Layer.idle");

        private static void PatchLanding()
        {
            Type fpc = GameBridge.FindGameType("FirstPersonCharacter");
            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            Type rot = GameBridge.FindGameType("SimpleMouseRotator");
            if (fpc == null || local == null) { _log.LogWarning("DeathHooks: no landing hook (types missing)."); return; }

            BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            _hitReactions = local.GetField("HitReactions", stat);
            _animator = local.GetField("Animator", stat);
            _mainRotator = local.GetField("MainRotator", stat);
            _clampInput = fpc.GetField("clampInputVal", inst);
            if (rot != null) _rotationSpeed = rot.GetField("rotationSpeed", inst);
            _canJump = fpc.GetField("CanJump", inst);
            _jumpLand = fpc.GetField("jumpLand", inst);
            _jumpCoolDown = fpc.GetField("jumpCoolDown", inst);
            Type reactionsType = GameBridge.FindGameType("playerHitReactions");
            if (reactionsType != null) _unfreeze = reactionsType.GetMethod("disableControllerFreeze", inst, null, Type.EmptyTypes, null);

            MethodInfo landed = fpc.GetMethod("HandleLanded", inst, null, Type.EmptyTypes, null);
            if (landed == null) { _log.LogWarning("DeathHooks: FirstPersonCharacter.HandleLanded not found."); return; }

            try
            {
                _harmony.Patch(landed,
                    new HarmonyMethod(typeof(DeathTools).GetMethod("LandedPrefix", BindingFlags.Static | BindingFlags.NonPublic)),
                    new HarmonyMethod(typeof(DeathTools).GetMethod("LandedPostfix", BindingFlags.Static | BindingFlags.NonPublic)));
                _log.LogInfo("DeathHooks: landing hook installed (hitReactions:" + (_hitReactions != null) +
                             " animator:" + (_animator != null) + " clamp:" + (_clampInput != null) +
                             " look:" + (_rotationSpeed != null) + " jump:" + (_canJump != null) +
                             " unfreeze:" + (_unfreeze != null) + ").");
            }
            catch (Exception ex)
            {
                _log.LogWarning("DeathHooks: could not hook HandleLanded: " + ex.Message);
            }
        }

        private static void LandedPrefix(object __instance, out int __state)
        {
            __state = _revives;
            try { _jumpLandBefore = _jumpLand != null && (bool)_jumpLand.GetValue(__instance); }
            catch (Exception) { _jumpLandBefore = true; }
        }

        private static void LandedPostfix(object __instance, int __state)
        {
            bool revived = _revives != __state;
            bool armed = _landingArmed && Time.realtimeSinceStartup - _landingArmedAt < 30f;
            _landingArmed = false;

            // HandleLanded sets jumpLand only on the hard-landing branch
            // (the one that plays the stagger), so a false -> true change is
            // a hard landing.
            bool hard = false;
            if (!revived && (NoStagger || armed))
            {
                try { hard = !_jumpLandBefore && _jumpLand != null && (bool)_jumpLand.GetValue(__instance); }
                catch (Exception) { hard = false; }
            }
            if (!revived && !hard) return;
            CancelHardLanding(__instance, revived ? "Death: revived from a fall - hard landing cancelled."
                : NoStagger ? "No stagger: hard landing cancelled."
                : "Landing after a mid-air restore / teleport: stagger cancelled.");
        }

        private static void CancelHardLanding(object __instance, string logLine)
        {
            try
            {
                UndoLanding(__instance);
                _log.LogInfo(logLine);   // log: Death, No stagger, Landing after a mid-air restore / teleport
            }
            catch (Exception ex)
            {
                _log.LogWarning("Death: could not cancel the hard landing: " + ex.Message);
            }
        }

        /// A restore or teleport during a hard landing (T-1063): the player
        /// object survives both, so its frozen input, slow look, lost jump,
        /// lowered arms and pose played on at the spot. EndFall only arms
        /// the *next* landing. Ends it as a revive does, the body to its
        /// idle as well: by now the trigger has started the animation.
        /// Says what it ended, "" when none was under way.
        public static string EndHardLanding(Component fpc)
        {
            if (fpc == null) return "";
            try
            {
                MonoBehaviour body = fpc as MonoBehaviour;
                object rotator = _mainRotator != null ? _mainRotator.GetValue(null) : null;
                bool jumpLand = _jumpLand != null && (bool)_jumpLand.GetValue(fpc);
                bool pending = body != null && body.IsInvoking("resetAnimSpine");
                float look = rotator != null && _rotationSpeed != null ? (float)_rotationSpeed.GetValue(rotator) : StaggerPlan.Look;
                if (!StaggerPlan.Landing(jumpLand, pending, look)) return "";
                UndoLanding(fpc);
                // A glider crash's landing drags for 0.65 s; its Invoke then
                // only switches off what is off.
                DeathSequence.Set(fpc, "enforceHighDrag", false);
                Animator a = _animator != null ? _animator.GetValue(null) as Animator : null;
                if (a != null && a.HasState(0, BodyIdle)) a.CrossFadeInFixedTime(BodyIdle, 0f, 0, 0f);
                return "hard landing ended";
            }
            catch (Exception ex) { return "hard landing not ended (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        private static void UndoLanding(object __instance)
        {
            MonoBehaviour reactions = _hitReactions != null ? _hitReactions.GetValue(null) as MonoBehaviour : null;
            if (reactions != null) reactions.StopCoroutine("doHardfallRoutine");

            // The delayed reset would fade the arms out and in again.
            MonoBehaviour fpc = __instance as MonoBehaviour;
            if (fpc != null) fpc.CancelInvoke("resetAnimSpine");
            // ... and the fade itself, its last 0.5 s (both by name, IL).
            if (fpc != null) fpc.StopCoroutine("smoothEnableSpine");

            Animator a = _animator != null ? _animator.GetValue(null) as Animator : null;
            if (a != null)
            {
                a.ResetTrigger("landHeavyTrigger");
                // smoothEnableSpine's end: layer 4 unless drawing a bow, and 1.
                if (!a.GetBool("drawBowBool")) a.SetLayerWeight(4, 1f);
                a.SetLayerWeight(1, 1f);
            }

            if (_clampInput != null) _clampInput.SetValue(__instance, 1f);
            if (_jumpLand != null) _jumpLand.SetValue(__instance, false);
            if (_jumpCoolDown != null) _jumpCoolDown.SetValue(__instance, false);
            if (_canJump != null) _canJump.SetValue(__instance, true);
            if (reactions != null && _unfreeze != null) _unfreeze.Invoke(reactions, null);

            object rotator = _mainRotator != null ? _mainRotator.GetValue(null) : null;
            if (rotator != null && _rotationSpeed != null) _rotationSpeed.SetValue(rotator, StaggerPlan.Look);
        }

        /// Clears the blood overlay on demand - it builds up after
        /// repeated fall damage.
        public static void ClearBlood()
        {
            try
            {
                if (_bloodAmount != null) _bloodAmount.SetValue(null, BoxedZero);
                if (_bloodRatio != null) _bloodRatio.SetValue(null, BoxedOne);
            }
            catch (Exception) { }
        }

        /// The screen blood as a load gives it: PlayerStats.Awake writes 0
        /// and 1 (IL), but a restore in place keeps the live player, so the
        /// last hit's blood stayed over the spot (T-1063).
        public static string BloodAsLoad()
        {
            try
            {
                float blood = _bloodAmount != null ? (float)_bloodAmount.GetValue(null) : 0f;
                ClearBlood();
                return blood > 0f ? "screen blood cleared (as a load)" : "";
            }
            catch (Exception ex) { return "screen blood not cleared (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        private static FieldInfo _godModeField;

        /// <summary>Writes <c>Cheats.GodMode</c>; false when the field is missing.
        /// The read is Core's (DeathHooks.IsGodMode).</summary>
        public static bool SetGodMode(bool on)
        {
            if (_godModeField == null)
            {
                Type cheats = GameBridge.FindGameType("Cheats");
                if (cheats != null) _godModeField = cheats.GetField("GodMode", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            }
            if (_godModeField == null) return false;
            _godModeField.SetValue(null, on);
            return true;
        }
    }
}
