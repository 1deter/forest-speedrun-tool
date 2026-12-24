using System;
using System.Reflection;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Ends the walk through a cave door before the overlay moves the player
    // (I-1170, T-2230).
    //
    // WHY (IL, playerEnterCaveAction/<doCave>c__Iterator0::MoveNext;
    // game-notes *The walk through a cave door*): Take at a crawl, climb or
    // swim entrance starts a coroutine that has the player for some
    // seconds. It makes them a child of the entrance (`posGo`), sends
    // InACave / NotInACave 1.5 s in (swim: 3 s), and holds the body to the
    // animation. Nothing stops it: a Quick load 1 s in wrote the saved
    // position as a LOCAL one under the entrance, 600 m off, and one at
    // 0.6 s was put in cave state afterwards.
    //
    // WHAT: the coroutine is stopped and its own last block run once by
    // hand: at $PC 5 with both kept animator states not tagged `enterCave`,
    // MoveNext goes straight to the let-go (IL_0733) - parent, colliders,
    // rigidbody, look, FSM lock, loading line, `enteringACave` - and
    // returns false. No InACave is sent on the way. What the block leaves
    // to the walk's normal end is done here: `enterCaveInt`, the pose, the
    // swim's layer weights, the cave mouths' black. The caller sets the
    // cave state and the place after.
    // ------------------------------------------------------------------
    public static class CaveDoorWalk
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const int InTheWalk = 5;      // $PC of the loop whose end is the let-go
        private static readonly int BodyIdle = Animator.StringToHash("Base Layer.idle");

        /// A cave door is walking the player through now.
        public static bool On { get { return Action(MoveWatch.CaveWalk) != null; } }

        /// The walk under way is a crawl or climb, not a swim's: the player stood at the door, and it
        /// put the weapon away into the inventory's memory as it began.
        public static bool OnFoot
        {
            get
            {
                MonoBehaviour a = Action(MoveWatch.CaveWalk);
                return a != null && !DeathSequence.IsTrue(DeathSequence.Get(a, "swimCave"));
            }
        }

        /// Where the walk under way began: the door, on the side the player was. False = no walk.
        public static bool From(out Vector3 at, out Quaternion rotation)
        {
            at = Vector3.zero;
            rotation = Quaternion.identity;
            try
            {
                object walk = MoveWatch.CaveWalk;
                if (Action(walk) == null) return false;
                GameObject door = DeathSequence.Get(walk, "posGo") as GameObject;
                if (door == null) return false;
                at = door.transform.position;
                rotation = door.transform.rotation;
                return true;
            }
            catch (Exception) { return false; }
        }

        /// Before anything else that moves the player or sets the cave state. Says so; "" when no
        /// walk was on.
        public static string End(GameBridge bridge)
        {
            object walk = MoveWatch.CaveWalk;
            if (walk == null) return "";
            MonoBehaviour action = Action(walk);
            MoveWatch.DropCaveWalk();
            if (action == null) return "";   // a load took the player it had
            try
            {
                Type it = walk.GetType();
                FieldInfo pc = it.GetField("$PC", Any);
                FieldInfo layer2 = it.GetField("<layer2>__0", Any);
                FieldInfo layer0 = action.GetType().GetField("layer0", Any);
                MethodInfo step = it.GetMethod("MoveNext", Any);
                if (pc == null || layer2 == null || layer0 == null || step == null) return "cave door: its walk could not be ended (game changed)";

                bool swim = DeathSequence.IsTrue(DeathSequence.Get(action, "swimCave"));
                action.StopAllCoroutines();   // the walk, and in a swim its layer fade
                layer0.SetValue(action, default(AnimatorStateInfo));
                layer2.SetValue(walk, default(AnimatorStateInfo));
                pc.SetValue(walk, InTheWalk);
                bool more = (bool)step.Invoke(walk, null);

                action.CancelInvoke("resetCaveParams");
                DeathSequence.Call(action, "resetCaveParams");
                Pose(swim);
                if (DeathSequence.IsTrue(DeathSequence.Get(action, "timmyCutscene"))) StopTimmy();
                if (swim) LeaveSwimDoor(action, DeathSequence.IsTrue(DeathSequence.Get(walk, "enter")));
                Mouths(bridge, DeathSequence.Get(walk, "posGo") as GameObject);
                return more ? "cave door: its walk did not let go" : "ended the walk through the cave door";
            }
            catch (Exception ex) { return "cave door: ending its walk failed (" + (ex.InnerException ?? ex).Message + ")"; }
        }

        // The body out of the crawl at once: it would play on at the new
        // place, and a door does not open while it does (activateCave.Update).
        private static void Pose(bool swim)
        {
            Animator an = AnimReader.PlayerAnimator();
            if (an == null) return;
            // The let-go gives the arms and the spine back only on land.
            if (swim)
                for (int l = 1; l < an.layerCount && l <= 4; l++) an.SetLayerWeight(l, MoveWatch.CaveWeight(l));
            if (an.HasState(0, BodyIdle)) an.CrossFadeInFixedTime(BodyIdle, 0f, 0, 0f);
        }

        // The goodbye's own animation, which the walk asks for before that cutscene has the player.
        private static void StopTimmy()
        {
            Animator an = AnimReader.PlayerAnimator();
            if (an != null) an.SetBool("goodbyeTimmy", false);
        }

        // Two things the start of a swim's walk sets and its end leaves: the camera's
        // lock, and the ocean ignored inside (back to the side the player was on).
        private static void LeaveSwimDoor(object action, bool goingIn)
        {
            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            object head = DeathSequence.Static(local, "CamFollowHead");
            if (head != null) DeathSequence.Set(head, "smoothLock", false);
            object water = DeathSequence.Static(local, "Buoyancy");
            if (water != null && DeathSequence.IsTrue(DeathSequence.Get(action, "ignoreOceanTriggersOnEntry")))
                DeathSequence.Set(water, "ignoreOceanTriggers", !goingIn);
        }

        // The entrance switches the black in every cave mouth over a few
        // frames, on itself: stopped, and set as the cave state has it.
        private static void Mouths(GameBridge bridge, GameObject posGo)
        {
            Type t = GameBridge.FindGameType("activateCave");
            if (t == null || posGo == null) return;
            FieldInfo enter = t.GetField("enterPos", Any), exit = t.GetField("exitPos", Any);
            if (enter == null || exit == null) return;
            UnityEngine.Object[] doors = UnityEngine.Object.FindObjectsOfType(t);
            for (int i = 0; i < doors.Length; i++)
            {
                MonoBehaviour door = doors[i] as MonoBehaviour;
                if (door == null) continue;
                if (ReferenceEquals(enter.GetValue(door), posGo) || ReferenceEquals(exit.GetValue(door), posGo)) door.StopAllCoroutines();
            }
            bridge.MouthsAsState();
        }

        private static MonoBehaviour Action(object walk)
        {
            if (walk == null) return null;
            MonoBehaviour a = DeathSequence.Get(walk, "$this") as MonoBehaviour;
            return a != null ? a : null;   // Unity's null too: gone with its scene
        }
    }
}
