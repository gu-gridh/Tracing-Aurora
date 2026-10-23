using System.Collections.Generic;
using OnlineMaps;
using UnityEngine;

namespace OnlineMapsExamples
{
    // Retains the scene's script identity while scaling existing markers instead of adding a test pin.
    public class MarkerScaleByZoomExample : MonoBehaviour
    {
        public Map map;
        public int defaultZoom = 15;
        private readonly Dictionary<Marker2D, float> originalScales = new();
        private void Start()
        {
            if (!map) map = Map.instance;
            if (!map || map.marker2DManager == null) { enabled = false; return; }
            foreach (var marker in map.marker2DManager.items) originalScales[marker] = marker.scale;
            map.OnZoomChanged += OnChangeZoom;
            OnChangeZoom();
        }
        private void OnChangeZoom()
        {
            if (map.view == null) return;
            float factor = map.view.maxTiles / Mathf.Pow(2, defaultZoom);
            foreach (var marker in map.marker2DManager.items)
                if (originalScales.TryGetValue(marker, out float scale)) marker.scale = scale * factor;
        }
        private void OnDestroy() { if (map) map.OnZoomChanged -= OnChangeZoom; }
    }
}
