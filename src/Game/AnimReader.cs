using System;
using System.Collections.Generic;
using UnityEngine;
using ForestOverlay.Data;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Reads the player's animator for the run recorder (T-0387): per layer
    // the state, its normalized time, its rate and weight, and in a
    // crossfade the next state and the progress - every frame; the
    // blend-tree floats, the body's yaw and the held items when asked (the
    // 30 Hz tick). Into the reusable AnimSnapshot, no allocation per read
    // (the parameter list is read once per animator instance).
    // Unlike the look, it is read while freecam flies the view: the
    // animator is the player's either way.
    // In the run file (T-1079): official runs record it too. It only reads.
    // ------------------------------------------------------------------
    public sealed class AnimReader
    {
        private Animator _animator;
        private string[] _names = new string[0];
        private int[] _hashes = new int[0];
        private readonly InventoryReader _inventory;
        private readonly int[] _held = new int[8];

        private readonly HeldFxReader _fx;
        private readonly BodyLookReader _look;
        private readonly HeldUpgradesReader _upgrades;
        private readonly HeldViewReader _view;

        // What the hands and the body look like is listed once per player. Right after a load
        // the inventory may have no models yet, and a list made then would stay empty.
        private const float GiveUpAfter = 5f, AskEvery = 0.25f;
        private readonly Dictionary<int, GameObject> _models = new Dictionary<int, GameObject>();
        private float _since, _askAt;
        private bool _listed, _prepared;

        public AnimReader(InventoryReader inventory, BepInEx.Logging.ManualLogSource log)
        {
            _fx = new HeldFxReader(log);
            _look = new BodyLookReader(log);
            _upgrades = new HeldUpgradesReader(log);
            _view = new HeldViewReader(log);
            _inventory = inventory;
        }

        // LocalPlayer.Animator, bound once (moved from the bridge's AnimProbe,
        // T-0472: the recorder, AnimReset and ArmsReplica ship, the probe not).
        private static System.Reflection.PropertyInfo _animatorProp;
        private static System.Reflection.FieldInfo _animatorField;
        private static Func<Animator> _animatorGet;
        private static bool _resolved;

        /// The player's animator, or null.
        public static Animator PlayerAnimator()
        {
            if (!_resolved)
            {
                _resolved = true;
                Type local = GameBridge.FindGameType("TheForest.Utils.LocalPlayer");
                System.Reflection.BindingFlags stat = System.Reflection.BindingFlags.Static |
                                                      System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                if (local != null)
                {
                    _animatorProp = local.GetProperty("Animator", stat);
                    if (_animatorProp == null) _animatorField = local.GetField("Animator", stat);
                }
            }
            try
            {
                // Every frame (AnimReset.Track): the getter bound once -
                // PropertyInfo.GetValue's Invoke allocated on each read.
                if (_animatorGet == null && _animatorProp != null) _animatorGet = FastField.StaticProperty<Animator>(_animatorProp);
                if (_animatorGet != null) return _animatorGet();
                object a = _animatorField != null ? _animatorField.GetValue(null) : null;
                return a as Animator;
            }
            catch (Exception) { return null; }
        }

        /// The player's position that the drawn body stands for (RunRecorder.BodySource): the
        /// animator's object is player_BASE, which stands GhostBody.FeetBelow under the player and
        /// is eased after them (ForceLocalPosZero). Read once the frame is drawn.
        public static bool BodyPlace(out Vector3 position)
        {
            position = Vector3.zero;
            Animator an = PlayerAnimator();
            if (an == null) return false;
            position = an.transform.position + new Vector3(0f, GhostBody.FeetBelow, 0f);
            return true;
        }

        /// False when there is no player animator. `player` is the recorded
        /// position's transform (its yaw is the body's facing).
        public bool Read(AnimSnapshot s, Transform player, bool floats)
        {
            Animator an = PlayerAnimator();
            if (an == null) return false;
            if (!ReferenceEquals(an, _animator)) Bind(an);

            int layers = an.layerCount;
            if (layers <= 0) return false;
            if (s.Layers != layers || !ReferenceEquals(s.FloatNames, _names)) s.Size(layers, _names);

            // Normalized time per second of run time (the recorder's clock is
            // unscaled); AnimatorStateInfo.length already holds the state's
            // speed and the animator's (live 2026-12-22: infinite at speed 0,
            // 1.2 times shorter at 1.2), so neither is multiplied in again.
            float pace = Time.timeScale;
            for (int i = 0; i < layers; i++)
            {
                AnimatorStateInfo st = an.GetCurrentAnimatorStateInfo(i);
                s.Hash[i] = st.fullPathHash;
                s.Time[i] = st.normalizedTime;
                s.Rate[i] = st.length > 0.0001f ? pace / st.length : 0f;
                s.Weight[i] = i == 0 ? 1f : an.GetLayerWeight(i);
                if (an.IsInTransition(i))
                {
                    AnimatorStateInfo nx = an.GetNextAnimatorStateInfo(i);
                    s.Next[i] = nx.fullPathHash;
                    s.NextTime[i] = nx.normalizedTime;
                    s.NextRate[i] = nx.length > 0.0001f ? pace / nx.length : 0f;
                    s.P[i] = an.GetAnimatorTransitionInfo(i).normalizedTime;
                }
                else s.Next[i] = 0;
            }
            if (!floats) return true;

            for (int i = 0; i < _hashes.Length; i++) s.Floats[i] = an.GetFloat(_hashes[i]);
            s.Yaw = player != null ? player.eulerAngles.y : 0f;

            int n = _inventory != null ? _inventory.EquipmentIds(_held) : 0;
            if (s.Held.Length != n) s.Held = new int[n];   // once: the slot count is fixed
            Array.Copy(_held, s.Held, n);
            bool listed = Listed();
            s.Fx = listed && player != null ? _fx.Read(player, _held, n) : null;
            s.Look = listed ? _look.Read(an.transform, _held, n) : null;
            s.Upgrades = listed ? _upgrades.Read(an.transform, _held, n) : null;
            s.View = listed ? _view.Read(an.transform, _held, n) : null;
            return true;
        }

        private bool Listed()
        {
            if (_listed) return true;
            float now = UnityEngine.Time.unscaledTime;
            if (now < _askAt) return false;
            _askAt = now + AskEvery;
            HeldFx.LiveModels(_models);
            _listed = _models.Count > 0 || now - _since > GiveUpAfter;
            _models.Clear();
            return _listed;
        }

        /// This player's parts are listed.
        public bool Prepared { get { return _prepared; } }

        /// Lists a new player's parts before a run needs them, `after` seconds from when they
        /// were first seen; true in the one call that did it. Not while a run is recorded.
        public bool Prepare(Transform player, float after)
        {
            Animator an = PlayerAnimator();
            if (an == null || player == null) return false;
            if (!ReferenceEquals(an, _animator)) Bind(an);
            if (_prepared || UnityEngine.Time.unscaledTime - _since < after || !Listed()) return false;
            _prepared = true;
            _fx.Read(player, _held, 0);
            _look.Read(an.transform, _held, 0);
            _upgrades.Read(an.transform, _held, 0);
            _view.Read(an.transform, _held, 0);
            return true;
        }

        private void Bind(Animator an)
        {
            _animator = an;
            _since = UnityEngine.Time.unscaledTime;
            _askAt = 0f;
            _listed = _prepared = false;
            List<string> names = new List<string>();
            List<int> hashes = new List<int>();
            AnimatorControllerParameter[] ps = an.parameters;
            for (int i = 0; i < ps.Length; i++)
            {
                if (ps[i].type != AnimatorControllerParameterType.Float) continue;
                names.Add(ps[i].name);
                hashes.Add(ps[i].nameHash);
            }
            _names = names.ToArray();
            _hashes = hashes.ToArray();
        }
    }
}
