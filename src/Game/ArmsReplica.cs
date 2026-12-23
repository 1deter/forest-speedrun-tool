using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // A copy of the player's body (player_BASE) with nothing but its
    // animator, renderers and lights, posed from recorded animator state -
    // the first-person replay's arms (T-0387) and, seen from outside with its
    // head and hair (Look, Game/FigureLook), the ghost's figure (T-0979).
    //
    // WHY a copy and not the player: the live player's animator and arms
    // are never touched by a replay. WHY under an inactive holder: the
    // copy carries ~every player script (playerScriptSetup, PlayMaker
    // FSMs, the camera and its image effects, ...); instantiated as a
    // child of an inactive object none of them gets Awake / OnEnable, so
    // they are destroyed before they could register themselves as the
    // LocalPlayer. Only then is the holder switched on.
    //
    // The copy's animator shares the live one's controller (the same
    // AnimatorOverrideController instance) and avatar, so a recorded
    // state hash plays the same clip. Posing (PoseLayers): per layer
    // SetLayerWeight + Play(hash, layer, normalizedTime) + the blend-tree
    // floats, and a crossfade replayed as one (CrossFade), with
    // speed 0 between poses so the animator never runs on by itself.
    // ------------------------------------------------------------------
    public sealed class ArmsReplica
    {
        public GameObject Holder;   // stands in for "player" (the recorded position)
        public GameObject Body;     // the copy of player_BASE
        public Animator Anim;
        public Transform Head;      // the copy of camFollowHead.headJnt (camFollowGo)
        public int Renderers;
        public int Stripped;
        public int Left;
        public float BuildMs;
        public Vector3 CamOffset;   // the view camera from Head, in the camera's frame
        public readonly FigureLook Look = new FigureLook();   // first person or from outside, opacity, its lights
        public HeldUpgradesCopy Upgrades;   // the runner's feathers and teeth on the weapons (T-1189)
        public BodyLookCopy Dress;  // the runner's clothes, armour and blood instead of the watcher's (T-1184)
        public HeldViewCopy View;   // the map's squares, the film, the held things' own animations (T-1218)
        public HandBookCopy Book;   // the survival book while it opens and closes (T-1193)
        public HeldFxCopy Fx;       // the held things' flames and lights as the run had them (T-1183)

        /// False once a scene load took the copy (it lives in the active scene).
        public bool Alive { get { return Holder != null && Anim != null; } }

        /// Where the first-person camera goes for a look `look`: the copy's
        /// head joint as the game's camera follows the live one. Call after
        /// PoseLayers so the head is this frame's.
        public Vector3 EyeAt(Quaternion look)
        {
            return EyeAt(look, CamOffset);
        }

        /// The same with the camera `offset` from the head, in its own frame.
        public Vector3 EyeAt(Quaternion look, Vector3 offset)
        {
            return Head != null ? Head.position + look * offset : (Holder != null ? Holder.transform.position : Vector3.zero);
        }

        /// Off = the whole copy inactive: it costs nothing, and its animator
        /// starts over when it comes back.
        public void Show(bool on)
        {
            if (!on && Fx != null) Fx.Quiet();
            if (!on && View != null) View.Quiet();
            if (Holder != null && Holder.activeSelf != on) Holder.SetActive(on);
        }

        /// Null (and `why`) when the player or its animator is not there.
        public static ArmsReplica Build(ManualLogSource log, out string why)
        {
            why = null;
            Animator live = AnimReader.PlayerAnimator();
            if (live == null) { why = "no player animator"; return null; }
            float t0 = Time.realtimeSinceStartup;

            GameObject holder = new GameObject("ForestOverlay_ArmsReplica");
            holder.SetActive(false);
            GameObject src = live.gameObject;
            GameObject body = UnityEngine.Object.Instantiate(src, holder.transform) as GameObject;
            if (body == null) { UnityEngine.Object.Destroy(holder); why = "copy failed"; return null; }
            body.name = src.name;

            ArmsReplica r = new ArmsReplica();
            r.Holder = holder;
            r.Body = body;
            // Where player_BASE hangs under the player (game-notes). Not the live
            // one's place now: a hit, a climb or a knock-out tilts that.
            body.transform.localPosition = new Vector3(0f, -ForestOverlay.Data.GhostBody.FeetBelow, 0f);
            body.transform.localRotation = Quaternion.identity;
            r.Stripped = Strip(body);
            r.Left = Remaining(body);
            if (r.Left > 0)
            {
                // A script left on would wake with the copy as a second player.
                UnityEngine.Object.Destroy(holder);
                why = r.Left + " components could not be removed";
                if (log != null) log.LogWarning("Arms replica: not built, " + why + ".");
                return null;
            }
            CopyPropertyBlocks(src, body);
            PlayerBodyHide.ShowOnCopy(src, body);
            r.MapHeld(src.transform, body.transform);
            r.FindLeftHand(src.transform, body.transform, log);
            r.Fx = new HeldFxCopy(r.Look, log);
            r.Fx.Rest(src, body);
            r.FindLamp(src.transform, body.transform, log);
            r.Dress = new BodyLookCopy(r.Look, log);
            r.Upgrades = new HeldUpgradesCopy(r.Look, log);
            r.View = new HeldViewCopy(log);
            r.Book = new HandBookCopy(src.transform, body.transform, r.Look, log);
            r.Look.Add(body);
            r.Anim = body.GetComponent<Animator>();
            r.Renderers = body.GetComponentsInChildren<Renderer>(true).Length;

            // The head the game's camera follows (camFollowHead.headJnt),
            // found by its path under player_BASE in the copy.
            Transform liveHead = HeadJoint();
            if (liveHead != null)
            {
                string rel = RelativePath(src.transform, liveHead);
                if (rel != null) r.Head = rel.Length == 0 ? body.transform : body.transform.Find(rel);
                // The view camera's place from that joint, in the camera's
                // own frame (0.05 m behind it: camFollowHead.offsetZ).
                // Measured 0.050 m; a camera flown away (freecam, the replay
                // camera already on) gives the default.
                r.CamOffset = new Vector3(0f, 0f, -0.05f);
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 off = Quaternion.Inverse(cam.transform.rotation) * (cam.transform.position - liveHead.position);
                    if (off.magnitude < 0.3f) r.CamOffset = off;
                }
            }

            if (r.Anim != null)
            {
                r.Anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                r.Anim.applyRootMotion = false;
                r.Anim.speed = 0f;
            }
            holder.SetActive(true);
            r.BuildMs = (Time.realtimeSinceStartup - t0) * 1000f;
            if (log != null)
                log.LogInfo("Arms replica: built in " + r.BuildMs.ToString("0.0") + " ms, " + r.Stripped +
                            " components stripped (" + r.Left + " left), " + r.Renderers + " renderers, " + r.HeldCount + " held models" + (r.Shared.Count > 0 ? " (one for several items: " + string.Join(", ", r.Shared.ToArray()) + ")" : "") + ", head " + (r.Head != null ? r.Head.name : "not found") + ".");
            return r;
        }

        /// Where the run drew the body (ReplayCamera's GhostPose.Body, as a player position) and its yaw (the "player" transform;
        /// player_BASE keeps its local offset under the holder).
        public void Place(Vector3 playerPos, float yaw)
        {
            if (Holder == null) return;
            Holder.transform.position = playerPos;
            Holder.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// How far each pose is played into: the layers start this long
        /// before their recorded times and one Update of it lands them there.
        public const float Step = 0.001f;

        /// The recorded pose (AnimTrack.PoseAt) shown now. Each layer is
        /// played from Step before its recorded time; a layer in a crossfade
        /// plays its source state and gets CrossFade to the next one with a
        /// duration that makes Step land on the recorded progress. Everything
        /// in normalized time by the copy's own state length, read at speed 1:
        /// a recorded length has the live animator's speed in it, and a fade
        /// in seconds made from it was up to 43 cm off at speed 1.2 (T-1080,
        /// live on a cannibal; at speed 0 the length reads as infinite);
        /// then one Update(Step) at speed 1. WHY not Play + Update(0) alone:
        /// a crossfade is two clips blended and Play shows one, so the arms
        /// snapped halfway through it (measured against the live arms:
        /// tasks/notes/T-0387.md).
        public void PoseLayers(ForestOverlay.Data.AnimLayerState[] layers, int[] floatHashes, float[] floats)
        {
            if (Anim == null) return;
            Pose(Anim, layers, floatHashes, floats);
            LeftHand(layers);
        }

        /// The same for any copy's animator: an enemy's or an animal's too (Game/ActorReplica).
        public static void Pose(Animator anim, ForestOverlay.Data.AnimLayerState[] layers, int[] floatHashes, float[] floats)
        {
            if (anim == null) return;
            int n = Math.Min(layers.Length, anim.layerCount);
            bool fade = false;
            for (int l = 0; l < n; l++)
            {
                ForestOverlay.Data.AnimLayerState s = layers[l];
                // Hash 0 = the layer was off in the recording.
                if (s.Hash == 0) { if (l > 0) anim.SetLayerWeight(l, 0f); continue; }
                if (l > 0) anim.SetLayerWeight(l, s.Weight);
                anim.Play(s.Hash, l, s.Time - Step * s.Rate);
                if (s.Next != 0) fade = true;
            }
            int nf = Math.Min(floatHashes.Length, floats.Length);
            for (int k = 0; k < nf; k++) anim.SetFloat(floatHashes[k], floats[k]);
            anim.speed = 1f;
            anim.Update(0f);
            if (fade)
                for (int l = 0; l < n; l++)
                {
                    ForestOverlay.Data.AnimLayerState s = layers[l];
                    if (s.Hash == 0 || s.Next == 0) continue;
                    float p = Mathf.Clamp(s.P, 0.01f, 0.999f);
                    float len = Mathf.Max(0.01f, anim.GetCurrentAnimatorStateInfo(l).length);
                    anim.CrossFade(s.Next, Step / p / len, l, s.NextTime - Step * s.NextRate);
                }
            anim.Update(Step);
            anim.speed = 0f;
        }

        // What the left hand holds hangs under one object (leftHandHeld) the
        // game itself switches: off while the left arm's layer idles or fades
        // to idling, on otherwise (playerAnimatorControl.Update, IL 0000-00c2). Copied
        // once, it kept whatever it was at that moment: every run with a
        // lighter showed a raised empty fist (T-0977, live 2026-12-22: 89e244a2,
        // tasks/notes/pc-2026-12-22n-tester2/run.md).
        private const int LeftArmLayer = 3;
        private Transform _leftHeld;
        private int _idleTag;

        private void LeftHand(ForestOverlay.Data.AnimLayerState[] layers)
        {
            if (_leftHeld == null || Anim.layerCount <= LeftArmLayer) return;
            // A layer that was off in the recording has no state to go by, so
            // the holder is on and the recorded slots alone say what shows (SetHeld).
            // Only the recorded states count: the copy's controller also starts
            // fades of its own (its parameters are not the run's), and one to
            // idling hid run 527's lighter all along (live 2026-12-22, 11634c05).
            bool on = true;
            if (layers.Length > LeftArmLayer && layers[LeftArmLayer].Hash != 0)
            {
                ForestOverlay.Data.AnimLayerState s = layers[LeftArmLayer];
                AnimatorStateInfo now = Anim.GetCurrentAnimatorStateInfo(LeftArmLayer);
                if (now.fullPathHash == s.Hash && now.tagHash == _idleTag) on = false;
                else if (s.Next != 0 && Anim.IsInTransition(LeftArmLayer))
                {
                    AnimatorStateInfo next = Anim.GetNextAnimatorStateInfo(LeftArmLayer);
                    if (next.fullPathHash == s.Next && next.tagHash == _idleTag) on = false;
                }
            }
            if (_leftHeld.gameObject.activeSelf != on) _leftHeld.gameObject.SetActive(on);
        }

        private void FindLeftHand(Transform srcRoot, Transform copyRoot, ManualLogSource log)
        {
            try
            {
                const BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                object setup = local == null ? null : local.GetField("ScriptSetup").GetValue(null);
                object control = local == null ? null : local.GetField("AnimControl").GetValue(null);
                Transform held = setup == null ? null : setup.GetType().GetField("leftHandHeld", f).GetValue(setup) as Transform;
                string rel = held == null || control == null ? null : RelativePath(srcRoot, held);
                if (string.IsNullOrEmpty(rel)) { if (log != null) log.LogWarning("Arms replica: the left hand's holder was not found; what it holds may not show."); return; }
                _idleTag = (int)control.GetType().GetField("idleHash", f).GetValue(control);
                _leftHeld = copyRoot.Find(rel);
                if (_leftHeld != null) _leftHeld.gameObject.SetActive(true);
            }
            catch (Exception ex) { if (log != null) log.LogWarning("Arms replica: the left hand's holder could not be read (" + ex.GetType().Name + " " + ex.Message + ")."); }
        }

        // The lighter: every runner has one from the start. Its state's name and
        // id are read off run 527 (live 2026-12-22, 11634c05: hash -1622478641).
        internal const int LighterItem = 48;
        private static readonly int LighterIdle = Animator.StringToHash("leftArm.lighterIdle");

        /// Standing still with the lighter up in the left hand, a pose that
        /// shows in first person (the Views preview, T-0982).
        public void HoldLighter()
        {
            if (Anim == null || Anim.layerCount <= LeftArmLayer) return;
            Walk(0f, 0f, 0f, 0.1f);
            ForestOverlay.Data.AnimLayerState[] layers = new ForestOverlay.Data.AnimLayerState[LeftArmLayer + 1];
            layers[LeftArmLayer].Hash = LighterIdle;
            layers[LeftArmLayer].Weight = 1f;
            SetHeld(new[] { LighterItem });
            PoseLayers(layers, new int[0], new float[0]);
        }

        private static readonly int OverallSpeedId = Animator.StringToHash("overallSpeed");
        private static readonly int ForwardSpeedId = Animator.StringToHash("vSpeed");
        private static readonly int SideSpeedId = Animator.StringToHash("hSpeed");

        /// A run with no recorded animation (T-0979): the game's own idle /
        /// walk / run from the speed floats (Data/GhostBody.Gait), run on by
        /// `dt` seconds of the replay's time (0 = it stands still, paused).
        public void Walk(float overall, float forward, float side, float dt)
        {
            if (Anim == null || dt <= 0f) return;
            Anim.SetFloat(OverallSpeedId, overall);
            Anim.SetFloat(ForwardSpeedId, forward);
            Anim.SetFloat(SideSpeedId, side);
            Anim.speed = 1f;
            Anim.Update(dt);
            Anim.speed = 0f;
        }

        public void Destroy()
        {
            if (Fx != null) Fx.Destroy();
            if (Dress != null) Dress.Destroy();
            if (Upgrades != null) Upgrades.Destroy();
            if (View != null) View.Destroy();
            Look.Destroy();
            if (Holder != null) UnityEngine.Object.Destroy(Holder);
            Holder = null;
            Body = null;
            Anim = null;
            Head = null;
        }

        /// The held models of these items shown, every other held model
        /// hidden (-1 = an empty hand). One id per equipment slot, as
        /// PlayerInventory._equipmentSlotsIds. A model not in the copy yet
        /// is copied on first use (a few ms; Prepare does it up front).
        /// Several items can name one model (CaveMapHeld: 169 and 196; the meats,
        /// the fish; live 2026-12-22), and what the watcher holds is in the copy
        /// under all of their ids: a model stays on while any of its items is
        /// held (T-1225: the runner's map was gone when the watcher held their own).
        /// One that is a part of another item's model (none known) needs that one on
        /// too, and while its own item is not held stands as it stood at the copy, as
        /// it does in a model copied whole (CopyHeld).
        public void SetHeld(int[] itemIds)
        {
            for (int i = 0; i < itemIds.Length; i++)
                if (itemIds[i] >= 0 && !_held.ContainsKey(itemIds[i])) CopyHeld(itemIds[i]);
            foreach (KeyValuePair<int, GameObject> kv in _held)
            {
                if (kv.Value == null) continue;
                bool on = false;
                GameObject shown;
                for (int i = 0; i < itemIds.Length && !on; i++)
                    on = itemIds[i] >= 0 && _held.TryGetValue(itemIds[i], out shown) && shown != null && shown.transform.IsChildOf(kv.Value.transform);
                bool rest;
                if (!on && _parts.TryGetValue(kv.Key, out rest)) on = rest;
                if (kv.Value.activeSelf != on) kv.Value.SetActive(on);
            }
            Look.Changed();
        }

        /// Copies the held models of these items now (when the replay
        /// starts, from the recording's held ids).
        public void Prepare(IList<int> itemIds)
        {
            for (int i = 0; i < itemIds.Count; i++)
                if (itemIds[i] >= 0 && !_held.ContainsKey(itemIds[i])) CopyHeld(itemIds[i]);
        }

        /// The run whose held things' states are shown (null = none recorded).
        /// After Prepare: the copies are there.
        public void UseFx(ForestOverlay.Data.HeldFxTrack track)
        {
            if (Fx == null || Body == null) return;
            Fx.Use(track, delegate(int id) { GameObject g; return _liveHeld.TryGetValue(id, out g) ? g : null; },
                   delegate(int id) { GameObject g; return _held.TryGetValue(id, out g) ? g : null; }, _srcRoot, Body.transform);
        }

        /// The run whose look the copy wears (null = the watcher's own). After Prepare.
        public void UseLook(ForestOverlay.Data.BodyLookTrack track)
        {
            if (Dress != null && Body != null && _srcRoot != null) Dress.Use(track, _srcRoot, Body.transform, _held);
        }

        /// The run whose weapon upgrades show (null = the watcher's own). After Prepare.
        public void UseUpgrades(ForestOverlay.Data.HeldUpgradeTrack track)
        {
            if (Upgrades != null && Body != null) Upgrades.Use(track, _held);
        }

        /// The run whose map, films and moving held things show (null = none). After Prepare.
        public void UseView(ForestOverlay.Data.HeldViewTrack track)
        {
            if (View != null && Body != null) View.Use(track, _held);
        }

        /// The run whose book opens and closes in the hand (null = none).
        public void UseBook(ForestOverlay.Data.MenuTrack track)
        {
            if (Book != null && Body != null) Book.Use(track);
        }

        /// Items in the copied body whose model is one object, for the log.
        public readonly List<string> Shared = new List<string>();

        private GameObject _lamp, _mouthpiece;
        private Light _lamp1, _lamp2;
        private Transform _onCamera;               // what the copy has of the view camera's things
        private Renderer[] _mouthParts;
        private float _lampFull1, _lampFull2, _lampNow = -1f;

        // A dive's lamp hangs on the view camera, by the rebreather's mouthpiece (live, 2026-12-22:
        // LookObject/MainCamNew/mouthpiece/Rebreather Point light). The copy has no camera and its
        // LookObject never turns, so it is taken off there and put at the runner's eyes by PlaceLamp.
        private void FindLamp(Transform src, Transform body, ManualLogSource log)
        {
            ScreenFx live = ScreenFx.OnlyLamp();
            if (live == null)
            {
                if (log != null) log.LogWarning("Arms replica: the dive lamp was not found on the view camera, so replays show none.");
                return;
            }
            GameObject at = new GameObject("ForestOverlay_LampAtEyes");
            _onCamera = at.transform;
            _onCamera.SetParent(Holder.transform, false);
            _onCamera.localScale = live.Mouthpiece.transform.parent.lossyScale;
            Transform mouth = Twin(src, body, live.Mouthpiece.transform), lamp = Twin(src, body, live.Lamp.transform);
            Transform one = Twin(src, body, live.Lamp1.transform), two = Twin(src, body, live.Lamp2.transform);
            if (mouth == null || lamp == null || one == null || two == null) return;
            mouth.SetParent(_onCamera, false);
            _mouthpiece = mouth.gameObject;
            _lamp = lamp.gameObject;
            _lamp1 = one.GetComponent<Light>();
            _lamp2 = two.GetComponent<Light>();
            // Copied as the watcher has it now: lit for seconds after a dive, or put out for a frame.
            if (_lamp1 != null) _lamp1.enabled = true;
            if (_lamp2 != null) _lamp2.enabled = true;
            _lampFull1 = live.LampFull1; _lampFull2 = live.LampFull2;
            _mouthParts = Array.FindAll(_mouthpiece.GetComponentsInChildren<Renderer>(true), r => r.enabled);
            _mouthpiece.SetActive(false);
            _lamp.SetActive(false);
            Look.Add(_onCamera.gameObject);
        }

        private static Transform Twin(Transform src, Transform body, Transform of)
        {
            string path = BodyLook.Path(src, of);
            return path != null ? BodyLook.Find(body, path) : null;
        }

        /// The runner's mouthpiece and dive lamp, with his view camera at `eyes` looking along
        /// `look`. The mouthpiece itself is drawn for the runner's own eyes only.
        public void PlaceLamp(Vector3 eyes, Quaternion look, ForestOverlay.Data.ScreenFxState s, bool ownEyes)
        {
            if (_mouthpiece == null) return;
            bool worn = s.Mouthpiece || s.Lamp > 0f;   // runs before the mouthpiece was recorded: with the lamp
            if (_mouthpiece.activeSelf != worn) _mouthpiece.SetActive(worn);
            if (!worn) return;
            _onCamera.position = eyes;
            _onCamera.rotation = look;
            for (int i = 0; i < _mouthParts.Length; i++) if (_mouthParts[i] != null && _mouthParts[i].enabled != ownEyes) _mouthParts[i].enabled = ownEyes;
            if (s.Lamp != _lampNow)
            {
                _lampNow = s.Lamp;
                if (_lamp1 != null) _lamp1.intensity = _lampFull1 * s.Lamp;
                if (_lamp2 != null) _lamp2.intensity = _lampFull2 * s.Lamp;
            }
            if (_lamp.activeSelf != s.Lamp > 0f) _lamp.SetActive(s.Lamp > 0f);
        }

        public int HeldCount { get { return _held.Count; } }

        private readonly Dictionary<int, GameObject> _held = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> _liveHeld = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, bool> _parts = new Dictionary<int, bool>();   // a model inside another item's: on at the copy
        private Transform _srcRoot;

        // Item id -> the live held model (InventoryItemView._itemId /
        // _held). A model that is in player_BASE now (the held ones, and
        // the few without a FakeParent) is already in the copy: mapped by
        // its path. The rest are FakeParent'ed: while not held they sit
        // unparented at the scene root, and FakeParent.ReParent puts them
        // under their target (rightHandHeld, leftHandHeld, ...) at
        // RealLocalPosition / RealLocalRotation when equipped - CopyHeld.
        private void MapHeld(Transform srcRoot, Transform copyRoot)
        {
            _srcRoot = srcRoot;
            try
            {
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                object inv = local != null ? local.GetField("Inventory").GetValue(null) : null;
                if (inv == null) return;
                Array views = inv.GetType().GetField("_itemViews", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(inv) as Array;
                if (views == null) return;
                FieldInfo idF = null, heldF = null;
                for (int i = 0; i < views.Length; i++)
                {
                    object v = views.GetValue(i);
                    if (v == null) continue;
                    if (idF == null)
                    {
                        BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                        idF = v.GetType().GetField("_itemId", f);
                        heldF = v.GetType().GetField("_held", f);
                        if (idF == null || heldF == null) return;
                    }
                    GameObject held = heldF.GetValue(v) as GameObject;
                    if (held == null) continue;
                    int id = (int)idF.GetValue(v);
                    if (_liveHeld.ContainsKey(id)) continue;
                    _liveHeld[id] = held;
                    string rel = RelativePath(srcRoot, held.transform);
                    if (string.IsNullOrEmpty(rel)) continue;
                    Transform copy = copyRoot.Find(rel);
                    if (copy != null) _held[id] = copy.gameObject;
                }
                HashSet<GameObject> named = new HashSet<GameObject>();
                foreach (KeyValuePair<int, GameObject> a in _held)
                {
                    string same = a.Key.ToString();
                    bool shared = false;
                    foreach (KeyValuePair<int, GameObject> b in _held)
                    {
                        if (a.Key == b.Key) continue;
                        if (a.Value == b.Value) { shared = true; same += " = " + b.Key; }
                        else if (a.Value.transform.IsChildOf(b.Value.transform)) _parts[a.Key] = a.Value.activeSelf;
                    }
                    if (shared && named.Add(a.Value)) Shared.Add(same);
                }
            }
            catch (Exception) { }
        }

        private static Type _fakeParentType;
        private static PropertyInfo _fpPos, _fpRot;
        private static FieldInfo _fpTarget;

        private void CopyHeld(int id)
        {
            _held[id] = null;   // tried once
            GameObject live;
            if (Body == null || !_liveHeld.TryGetValue(id, out live) || live == null) return;
            try
            {
                if (_fakeParentType == null)
                {
                    _fakeParentType = GameBridge.FindGameType("TheForest.Utils.FakeParent");
                    if (_fakeParentType == null) return;
                    _fpTarget = _fakeParentType.GetField("target");
                    _fpPos = _fakeParentType.GetProperty("RealLocalPosition");
                    _fpRot = _fakeParentType.GetProperty("RealLocalRotation");
                }
                Component fp = live.GetComponent(_fakeParentType);
                if (fp == null) return;
                Transform target = _fpTarget.GetValue(fp) as Transform;
                string rel = target != null ? RelativePath(_srcRoot, target) : null;
                if (rel == null) return;
                Transform copyTarget = rel.Length == 0 ? Body.transform : Body.transform.Find(rel);
                if (copyTarget == null) return;

                // As the body: under an inactive holder, stripped, then moved.
                GameObject temp = new GameObject("ForestOverlay_ArmsHeldTemp");
                temp.SetActive(false);
                GameObject copy = UnityEngine.Object.Instantiate(live, temp.transform) as GameObject;
                if (copy != null)
                {
                    copy.name = live.name;
                    Strip(copy);
                    PlayerBodyHide.ShowOnCopy(live, copy);
                    if (Remaining(copy) > 0) { UnityEngine.Object.Destroy(temp); return; }
                    copy.SetActive(false);
                    copy.transform.SetParent(copyTarget, false);
                    copy.transform.localPosition = (Vector3)_fpPos.GetValue(fp, null);
                    copy.transform.localRotation = (Quaternion)_fpRot.GetValue(fp, null);
                    Fx.Rest(live, copy);
                    _held[id] = copy;
                    Look.Add(copy);
                }
                UnityEngine.Object.Destroy(temp);
            }
            catch (Exception) { }
        }

        // The body's blood / dirt and the clothes' tints are per-renderer
        // property blocks (PlayerStats.MyBody: _Damage1-4), which a copy
        // does not take. Both hierarchies are the same shape, so the
        // renderers come in the same order.
        private static void CopyPropertyBlocks(GameObject src, GameObject copy)
        {
            Renderer[] a = src.GetComponentsInChildren<Renderer>(true);
            Renderer[] b = copy.GetComponentsInChildren<Renderer>(true);
            if (a.Length != b.Length) return;
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == null || b[i] == null) continue;
                mpb.Clear();
                a[i].GetPropertyBlock(mpb);
                if (!mpb.isEmpty) b[i].SetPropertyBlock(mpb);
            }
        }

        // ------------------------------------------------------------------

        /// The live player's; null when it is not found.
        internal static Transform HeadJoint()
        {
            try
            {
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                if (local == null) return null;
                object follow = local.GetField("CamFollowHead").GetValue(null);
                if (follow == null) return null;
                object head = follow.GetType().GetField("headJnt").GetValue(follow);
                return head as Transform;
            }
            catch (Exception) { return null; }
        }

        private static string RelativePath(Transform root, Transform t)
        {
            List<string> parts = new List<string>();
            while (t != null && t != root)
            {
                parts.Add(t.name);
                t = t.parent;
            }
            if (t != root) return null;
            parts.Reverse();
            return string.Join("/", parts.ToArray());
        }

        // Everything but the transforms, the animator, renderers (with
        // their mesh filters), particle systems, lights and 3D texts. Scripts first,
        // and never one another component on its object still needs
        // (Needed): DestroyImmediate refuses those with a Unity error per
        // try ("Can't remove Camera because GUILayer depends on it" - the
        // first build logged six). Sweeps repeat until nothing goes.
        internal static int Strip(GameObject body)
        {
            int n = 0;
            for (int pass = 0; pass < 8; pass++)
            {
                int gone = Sweep(body, true);
                n += gone;
                if (gone == 0) break;
            }
            for (int pass = 0; pass < 8; pass++)
            {
                int gone = Sweep(body, false);
                n += gone;
                if (gone == 0) break;
            }
            return n;
        }

        /// Components a strip could not take (0 expected): they would wake
        /// with the copy.
        internal static int Remaining(GameObject body)
        {
            int n = 0;
            Component[] all = body.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < all.Length; i++) if (all[i] != null && !Keep(all[i])) n++;
            return n;
        }

        private static int Sweep(GameObject body, bool scriptsOnly)
        {
            int n = 0;
            Component[] all = body.GetComponentsInChildren<Component>(true);
            for (int i = all.Length - 1; i >= 0; i--)
            {
                Component c = all[i];
                if (c == null || Keep(c)) continue;
                if (scriptsOnly && !(c is MonoBehaviour)) continue;
                if (Needed(c)) continue;
                UnityEngine.Object.DestroyImmediate(c);
                if (c == null) n++;
            }
            return n;
        }

        // Another component on the same object still needs this one: a
        // [RequireComponent] (scripts, and the engine's own: GUILayer and
        // FlareLayer on a Camera), or a Joint's Rigidbody.
        private static bool Needed(Component c)
        {
            Type ct = c.GetType();
            Component[] mates = c.GetComponents<Component>();
            for (int i = 0; i < mates.Length; i++)
            {
                Component m = mates[i];
                if (m == null || m == c || Keep(m)) continue;
                if (c is Rigidbody && m is Joint) return true;
                if (c is Camera && m is Behaviour && !(m is MonoBehaviour) && !(m is Camera)) return true;
                object[] req = m.GetType().GetCustomAttributes(typeof(RequireComponent), true);
                for (int k = 0; k < req.Length; k++)
                {
                    RequireComponent r = (RequireComponent)req[k];
                    if (Fits(r.m_Type0, ct) || Fits(r.m_Type1, ct) || Fits(r.m_Type2, ct)) return true;
                }
            }
            return false;
        }

        private static bool Fits(Type required, Type t)
        {
            return required != null && required.IsAssignableFrom(t);
        }

        private static bool Keep(Component c)
        {
            return c is Transform || c is Animator || c is Renderer || c is MeshFilter ||
                   c is ParticleSystem || c is Light || c is TextMesh;
        }
    }
}
