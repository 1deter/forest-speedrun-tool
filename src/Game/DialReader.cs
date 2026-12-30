using System;
using System.Reflection;
using BepInEx.Logging;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // The pieces of the game's dial (Scene.HudGui), and what of it a run
    // records (T-1219; Data/StatDial has the why). In the run file: it only
    // reads. Game/DialShow (practice file) draws with the same names.
    //
    // All names from IL: docs/game-notes.md *The dial at the lower right*.
    // The pieces are NGUI sprites (UISprite) or plain objects.
    // ------------------------------------------------------------------
    public static class DialParts
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// The HudGui field of each piece, by its number in StatDial.
        private static readonly string[] Fields =
        {
            "GuiCamC", "HealthBarOutline", "StaminaBarOutline", "EnergyBarOutline", "StomachOutline", "ThirstOutline", "AirReserveOutline",
            "StomachStarvation", "ThirstDamageTimer", "AirReserve", "EnergyFlash", "EyeIcon", "EyeIconFill1", "EyeIconFill2", "FuelReserve",
            "HealthBar", "HealthBarTarget", "StaminaBar", "EnergyBar", "ColdArmorBar", "ArmorBar", "Stomach", "Hydration",
        };

        public const string Marks = "ArmorNibbles", Switch = "ToggleableHud", Lines = "Grid";
        private const string FillAmount = "fillAmount";

        /// The game's HudGui, null before a save is loaded.
        public static UnityEngine.Object Hud()
        {
            return GameBridge.ReadStaticField("TheForest.Utils.Scene", "HudGui") as UnityEngine.Object;
        }

        public static object Field(object owner, string name)
        {
            FieldInfo f = owner.GetType().GetField(name, Any);
            return f != null ? f.GetValue(owner) : null;
        }

        /// A piece: an object, or the component that draws it. Null when this build has none.
        public static UnityEngine.Object Piece(object hud, int piece) { return Field(hud, Fields[piece]) as UnityEngine.Object; }

        public static string Name(int piece) { return Fields[piece]; }

        public static Transform At(UnityEngine.Object piece)
        {
            GameObject g = piece as GameObject;
            if (g != null) return g.transform;
            Component c = piece as Component;
            return c != null ? c.transform : null;
        }

        /// Reads or writes a sprite's property with no garbage; null when it has none.
        public static Func<float> FillOf(UnityEngine.Object piece)
        {
            PropertyInfo p = Fill(piece);
            return p != null && p.CanRead ? (Func<float>)Delegate.CreateDelegate(typeof(Func<float>), piece, p.GetGetMethod(true)) : null;
        }

        public static Action<float> SetFillOf(UnityEngine.Object piece)
        {
            PropertyInfo p = Fill(piece);
            return p != null && p.CanWrite ? (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), piece, p.GetSetMethod(true)) : null;
        }

        public static Action<Color> SetColourOf(UnityEngine.Object piece)
        {
            PropertyInfo p = piece.GetType().GetProperty("color", Any);
            return p != null && p.CanWrite && p.PropertyType == typeof(Color) ? (Action<Color>)Delegate.CreateDelegate(typeof(Action<Color>), piece, p.GetSetMethod(true)) : null;
        }

        private static PropertyInfo Fill(UnityEngine.Object piece)
        {
            PropertyInfo p = piece is Component ? piece.GetType().GetProperty(FillAmount, Any) : null;
            return p != null && p.PropertyType == typeof(float) ? p : null;
        }
    }

    /// The dial's own channels of a run, read with the player's values five times a second.
    public sealed class DialReader
    {
        public readonly string[] Channels = StatDial.Channels();
        public readonly float[] Values;

        private readonly ManualLogSource _log;
        private UnityEngine.Object _hud;
        private readonly Transform[] _at = new Transform[StatDial.Read];
        private readonly Behaviour[] _draws = new Behaviour[StatDial.Read];
        private readonly Func<float>[] _fills = new Func<float>[StatDial.FillPieces.Length];
        private Transform _switch;                 // the game's SHOW HUD: the runner's own setting is not part of a run
        private readonly int[] _kinds = new int[StatDial.Slots];
        private Type _statsType;
        private FieldInfo _armour;
        private bool _failed;

        public DialReader(ManualLogSource log)
        {
            _log = log;
            Values = new float[Channels.Length];
        }

        public void Read(Component stats)
        {
            if (_failed) return;
            try
            {
                Bind();
                int on = 0;
                for (int i = 0; i < _at.Length; i++) if (IsOn(i)) on |= 1 << i;
                Values[0] = on;
                for (int i = 0; i < _fills.Length; i++)
                    Values[1 + i] = _fills[i] != null && _at[StatDial.FillPieces[i]] != null ? _fills[i]() : 0f;
                ReadArmour(stats);
            }
            catch (Exception e)
            {
                _failed = true;
                Array.Clear(Values, 0, Values.Length);
                Values[0] = 1 << StatDial.Shown;
                _log.LogWarning("Replay dial: not recorded, a reading failed: " + e.GetType().Name + ": " + e.Message);
            }
        }

        private void Bind()
        {
            UnityEngine.Object hud = DialParts.Hud();
            if (ReferenceEquals(hud, _hud)) return;
            _hud = hud;
            Array.Clear(_at, 0, _at.Length);
            Array.Clear(_draws, 0, _draws.Length);
            Array.Clear(_fills, 0, _fills.Length);
            _switch = null;
            if (hud == null) return;
            _switch = DialParts.At(DialParts.Field(hud, DialParts.Switch) as UnityEngine.Object);
            for (int i = 0; i < _at.Length; i++)
            {
                UnityEngine.Object piece = DialParts.Piece(hud, i);
                _at[i] = DialParts.At(piece);
                _draws[i] = piece as Behaviour;
                int f = Array.IndexOf(StatDial.FillPieces, i);
                if (f >= 0 && _at[i] != null) _fills[f] = DialParts.FillOf(piece);
            }
        }

        private bool IsOn(int i)
        {
            // Not found: the dial itself counts as shown, a mark as off.
            if (_at[i] == null || (_draws[i] != null && !_draws[i].enabled)) return i == StatDial.Shown && _at[i] == null;
            for (Transform at = _at[i]; at != null && !ReferenceEquals(at, _switch); at = at.parent)
                if (!at.gameObject.activeSelf) return false;
            return true;
        }

        private void ReadArmour(Component stats)
        {
            Type t = stats.GetType();
            if (!ReferenceEquals(t, _statsType))
            {
                _statsType = t;
                _armour = t.GetField("CurrentArmorTypes", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
            Array.Clear(_kinds, 0, _kinds.Length);
            object worn = _armour != null ? _armour.GetValue(stats) : null;
            int[] kinds = worn as int[];           // an array of an int enum is one to the runtime
            Array other = kinds == null ? worn as Array : null;
            for (int i = 0; i < _kinds.Length; i++)
            {
                if (kinds != null && i < kinds.Length) _kinds[i] = kinds[i];
                else if (other != null && i < other.Length) _kinds[i] = Convert.ToInt32(other.GetValue(i));
            }
            for (int i = 0; i < StatDial.ArmourChannels.Length; i++) Values[1 + _fills.Length + i] = StatDial.Pack(_kinds, i);
        }
    }
}
