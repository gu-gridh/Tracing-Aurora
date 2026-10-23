using System.Collections.Generic;
using OnlineMaps;
using UnityEngine;

public class StoryMapMarkers : MonoBehaviour
{
    private readonly List<(Marker2DManager manager, Marker2D marker)> owned = new();
    private readonly List<(Marker3DManager manager, Marker3D marker)> owned3D = new();
    private readonly List<Marker> hidden = new();

    public void Rebuild(StoryCatalog catalog, List<MapControl.MarkerAudio> legacyAudio)
    {
        Clear();
        var labels = new HashSet<string>();
        foreach (var entry in legacyAudio) if (entry != null) labels.Add(entry.label);
        foreach (var map in FindObjectsByType<Map>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (map.marker2DManager != null && map.marker2DManager.enabled)
            {
                foreach (var marker in map.marker2DManager.items)
                    if (marker.enabled && labels.Contains(marker.label)) { hidden.Add(marker); marker.enabled = false; }
                foreach (var stop in catalog.stops)
                    owned.Add((map.marker2DManager, map.marker2DManager.Create(stop.Location, stop.title)));
            }
            if (map.marker3DManager != null && map.marker3DManager.enabled)
            {
                foreach (var marker in map.marker3DManager.items)
                    if (marker.enabled && labels.Contains(marker.label)) { hidden.Add(marker); marker.enabled = false; }
                foreach (var stop in catalog.stops)
                {
                    var marker = map.marker3DManager.Create(stop.Location, map.marker3DManager.defaultPrefab, stop.title);
                    WolfVisual.SetLayer(marker.instance, map.gameObject.layer);
                    owned3D.Add((map.marker3DManager, marker));
                }
            }
        }
    }

    private void Clear()
    {
        foreach (var item in owned) if (item.manager) item.manager.Remove(item.marker);
        owned.Clear();
        foreach (var item in owned3D) if (item.manager) item.manager.Remove(item.marker);
        owned3D.Clear();
        foreach (var marker in hidden) marker.enabled = true;
        hidden.Clear();
    }
    private void OnDestroy() => Clear();
}
