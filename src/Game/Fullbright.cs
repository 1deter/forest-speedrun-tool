using System;
using ForestOverlay.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForestOverlay.Game
{
    // ------------------------------------------------------------------
    // Fullbright (T-0451): an even white light on everything - night, caves
    // and the lab alike.
    //
    // The game's ambient light is RenderSettings.ambientProbe, written every
    // frame from TheForestAtmosphere.Update (IL); nothing writes it later
    // (live, 2026-12-22, tasks/notes/pc-2026-12-22d F6), so a write in
    // LateUpdate wins. It lights the surface, the caves and the lab (F2, F3,
    // F5). Nothing the runner has set is touched: not the game's gamma
    // options, the time of day, the sun or the moon.
    //
    // The game's own light is kept as last read and put back when it ends.
    // ------------------------------------------------------------------
    public sealed class Fullbright : MonoBehaviour
    {
        private bool _on, _have;
        private float _strength = -1f;
        private SphericalHarmonicsL2 _ours, _game;

        public bool On { get { return _on; } }

        /// On with a strength (Data/BrightLevel), or off; every frame's call is cheap.
        public void Set(bool on, float strength)
        {
            if (on && strength != _strength)
            {
                _strength = strength;
                // From all around, and a third more from above, so shapes still read.
                SphericalHarmonicsL2 light = new SphericalHarmonicsL2();
                light.Clear();
                light.AddAmbientLight(Color.white * strength);
                light.AddDirectionalLight(Vector3.up, Color.white, strength / 3f);
                KeepGames();   // before what we wrote last is forgotten
                _ours = light;
                if (_have && _on) RenderSettings.ambientProbe = _ours;
            }
            if (on == _on) return;
            _on = on;
            if (!on) PutBack();
        }

        private void KeepGames()
        {
            if (!_on) return;
            SphericalHarmonicsL2 now = RenderSettings.ambientProbe;
            if (_have && now == _ours) return;
            _game = now;
            _have = true;
        }

        private void LateUpdate()
        {
            try
            {
                if (!_on) return;
                KeepGames();
                RenderSettings.ambientProbe = _ours;
            }
            catch (Exception ex) { _on = false; Lifecycle.Fail("Fullbright.LateUpdate", ex); }
        }

        private void PutBack()
        {
            // Written by the game since: its light is there already (and after a load, another scene's).
            if (_have && RenderSettings.ambientProbe == _ours) RenderSettings.ambientProbe = _game;
            _have = false;
        }

        private void OnDestroy()
        {
            try { if (_on) { _on = false; PutBack(); } }
            catch (Exception ex) { Lifecycle.Fail("Fullbright.OnDestroy", ex); }
        }
    }
}
