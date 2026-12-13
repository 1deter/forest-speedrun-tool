using System;
using System.IO;
using System.Reflection;
using ForestOverlay.Core;
using ForestOverlay.Data;
using UnityEngine;

namespace ForestOverlay.Modules
{
    // ------------------------------------------------------------------
    // The small island map beside the open plane spawn list (T-0605;
    // author 2026-12-09): the 12 spawns as faint dots, the picked one
    // highlighted and named, the name under the pointer lighting its dot.
    // No other labels. Its own small picture (src/Assets/island-map.jpg,
    // embedded; Data/SpawnMap places the dots): the run file cannot use
    // the practice file's Map tab (rule 12).
    // ------------------------------------------------------------------
    public sealed partial class RunsTabModule
    {
        private const float MapSize = 180f, MapDot = 5f;
        private const string MapResource = "shipped/island-map.jpg";
        private static readonly Color DotFaint = new Color(1f, 1f, 1f, 0.45f);
        private static readonly Color DotShadow = new Color(0f, 0f, 0f, 0.7f);
        private Texture2D _islandMap;
        private bool _islandMapTried;
        private readonly GUIContent _mapName = new GUIContent("");
        private string _mapNameFor;
        private float _pageW = 10000f;   // the page's width, set where it draws

        private Texture2D IslandMap()
        {
            if (_islandMapTried) return _islandMap;
            _islandMapTried = true;
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(MapResource))
                {
                    if (s == null) { Ctx.Log.LogWarning("Runs tab: no spawn map picture in the DLL (" + MapResource + ")."); return null; }
                    byte[] bytes = new byte[s.Length];
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int n = s.Read(bytes, read, bytes.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    Texture2D t = new Texture2D(2, 2, TextureFormat.RGB24, false);
                    if (!t.LoadImage(bytes)) { Ctx.Log.LogWarning("Runs tab: the spawn map picture did not load."); return null; }
                    t.wrapMode = TextureWrapMode.Clamp;
                    _islandMap = t;
                }
            }
            catch (Exception ex) { Ctx.Log.LogWarning("Runs tab: the spawn map picture did not load - " + ex.Message); }
            return _islandMap;
        }

        /// Beside the open spawn list (call after its DrawMenu, so it is on top).
        private void DrawSpawnMap(float viewTop, float viewBottom, float pageW)
        {
            if (!_ddSpawn.IsOpen || SpawnMarkers == null || !Repaint) return;
            Texture2D tex = IslandMap();
            if (tex == null) return;
            Rect list = _ddSpawn.MenuRect;
            float x = list.xMax + 8f;
            if (x + MapSize > pageW) x = list.x - 8f - MapSize;   // no room on the right: on the left
            if (x < 0f) return;                                    // no room at all: the list alone
            float y = Mathf.Clamp(list.y, viewTop, Mathf.Max(viewTop, viewBottom - MapSize - 20f));
            Rect map = new Rect(x, y, MapSize, MapSize);
            Fill(new Rect(map.x - 1f, map.y - 1f, map.width + 2f, map.height + 22f), new Color(0.031f, 0.031f, 0.031f, 1f));
            WinPx.DrawTexture(map, tex);

            string picked = _runMode != null ? _runMode.Spawn : null;
            int hot = _ddSpawn.Hot;
            string hotMarker = hot >= 0 && hot < SpawnMarkers.Length ? SpawnMarkers[hot] : null;
            PlaneSites.Site named = null;
            for (int i = 0; i < PlaneSites.All.Length; i++)
            {
                PlaneSites.Site s = PlaneSites.All[i];
                bool isPicked = s.Marker == picked, isHot = s.Marker == hotMarker;
                if (isPicked || isHot) continue;   // drawn last, on top
                Dot(map, s, DotFaint, MapDot);
            }
            for (int i = 0; i < PlaneSites.All.Length; i++)
            {
                PlaneSites.Site s = PlaneSites.All[i];
                if (s.Marker == picked && s.Marker != hotMarker) { Dot(map, s, UiKit.Accent, MapDot + 3f); if (hotMarker == null) named = s; }
            }
            for (int i = 0; i < PlaneSites.All.Length; i++)
            {
                PlaneSites.Site s = PlaneSites.All[i];
                if (s.Marker == hotMarker) { Dot(map, s, new Color(1f, 0.93f, 0.55f, 1f), MapDot + 3f); named = s; }
            }
            if (named != null)
            {
                if (_mapNameFor != named.Marker) { _mapNameFor = named.Marker; _mapName.text = named.Name.ToUpperInvariant(); }
                WinPx.Label(new Rect(map.x + 4f, map.yMax, map.width - 8f, 20f), _mapName, St(11, TextAnchor.MiddleLeft, CWhite));
            }
        }

        private static void Dot(Rect map, PlaneSites.Site s, Color c, float size)
        {
            float u, v;
            SpawnMap.UV(s.X, s.Z, out u, out v);
            float cx = map.x + u * map.width, cy = map.y + v * map.height;
            Fill(new Rect(cx - size * 0.5f - 1f, cy - size * 0.5f - 1f, size + 2f, size + 2f), DotShadow);
            Fill(new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size), c);
        }
    }
}
