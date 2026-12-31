using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The game's side of what a held thing does (T-1183; Data/HeldFxTrack is
    // the recording): which parts of its model are on, drawn, lit or burning.
    // From IL (2026-12-22, docs/game-notes.md *Lights and fire in the hand*):
    //   LighterControler._lighterFlame        the flame; there is no lit flag
    //   LighterControler._sparks              failed strikes since it last lit
    //   BatteryBasedLight._mainLight/_fillLight   the flashlight: enabled + intensity
    //   BurnableCloth.State 5, BurnableItem._state 2   a weapon / a torch on fire
    //   LightableItemController.fire, LightableFlareController.fire   a molotov ...
    //   flareHeldAnimSetup._flareLight        a flare
    //   LightFlicker / FlickerLight           a light's smooth noise
    //   PlayerStats.PlayerFlames              the player on fire
    //   LogControler._logsHeld                the logs on the shoulder
    // Any other part a held model switches (a flare's cap, a bow's arrow) is
    // read the same way, by its place under the model.
    // ------------------------------------------------------------------
    public static class HeldFx
    {
        public const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        /// Parts a held model may have before the rest is left out (its root first).
        private const int MaxPerItem = 96;

        public static readonly Type Cloth = GameType("TheForest.Items.World.BurnableCloth");
        public static readonly Type Burnable = GameType("TheForest.Items.World.BurnableItem");
        public static readonly Type Battery = GameType("TheForest.Items.World.BatteryBasedLight");
        public static readonly Type Lightable = GameType("TheForest.Items.World.LightableItemController");
        public static readonly Type LightableFlare = GameType("TheForest.Items.World.LightableFlareController");
        public static readonly Type HeldFlare = GameType("flareHeldAnimSetup");
        public static readonly Type Flicker = GameType("TheForest.Player.LightFlicker");
        public static readonly Type FlickerPlain = GameType("FlickerLight");

        /// What takes a burning weapon's particles out of the hand: it unparents itself and follows the weapon (IL).
        /// `weaponFollowTr`: what it follows; under the player's body for theirs (read live 2026-12-31).
        public static readonly Type LooseFlame = GameType("weaponFireParticleController");
        private static readonly FieldInfo Follows = LooseFlame == null ? null : LooseFlame.GetField("weaponFollowTr", Any);

        // Where a throw lands and the way there, on HudGui (its fields, read live 2026-12-23).
        private static readonly string[] MarkFields = { "RangedWeaponTrajectory", "RangedWeaponHitTarget", "RangedWeaponHitGroundTarget" };

        private const int ClothBurning = 5, ItemBurning = 2;
        private static readonly Func<object, int> ClothState = StateOf(Cloth);
        private static readonly Func<object, int> ItemState = Burnable == null ? null : FastField.Instance<int>(Burnable.GetField("_state", Any));

        // The fire's own light, on either burner; its strength drops while the weapon swings.
        private static readonly Func<object, object> ClothLight = Cloth == null ? null : FastField.Instance<object>(Cloth.GetField("_firelight", Any));
        private static readonly Func<object, object> ItemLight = Burnable == null ? null : FastField.Instance<object>(Burnable.GetField("_firelight", Any));

        private static readonly string[] ClothFields = { "_burningMat", "_normalMat", "_weaponFire", "_firelight" };

        private static Type GameType(string name) { return GameBridge.FindGameType(name) ?? GameBridge.FindGameType(name.Substring(name.LastIndexOf('.') + 1)); }

        private static Func<object, int> StateOf(Type t)
        {
            PropertyInfo p = t == null ? null : t.GetProperty("State", Any);
            return p == null ? null : FastField.InstanceProperty<int>(p);
        }

        /// What is missing after a game update, for one log line ("" = all there).
        public static string Missing()
        {
            string m = "";
            if (Cloth == null || ClothState == null) m += " BurnableCloth.State";
            if (Burnable == null || ItemState == null) m += " BurnableItem._state";
            if (Battery == null) m += " BatteryBasedLight";
            if (Lightable == null) m += " LightableItemController";
            if (HeldFlare == null) m += " flareHeldAnimSetup";
            if (Flicker == null) m += " LightFlicker";
            if (LightableFlare == null) m += " LightableFlareController";
            if (Burnable != null && ItemLight == null) m += " BurnableItem._firelight";
            if (Follows == null) m += " weaponFireParticleController.weaponFollowTr (the watcher's own flame can stay in a replay)";
            object hud = UiWatch.Hud();
            for (int i = 0; hud != null && i < MarkFields.Length; i++)
                if (hud.GetType().GetField(MarkFields[i], Any) == null) m += " HudGui." + MarkFields[i] + " (the mark of the watcher's own throw can stay in a replay)";
            for (int i = 0; Cloth != null && i < ClothFields.Length; i++)
                if (Cloth.GetField(ClothFields[i], Any) == null) m += " BurnableCloth." + ClothFields[i];
            return m;
        }

        /// One part of a live held model.
        public sealed class Part
        {
            public string Key;
            public GameObject Go;
            public Renderer Mesh;
            public Light Light;
            public bool Flickers;      // its brightness is noise: not recorded
            public Component Cloth, Item;

            public int State()
            {
                int s = Go.activeSelf ? HeldFxTrack.Active : 0;
                if (Mesh != null && Mesh.enabled) s |= HeldFxTrack.Shown;
                if (Light != null && Light.enabled) s |= HeldFxTrack.Lit;
                if ((Cloth != null && ClothState != null && ClothState(Cloth) == ClothBurning) ||
                    (Item != null && ItemState != null && ItemState(Item) == ItemBurning)) s |= HeldFxTrack.Burning;
                return s;
            }

            /// Its light's brightness; for a burning weapon, its fire's.
            public float Level()
            {
                Light fire = Cloth != null && ClothLight != null ? ClothLight(Cloth) as Light : Item != null && ItemLight != null ? ItemLight(Item) as Light : null;
                if (fire != null) return fire.intensity;
                return Light == null || Flickers || !Light.enabled ? -1f : Light.intensity;
            }
        }

        /// The parts of `root` that can be seen or lit, or hold one that can,
        /// the root first. Two with the same path: the first (Transform.Find
        /// finds no other). Not what is stuck on a weapon (Game/HeldUpgrades).
        public static List<Part> PartsOf(GameObject root, int id, bool rootOnly)
        {
            List<Part> parts = new List<Part>();
            string head = id.ToString(CultureInfo.InvariantCulture) + "/";
            if (rootOnly) { parts.Add(Make(root.transform, head)); return parts; }
            List<Transform> holders = HeldUpgrades.HoldersOf(root);
            HashSet<Transform> wanted = new HashSet<Transform>();
            Component[] all = root.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Component c = all[i];
                if (c == null || !(c is Renderer || c is Light || c is ParticleSystem || IsBurner(c)) || HeldUpgrades.IsUpgrade(c.transform, holders)) continue;
                for (Transform t = c.transform; t != null && wanted.Add(t) && t != root.transform; t = t.parent) { }
            }
            Dictionary<string, bool> seen = new Dictionary<string, bool>();
            Transform[] order = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < order.Length && parts.Count < MaxPerItem; i++)
            {
                if (!wanted.Contains(order[i])) continue;
                string path = Path(root.transform, order[i]);
                if (path == null || seen.ContainsKey(path)) continue;
                seen[path] = true;
                parts.Add(Make(order[i], head + path));
            }
            return parts;
        }

        private static bool IsBurner(Component c)
        {
            return (Cloth != null && Cloth.IsInstanceOfType(c)) || (Burnable != null && Burnable.IsInstanceOfType(c));
        }

        /// The flames that follow something on this body, out of all in the world: a search of the whole scene.
        public static void LooseFlamesOf(Transform body, List<Component> into)
        {
            into.Clear();
            if (Follows == null) return;
            UnityEngine.Object[] all = UnityEngine.Object.FindObjectsOfType(LooseFlame);
            for (int i = 0; i < all.Length; i++)
            {
                Component flame = all[i] as Component;
                Transform of = Place(Follows.GetValue(flame));
                if (flame != null && of != null && of.IsChildOf(body) && !flame.transform.IsChildOf(body)) into.Add(flame);
            }
        }

        /// The game's marks for the throw being aimed, on or off.
        public static void ThrowMarks(List<Transform> into)
        {
            into.Clear();
            object hud = UiWatch.Hud();
            for (int i = 0; hud != null && i < MarkFields.Length; i++)
            {
                FieldInfo f = hud.GetType().GetField(MarkFields[i], Any);
                Transform t = f == null ? null : Place(f.GetValue(hud));
                if (t != null) into.Add(t);
            }
        }

        private static Transform Place(object o)
        {
            GameObject go = o as GameObject;
            Component c = o as Component;
            return go != null ? go.transform : c != null ? c.transform : null;
        }

        /// What sets a weapon or a torch on fire, with the light of its fire on the weapon.
        public struct Burner
        {
            public Component Script;
            public bool Cloth;

            /// Null while there is no fire.
            public Light Light
            {
                get
                {
                    Func<object, object> of = Cloth ? ClothLight : ItemLight;
                    return Script == null || of == null ? null : of(Script) as Light;
                }
            }
        }

        /// Every one on what hangs on the body, burning or not.
        public static void BurnersOf(GameObject body, List<Burner> into)
        {
            into.Clear();
            Component[] cloth = Cloth == null ? new Component[0] : body.GetComponentsInChildren(Cloth, true);
            for (int i = 0; i < cloth.Length; i++) into.Add(new Burner { Script = cloth[i], Cloth = true });
            Component[] items = Burnable == null ? new Component[0] : body.GetComponentsInChildren(Burnable, true);
            for (int i = 0; i < items.Length; i++) into.Add(new Burner { Script = items[i] });
        }

        private static Part Make(Transform t, string key)
        {
            Part p = new Part();
            p.Key = key;
            p.Go = t.gameObject;
            p.Mesh = t.GetComponent<Renderer>();
            p.Light = t.GetComponent<Light>();
            p.Flickers = p.Light != null && ((Flicker != null && t.GetComponent(Flicker) != null) || (FlickerPlain != null && t.GetComponent(FlickerPlain) != null));
            p.Cloth = Cloth != null ? t.GetComponent(Cloth) : null;
            p.Item = Burnable != null ? t.GetComponent(Burnable) : null;
            return p;
        }

        /// `t`'s path under `root`; "" for the root, null when it is not under it.
        public static string Path(Transform root, Transform t)
        {
            string path = "";
            for (; t != null && t != root; t = t.parent) path = path.Length == 0 ? t.name : t.name + "/" + path;
            return t == root ? path : null;
        }

        // --- what is on the player, not in a slot --------------------------------

        public static object Local(string name)
        {
            Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
            if (local == null) return null;
            FieldInfo f = local.GetField(name, Any);
            if (f != null) return f.GetValue(null);
            PropertyInfo p = local.GetProperty(name, Any);
            return p != null ? p.GetValue(null, null) : null;
        }

        public static T Field<T>(object o, string name) where T : class
        {
            if (o == null) return null;
            FieldInfo f = o.GetType().GetField(name, Any);
            return f == null ? null : f.GetValue(o) as T;
        }

        public static float Number(object o, string name, float fallback)
        {
            FieldInfo f = o == null ? null : o.GetType().GetField(name, Any);
            object v = f == null ? null : f.GetValue(o);
            return v is float ? (float)v : fallback;
        }

        /// The lighter's LighterControler: LocalPlayer.Inventory.DefaultLight, else on LocalPlayer.SpecialItems.
        public static Component Lighter()
        {
            object inv = Local("Inventory");
            Component light = Field<Component>(inv, "DefaultLight");
            PropertyInfo dp = light != null || inv == null ? null : inv.GetType().GetProperty("DefaultLight", Any);
            if (dp != null) light = dp.GetValue(inv, null) as Component;
            if (light != null && light.GetType().Name == "LighterControler") return light;
            Type t = GameBridge.FindGameType("TheForest.Items.Special.LighterControler");
            object items = Local("SpecialItems");
            GameObject go = items as GameObject;
            Component c = items as Component;
            if (go == null && c != null) go = c.gameObject;
            return t == null || go == null ? null : go.GetComponent(t) ?? go.GetComponentInChildren(t, true);
        }

        /// The live object behind one of HeldFxTrack's own ids, or null.
        public static GameObject Special(int id)
        {
            try
            {
                if (id == HeldFxTrack.PlayerFlamesId) return Field<GameObject>(Local("Stats"), "PlayerFlames");
                if (id == HeldFxTrack.LighterFlameId) return Field<GameObject>(Lighter(), "_lighterFlame");
                if (id == HeldFxTrack.FirstLogId || id == HeldFxTrack.SecondLogId)
                {
                    object inv = Local("Inventory");
                    PropertyInfo p = inv == null ? null : inv.GetType().GetProperty("Logs", Any);
                    object logs = p != null ? p.GetValue(inv, null) : Field<object>(inv, "Logs");
                    GameObject[] held = Field<GameObject[]>(logs, "_logsHeld");
                    int i = id == HeldFxTrack.FirstLogId ? 0 : 1;
                    return held != null && i < held.Length ? held[i] : null;
                }
            }
            catch (Exception) { }
            return null;
        }

        /// The event the lighter's strikes play, and where the player's sounds come from.
        public static string StrikeSound(out Transform at)
        {
            at = null;
            try
            {
                object sfx = Local("Sfx");
                GameObject from = Field<GameObject>(sfx, "SfxPlayer");
                at = from != null ? from.transform : null;
                return Field<string>(sfx, "LighterSparkEvent");
            }
            catch (Exception) { return null; }
        }

        // --- the inventory's held models --------------------------------------------

        /// Item id -> its live held model (InventoryItemView._itemId / _held).
        public static void LiveModels(Dictionary<int, GameObject> into)
        {
            into.Clear();
            Array views = Field<Array>(Local("Inventory"), "_itemViews");
            if (views == null) return;
            FieldInfo idF = null, heldF = null;
            for (int i = 0; i < views.Length; i++)
            {
                object v = views.GetValue(i);
                if (v == null) continue;
                if (idF == null)
                {
                    idF = v.GetType().GetField("_itemId", Any);
                    heldF = v.GetType().GetField("_held", Any);
                    if (idF == null || heldF == null) return;
                }
                GameObject held = heldF.GetValue(v) as GameObject;
                if (held == null) continue;
                int id = (int)idF.GetValue(v);
                if (!into.ContainsKey(id)) into[id] = held;
            }
        }
    }

    /// Reads the held things' parts on the recorder's 30 Hz tick. A model's
    /// parts are listed once, before a run (AnimReader.PrepareNext) or when the
    /// item first comes to the hand; a tick then reads switches and
    /// allocates nothing.
    public sealed class HeldFxReader
    {
        private readonly ManualLogSource _log;
        private readonly HeldFxSample _sample = new HeldFxSample();
        private readonly Dictionary<int, GameObject> _models = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, List<HeldFx.Part>> _parts = new Dictionary<int, List<HeldFx.Part>>();
        private static readonly int[] OnThePlayer = { HeldFxTrack.PlayerFlamesId, HeldFxTrack.LighterFlameId, HeldFxTrack.FirstLogId, HeldFxTrack.SecondLogId };
        private static readonly string[] SpecialNames = { "PlayerStats.PlayerFlames", "LighterControler._lighterFlame", "LogControler._logsHeld[0]", "LogControler._logsHeld[1]" };
        private Component _lighter;
        private Func<object, int> _sparks;
        private Transform _player;
        private bool _failed, _told;

        public HeldFxReader(ManualLogSource log) { _log = log; }

        /// Null when nothing can be read.
        public HeldFxSample Read(Transform player, int[] held, int count)
        {
            if (_failed && player == _player) return null;   // tried again with the next player (a load)
            try
            {
                if (player != _player || (_lighter == null && !ReferenceEquals(_lighter, null))) Bind(player);   // a load made another player
                _sample.Clear();
                for (int i = 0; i < count; i++) if (held[i] >= 0) Add(held[i], false);
                for (int i = 0; i < OnThePlayer.Length; i++) Add(OnThePlayer[i], true);
                if (_lighter != null && _sparks != null) _sample.Add(HeldFxTrack.Strikes, _sparks(_lighter), -1f);
                return _sample;
            }
            catch (Exception ex)
            {
                _failed = true;
                _player = player;
                _log.LogWarning("Held lights: not recorded until the next load (" + ex.GetType().Name + " " + ex.Message + ").");
                return null;
            }
        }

        private void Bind(Transform player)
        {
            _player = player;
            _failed = false;
            _parts.Clear();
            HeldFx.LiveModels(_models);
            _lighter = HeldFx.Lighter();
            FieldInfo f = _lighter == null ? null : _lighter.GetType().GetField("_sparks", HeldFx.Any);
            _sparks = f == null ? null : FastField.Instance<int>(f);
            if (_told) return;
            _told = true;
            string missing = HeldFx.Missing() + (_sparks == null ? " LighterControler._sparks" : "");
            for (int i = 0; i < OnThePlayer.Length; i++)
                if (HeldFx.Special(OnThePlayer[i]) == null) missing += " " + SpecialNames[i];
            if (missing.Length > 0) _log.LogWarning("Held lights: not found, so not recorded:" + missing + ".");
        }

        /// Lists an item's parts before it is held; Forget: again when it next is.
        public void List(Transform player, int id) { if (player == _player && !_failed) PartsFor(id, false); }
        public void Forget(int id) { _parts.Remove(id); }

        private void Add(int id, bool rootOnly)
        {
            List<HeldFx.Part> parts = PartsFor(id, rootOnly);
            if (parts == null) return;
            for (int i = 0; i < parts.Count; i++)
                if (parts[i].Go != null) _sample.Add(parts[i].Key, parts[i].State(), parts[i].Level());
        }

        private List<HeldFx.Part> PartsFor(int id, bool rootOnly)
        {
            List<HeldFx.Part> parts;
            if (!_parts.TryGetValue(id, out parts))
            {
                GameObject root;
                if (rootOnly) root = HeldFx.Special(id); else _models.TryGetValue(id, out root);
                parts = root == null ? null : HeldFx.PartsOf(root, id, rootOnly);
                _parts[id] = parts;
            }
            return parts;
        }
    }
}
