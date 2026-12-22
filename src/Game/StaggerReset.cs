using System;
using System.Reflection;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A stagger in progress, ended on a Quick load, a kept restart or a
    // teleport (user, 2026-12-22: "the stagger animation/effects carry
    // over from a quick load"; T-1063). A Full load builds a new player;
    // these keep the live one, so what is running on it runs on.
    //
    // WHAT RUNS (IL; docs/game-notes.md *The other staggers*):
    //   hard landing  DeathTools.EndHardLanding (1.5 s).
    //   knockback     PlayerStats.Explosion (< 15 m): the damage FSM's
    //                 gotHitFall (3.45 s, walk speeds 1.2 until it ends),
    //                 `knockBackTrigger`, and playerHitReactions
    //                 .enableExplodeCamera - a push of 8 m/s a frame for
    //                 0.5 s, then until the full-body layer leaves its
    //                 `explode` state: the rotators and the controller off,
    //                 root motion on, the camera locked to the head. All
    //                 put back only at the coroutine's end, so stopping it
    //                 means writing that end here.
    //   hit           the damage FSM's gotHit (0.4 s); the arms' side is
    //                 the control FSM's, cut by AnimReset.Cancel.
    //   view shake    three clips on playerHitReactions.camAnimation.
    //
    // Runs BEFORE AnimReset.Cancel: that one blends the full-body layer
    // back to its rest and ends the control FSM's hit state.
    //
    // THE FULL-BODY LAYER (PC tester and user, 2026-12-22: after a blast and
    // a restart the spear hung below the view until the next attack).
    // playerAnimatorControl.Update writes that layer's weight to 1 every
    // frame its state is tagged `explode` (IL) - AnimReset's 0.1 s blend
    // included - and only the coroutine's end fades it out. So the 0 is
    // written by Tick, once the state is left.
    // ------------------------------------------------------------------
    public static class StaggerReset
    {
        private static readonly int ExplodeTag = Animator.StringToHash("explode");
        private const int FullBody = 2;
        private static int _lower;   // frames left to write the layer's 0

        /// Every frame (PracticeModule.Tick).
        public static void Tick()
        {
            if (_lower <= 0) return;
            Animator an = AnimReader.PlayerAnimator();
            if (an == null || an.layerCount <= FullBody) { _lower = 0; return; }
            bool exploding = an.GetCurrentAnimatorStateInfo(FullBody).tagHash == ExplodeTag;
            if (!exploding) an.SetLayerWeight(FullBody, 0f);
            _lower = Data.StaggerPlan.LowerLeft(_lower, exploding);
        }

        private static readonly string[] Shakes = { "explodeShake", "camShake1", "camShake2" };

        /// Says what it ended, "" when no stagger was under way.
        public static string End(Component fpc)
        {
            string did = DeathTools.EndHardLanding(fpc);
            try
            {
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                if (local == null) return did;
                MonoBehaviour reactions = DeathSequence.Static(local, "HitReactions") as MonoBehaviour;
                MonoBehaviour stats = DeathSequence.Static(local, "Stats") as MonoBehaviour;
                if (reactions == null || stats == null) return did;

                if (Knockback(local, reactions, stats)) did = Join(did, "knockback ended");
                if (DamageState(stats)) did = Join(did, "hit reaction ended");
                // The swing's own freeze as well: the restart cuts the swing.
                object walk = fpc != null ? DeathSequence.Get(fpc, "walkSpeed") : null;
                if (walk is float && Data.StaggerPlan.Frozen((float)walk))
                {
                    DeathSequence.Call(reactions, "disableControllerFreeze");
                    did = Join(did, "walk speed back");
                }
                if (EndShake(reactions)) did = Join(did, "view shake ended");
            }
            catch (Exception ex) { did = Join(did, "stagger not ended (" + (ex.InnerException ?? ex).Message + ")"); }
            return did;
        }

        private static string Join(string a, string b) { return a.Length > 0 ? a + ", " + b : b; }

        private static bool Knockback(Type local, MonoBehaviour reactions, MonoBehaviour stats)
        {
            // Another blast hurts at once: a load has no 2.2 s wait.
            stats.CancelInvoke("resetExplosion");
            DeathSequence.Set(stats, "isExplode", false);

            object anim = DeathSequence.Static(local, "AnimControl");
            if (anim == null || !DeathSequence.IsTrue(DeathSequence.Get(anim, "knockedDown"))) return false;

            // By all, not by name: the FSM starts it, and which overload it
            // uses is not in the IL read. Its others are the hard landing's
            // (ended above), the slow speeds and pushes of a hit, short
            // waits with nothing to put back, and a co-op renderer refresh.
            reactions.StopAllCoroutines();

            // enableExplodeCamera's last block, in its order.
            Animator an = DeathSequence.Static(local, "Animator") as Animator;
            if (an != null)
            {
                an.ResetTrigger("knockBackTrigger");
                an.SetInteger("knockBackInt", 0);
                if (an.layerCount > 4) an.SetLayerWeight(4, 1f);
                _lower = Data.StaggerPlan.LowerFrames;
            }
            DeathSequence.Set(anim, "knockedDown", false);
            object head = DeathSequence.Static(local, "CamFollowHead");
            if (head != null)
            {
                DeathSequence.Set(head, "lockYCam", false);
                DeathSequence.Set(head, "smoothLock", false);
                Component c = head as Component;
                if (c != null) c.transform.localEulerAngles = Vector3.zero;
            }
            object fp = DeathSequence.Static(local, "FpCharacter");
            object main = DeathSequence.Static(local, "MainRotator");
            if (main != null)
            {
                // The blast turned the body: its yaw is the new base. Not
                // the camera's - that would zero the pitch (GameBridge,
                // *Look angles*).
                DeathSequence.Set(main, "resetOriginalRotation", true);
                DeathSequence.Set(main, "rotationRange", new Vector2(0f, 999f));
                DeathSequence.Enable(main, true);
            }
            object cam = DeathSequence.Static(local, "CamRotator");
            if (cam != null)
            {
                object range = fp != null ? DeathSequence.Get(fp, "minCamRotationRange") : null;
                if (range is float) DeathSequence.Set(cam, "rotationRange", new Vector2((float)range, 0f));
                DeathSequence.Set(cam, "stopInput", false);
                DeathSequence.Enable(cam, true);
            }
            if (fp != null)
            {
                DeathSequence.Enable(fp, true);
                DeathSequence.Set(fp, "CanJump", true);
                object inv = DeathSequence.Static(local, "Inventory");
                if (inv == null || Convert.ToString(DeathSequence.Get(inv, "CurrentView")) != "Pause") DeathSequence.Set(fp, "Locked", false);
            }
            DeathSequence.Set(anim, "useRootMotion", false);
            Rigidbody body = DeathSequence.Static(local, "Rigidbody") as Rigidbody;
            if (body != null)
            {
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                // The pushes: those already given are velocity, those since
                // the last physics step wait in the body (hundreds of m/s
                // after the pause menu, game-notes *Bomb boost*), and
                // zeroing the velocity leaves them. PhysX's putToSleep
                // clears applied forces and velocity.
                body.velocity = Vector3.zero;
                if (!body.isKinematic) { body.Sleep(); body.WakeUp(); }
            }
            return true;
        }

        // Every state of a hit goes on by FINISHED: to resetHit, which puts
        // the walk speeds back and waits for the next hit. Left alone it
        // would do that seconds into the attempt, deaf to a blast till then.
        private static bool DamageState(MonoBehaviour stats)
        {
            object fsm = DeathSequence.Get(stats, "pmDamage");
            if (fsm == null) return false;
            bool did = false;
            for (int i = 0; i < 2 && Data.StaggerPlan.HitState(DeathSequence.Get(fsm, "ActiveStateName") as string); i++)
            {
                DeathSequence.Call(fsm, "SendEvent", "FINISHED");
                did = true;
            }
            return did;
        }

        // To its last frame, where the clip stops by itself: Stop() would
        // leave the view tilted as it stood.
        private static bool EndShake(MonoBehaviour reactions)
        {
            Animation cam = DeathSequence.Get(reactions, "camAnimation") as Animation;
            if (cam == null) return false;
            bool did = false;
            for (int i = 0; i < Shakes.Length; i++)
            {
                if (!cam.IsPlaying(Shakes[i])) continue;
                AnimationState s = cam[Shakes[i]];
                if (s == null) continue;
                s.normalizedTime = 1f;
                did = true;
            }
            return did;
        }
    }
}
