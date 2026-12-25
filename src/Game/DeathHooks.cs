using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace ForestOverlay.Game
{
    public enum DeathKind
    {
        /// First death in single player: the game knocks you out and you
        /// wake up captured in a cave. Quick-load treats it like any other
        /// death - no current route relies on being captured (author).
        Capture,
        /// A death that ends in GameOver -> TitleScene.
        Real,
        /// Dying in the Megan boss fight wakes you up (EndgameWakeUp).
        BossWake,
        /// Hard survival: the game deletes the save on death, so there is
        /// nothing to quick-load.
        PermaDeath,
        /// Multiplayer - never touched.
        Multiplayer,
    }

    public enum DeathAction { Normal, Revive, QuickLoad, QuickLoadInGame, RestartRun }

    // ------------------------------------------------------------------
    // Intercepts the player's death at the moment it is decided.
    //
    // WHERE DEATH STARTS (IL, PlayerStats):
    //   CheckDeath  - Health <= 0 and not already Dead: swimming ->
    //                 DeathInWater (drowning; always ends in GameOver),
    //                 else Dead = true -> FallDownDead -> ... KillPlayer.
    //                 Reached from Hit and Explosion; returns at once
    //                 under GodMode.
    //   HitShark    - a shark's bite: at Health < 1 it calls DeathInWater
    //                 itself, past CheckDeath (T-1598). DeathInWater(int) has
    //                 these two callers only: CheckDeath hands it 0, a bite 55.
    //   Fell        - Health -= 200; if <= 0, Dead = true -> KillPlayer.
    //                 Sent by name (no IL callers), from fall triggers.
    //   KillPlayer  - DeadTimes++; SP: fighting the boss -> EndgameWakeUp;
    //                 DeadTimes > 1 -> dead cam, Invoke("GameOver", 6);
    //                 else the capture (wake up in a cave).
    //   GameOver    - SceneManager.LoadScene("TitleScene").
    //
    // A prefix on CheckDeath, Fell and DeathInWater (a shark's) asks the module what to do, before
    // any of the death sequence has run:
    //   Normal     - let the game die as usual.
    //   Revive     - practice only: health and blood reset, death skipped;
    //                the module then teleports to the practice spot.
    //   QuickLoad  - call GameOver now (skipping the fall and the 6 s dead
    //                cam); the module then drives the title screen's own
    //                load of the same slot.
    //   QuickLoadInGame - skip the death (health back to full so it cannot
    //                re-trigger before the scene goes), and the module loads
    //                the slot from in game: LevelSerializer.Resume(), the
    //                call LoadSave.Awake makes after the title screen. Skips
    //                the title scene and the first of a menu load's two
    //                game-scene loads. GameOverNow() is the fallback.
    //   RestartRun - run mode (T-0617): the death skipped as for
    //                QuickLoadInGame; the module then has run mode end the
    //                attempt and start the next the way the run started.
    //
    // The prefixes only skip the original when an action is taken (or while
    // a practice spot holds the player: HeldFrame), and never throw into the game.
    // ------------------------------------------------------------------
    public sealed class DeathHooks
    {
        /// Set by the module. Called from inside the game's death check -
        /// keep it cheap and non-throwing.
        public static Func<DeathKind, DeathAction> Decide;

        /// Raised after a revive or a quick-load has been started, for the
        /// module to finish (teleport / drive the title screen).
        public static Action<DeathKind, DeathAction> Handled;

        /// Deaths the game decided since startup (whatever was done about
        /// them), with the last one's kind and action - read by the run
        /// audit log (Modules/RunModeModule.Audit), which keeps its own count.
        public static int Deaths;
        public static DeathKind LastKind;
        public static DeathAction LastAction;

        /// The practice file's side (Game/DeathTools, T-0474), null without
        /// it: Revive performs the practice revive (Decide's Revive is the
        /// game's death when it is null); BodyKept says a death was skipped
        /// with this body kept (its landing cancel); ChainStarted / Forgotten
        /// tell its DeathSequence a game death began / the load forgot it.
        public static Action<object> Revive;
        public static Action BodyKept;
        public static Action ChainStarted;
        public static Action Forgotten;

        /// Noclip, a replay, a load or a held start has the player (the practice file's DeathModule sets it each
        /// frame, and at once as a load begins): nothing
        /// takes health and nothing kills, a fall trigger's Fell and CheckDeath here, the rest in Game/DeathTools.
        public static bool Unharmed;

        /// A practice spot holds the player until the first move (the practice file's run module
        /// stamps the frame while it does; it lapses by itself two frames after the last stamp):
        /// no way to die counts: CheckDeath, Fell and (Game/DeathTools) a shark's bite do nothing. Not the game's god mode, which
        /// puts health to 100 every Update: a spot captured at 40 health must start at 40.
        /// A restore that ended a death stamps it too, until it is through (SavestateModule).
        public static int HeldFrame = -1000;
        public static bool Held() { return Time.frameCount - HeldFrame <= 2; }

        /// The held player's health and its target, or false with no player or member.
        public static bool ReadHealth(out float health, out float target)
        {
            health = 0f; target = 0f;
            try
            {
                object stats = LocalStats();
                if (stats == null || _health == null) return false;
                health = (float)_health.GetValue(stats);
                target = _healthTarget != null ? (float)_healthTarget.GetValue(stats) : health;
                return true;
            }
            catch (Exception) { return false; }
        }

        /// Health and its target raised to these (never lowered); true when a hit was taken back.
        public static bool RaiseHealth(float health, float target)
        {
            try
            {
                object stats = LocalStats();
                if (stats == null || _health == null) return false;
                bool raised = false;
                if ((float)_health.GetValue(stats) < health) { _health.SetValue(stats, health); raised = true; }
                if (_healthTarget != null && (float)_healthTarget.GetValue(stats) < target) { _healthTarget.SetValue(stats, target); raised = true; }
                return raised;
            }
            catch (Exception) { return false; }
        }

        private static object LocalStats()
        {
            UnityEngine.Object u = GameBridge.ReadStaticField("TheForest.Utils.LocalPlayer", "Stats") as UnityEngine.Object;
            return u != null ? u : null;
        }

        private static ManualLogSource _log;

        // The PlayerStats of the last handled death, for GameOverNow().
        private static object _lastStats;

        private static FieldInfo _health;
        private static FieldInfo _healthTarget;
        private static FieldInfo _deadTimes;
        private static FieldInfo _permaDeath;
        private static FieldInfo _bloodAmount;
        private static FieldInfo _bloodRatio;
        private static FieldInfo _animControl;
        private static FieldInfo _swimming;
        private static PropertyInfo _isInEndgame;
        private static FieldInfo _localStats;      // static LocalPlayer.Stats
        private static PropertyInfo _isFightingBoss;
        private static PropertyInfo _boltRunning;
        private static MethodInfo _gameOver;

        private Harmony _harmony;

        public string Status { get; private set; }

        public DeathHooks(ManualLogSource log)
        {
            _log = log;
            Status = "not installed";
        }

        public void Install(string harmonyId)
        {
            Type stats = GameBridge.FindGameType("PlayerStats");
            if (stats == null) { Status = "PlayerStats not found"; _log.LogWarning("DeathHooks: " + Status); return; }

            BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            BindingFlags stat = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            _health = stats.GetField("Health", inst);
            _healthTarget = stats.GetField("HealthTarget", inst);
            _deadTimes = stats.GetField("DeadTimes", inst);
            _gameOver = stats.GetMethod("GameOver", inst, null, Type.EmptyTypes, null);
            _isFightingBoss = stats.GetProperty("IsFightingBoss", inst);

            Type cheats = GameBridge.FindGameType("Cheats");
            if (cheats != null) _permaDeath = cheats.GetField("PermaDeath", stat);

            Type bleed = GameBridge.FindGameType("BleedBehavior");
            if (bleed != null)
            {
                _bloodAmount = bleed.GetField("BloodAmount", stat);
                _bloodRatio = bleed.GetField("BloodReductionRatio", stat);
            }

            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            if (local != null)
            {
                _animControl = local.GetField("AnimControl", stat);
                _isInEndgame = local.GetProperty("IsInEndgame", stat);
                _localStats = local.GetField("Stats", stat);
            }

            Type anim = GameBridge.FindGameType("playerAnimatorControl");
            if (anim != null) _swimming = anim.GetField("swimming", inst);

            // BoltNetwork lives in another assembly (bolt); search them all.
            Type bolt = FindAnyType("BoltNetwork");
            if (bolt != null) _boltRunning = bolt.GetProperty("isRunning", stat);

            if (_health == null || _deadTimes == null)
            {
                Status = "PlayerStats.Health/DeadTimes not found";
                _log.LogWarning("DeathHooks: " + Status);
                return;
            }

            try
            {
                _harmony = new Harmony(harmonyId + ".deaths");
                int n = 0;
                n += Patch(stats, "CheckDeath", "CheckDeathPrefix");
                n += Patch(stats, "Fell", "FellPrefix");
                n += Patch(stats, "DeathInWater", "DeathInWaterPrefix");
                Status = n + "/3 death hooks" + (_gameOver == null ? ", no GameOver - quick-load off" : "");
            }
            catch (Exception ex)
            {
                Status = "Harmony unavailable: " + ex.Message;
            }

            _log.LogInfo("DeathHooks: " + Status + ".");
        }

        private int Patch(Type t, string method, string prefix)
        {
            MethodInfo target = t.GetMethod(method, BindingFlags.Instance | BindingFlags.Public |
                                                    BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (target == null)
            {
                _log.LogWarning("DeathHooks: PlayerStats." + method + " not found.");
                return 0;
            }

            try
            {
                _harmony.Patch(target, new HarmonyMethod(typeof(DeathHooks).GetMethod(prefix,
                    BindingFlags.Static | BindingFlags.NonPublic)));
                return 1;
            }
            catch (Exception ex)
            {
                _log.LogWarning("DeathHooks: could not hook " + method + ": " + ex.Message);
                return 0;
            }
        }

        // ------------------------------------------------------------------
        // Prefixes. Return true to let the game run its own method.

        private static bool CheckDeathPrefix(object __instance)
        {
            if (Held()) return false;
            try
            {
                float health = (float)_health.GetValue(__instance);
                if (health > 0f) return true;
                if (IsDead(__instance)) return true;
                if (GodMode()) return true;
                if (Unharmed) return false;
                if (Dying(__instance)) return true;

                // Drowning is always a real death (DeathInWater ->
                // KillMeFast -> GameOver), whatever DeadTimes says.
                return Handle(__instance, IsSwimming() ? ClassifyRealOnly() : Classify(__instance));
            }
            catch (Exception) { return true; }
        }

        // __0: the bite's damage; 0 = from CheckDeath, whose prefix has asked already.
        private static bool DeathInWaterPrefix(object __instance, int __0)
        {
            if (__0 == 0) return true;
            try
            {
                if (IsDead(__instance) || Dying(__instance)) return true;
                return Handle(__instance, ClassifyRealOnly());
            }
            catch (Exception) { return true; }
        }

        private static bool FellPrefix(object __instance)
        {
            if (Unharmed || Held()) return false;
            try
            {
                float health = (float)_health.GetValue(__instance);
                if (health - 200f > 0f) return true;
                if (IsDead(__instance) || Dying(__instance)) return true;

                return Handle(__instance, Classify(__instance));
            }
            catch (Exception) { return true; }
        }

        private static bool Handle(object stats, DeathKind kind)
        {
            if (Decide == null) { if (ChainStarted != null) ChainStarted(); return true; }

            DeathAction action = Decide(kind);
            // The revive is the practice file's: without it the game dies.
            if (action == DeathAction.Revive && Revive == null) action = DeathAction.Normal;
            Deaths++;
            LastKind = kind;
            LastAction = action == DeathAction.QuickLoad && _gameOver == null ? DeathAction.Normal : action;
            if (action == DeathAction.Revive)
            {
                Revive(stats);
            }
            else if (action == DeathAction.QuickLoad && _gameOver != null)
            {
                _log.LogInfo("Death (" + kind + "): quick-loading.");
                _gameOver.Invoke(stats, null);
            }
            else if (action == DeathAction.QuickLoadInGame || action == DeathAction.RestartRun)
            {
                if (action == DeathAction.RestartRun) _log.LogInfo("Death (" + kind + "): restarting the run's attempt.");
                else _log.LogInfo("Death (" + kind + "): quick-loading without the menu.");
                _lastStats = stats;
                // A reload in place keeps this body, so a fall death's hard
                // landing is cancelled as a revive's is (the practice file's).
                RestoreHealth(stats);
                if (BodyKept != null) BodyKept();
            }
            else
            {
                // The game's own death: a restore during it ends it (the practice file's DeathSequence).
                if (ChainStarted != null) ChainStarted();
                return true;
            }

            if (Handled != null) Handled(kind, action);
            return false;
        }

        // Full health and a clean screen - the values PlayerStats.Awake
        // starts with: an in-game quick-load's skipped death, and the
        // practice revive (Game/DeathTools). The teleport is the module's job.
        public static void RestoreHealth(object stats)
        {
            _health.SetValue(stats, 100f);
            if (_healthTarget != null) _healthTarget.SetValue(stats, 100f);
            if (_bloodAmount != null) _bloodAmount.SetValue(null, 0f);
            if (_bloodRatio != null) _bloodRatio.SetValue(null, 1f);
        }

        /// The menu path, for when an in-game quick-load could not start:
        /// GameOver on the stats of the death that was skipped.
        public static bool GameOverNow()
        {
            if (_gameOver == null || _lastStats == null) return false;
            try
            {
                UnityEngine.Object o = _lastStats as UnityEngine.Object;
                if (o != null && o == null) return false;   // scene already gone
                _gameOver.Invoke(_lastStats, null);
                return true;
            }
            catch (Exception) { return false; }
        }

        /// Called when a load finishes: the skipped death's stats belong to
        /// the destroyed world by then (a holder the memory census listed).
        public static void ForgetDeath()
        {
            _lastStats = null;
            if (Forgotten != null) Forgotten();
        }

        // ------------------------------------------------------------------
        // Mirrors KillPlayer's branches, evaluated before it runs: DeadTimes
        // is incremented inside KillPlayer, so "> 1 after" is ">= 1 now".
        private static DeathKind Classify(object stats)
        {
            if (Multiplayer()) return DeathKind.Multiplayer;
            if (InBossFight(stats)) return DeathKind.BossWake;

            int deadTimes = (int)_deadTimes.GetValue(stats);
            if (deadTimes < 1) return DeathKind.Capture;

            return PermaDeath() ? DeathKind.PermaDeath : DeathKind.Real;
        }

        private static DeathKind ClassifyRealOnly()
        {
            if (Multiplayer()) return DeathKind.Multiplayer;
            return PermaDeath() ? DeathKind.PermaDeath : DeathKind.Real;
        }

        private static bool IsDead(object stats)
        {
            FieldInfo dead = stats.GetType().GetField("Dead", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return dead != null && (bool)dead.GetValue(stats);
        }

        // A death in the water leaves Dead unset in single player, and every hit until the
        // title came here as another death (35 for one drowning, T-1602): KillMeFast is due
        // 7 s after it, GameOver 6 s after that. A restore calls both off (DeathSequence).
        private static bool Dying(object stats)
        {
            MonoBehaviour body = stats as MonoBehaviour;
            return body != null && (body.IsInvoking("KillMeFast") || body.IsInvoking("GameOver"));
        }

        private static FieldInfo _godModeField;

        private static FieldInfo GodModeField()
        {
            if (_godModeField != null) return _godModeField;
            Type cheats = GameBridge.FindGameType("Cheats");
            if (cheats == null) return null;
            _godModeField = cheats.GetField("GodMode", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return _godModeField;
        }

        private static bool GodMode()
        {
            FieldInfo f = GodModeField();
            return f != null && (bool)f.GetValue(null);
        }

        /// <summary>The game's own <c>Cheats.GodMode</c> (console <c>_godmode</c>).
        /// False when the field is missing.</summary>
        public static bool IsGodMode() { return GodMode(); }

        private static bool PermaDeath()
        {
            return _permaDeath != null && (bool)_permaDeath.GetValue(null);
        }

        private static bool Multiplayer()
        {
            try { return _boltRunning != null && (bool)_boltRunning.GetValue(null, null); }
            catch (Exception) { return false; }
        }

        private static bool InBossFight(object stats)
        {
            try
            {
                bool endgame = _isInEndgame != null && (bool)_isInEndgame.GetValue(null, null);
                if (!endgame) return false;
                return _isFightingBoss != null && (bool)_isFightingBoss.GetValue(stats, null);
            }
            catch (Exception) { return false; }
        }

        private static bool IsSwimming()
        {
            try
            {
                if (_animControl == null || _swimming == null) return false;
                object anim = _animControl.GetValue(null);
                return anim != null && (bool)_swimming.GetValue(anim);
            }
            catch (Exception) { return false; }
        }

        private static Type FindAnyType(string name)
        {
            Assembly[] all = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < all.Length; i++)
            {
                try
                {
                    Type t = all[i].GetType(name, false);
                    if (t != null) return t;
                }
                catch (Exception) { }
            }
            return null;
        }

        public void Uninstall()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); }
            catch (Exception) { }
        }
    }
}
