using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

public class StoryAuthoringWindow : EditorWindow
{
    private readonly HashSet<StoryStop> expanded = new();
    private StoryCatalog catalog;
    private ReorderableList stops;
    private Vector2 scroll;
    private string message;
    private OnlineMaps.ControlBase pickingControl;
    private StoryStop pickingStop;
    [MenuItem("Aurora/Story Authoring")]
    private static void Open() => GetWindow<StoryAuthoringWindow>("Aurora Stories");
    private void OnEnable() => Load("Assets/Resources/story.json");

    private void Load(string path)
    {
        try
        {
            CancelPick();
            catalog = StoryCatalog.Parse(File.ReadAllText(path));
            stops = new ReorderableList(catalog.stops, typeof(StoryStop), true, true, true, true);
            stops.drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Stops — drag to reorder");
            expanded.Clear();
            stops.elementHeightCallback = index => expanded.Contains(catalog.stops[index]) ? 182 : 28;
            stops.onAddCallback = list => catalog.stops.Add(new StoryStop { id = Guid.NewGuid().ToString("N"), title = "New stop" });
            stops.drawElementCallback = DrawStop;
            message = "Loaded " + path;
        }
        catch (Exception e) { message = e.Message; }
    }

    private void DrawStop(Rect rect, int index, bool active, bool focused)
    {
        var stop = catalog.stops[index];
        rect.height = 18;
        bool show = EditorGUI.Foldout(rect, expanded.Contains(stop), stop.title, true);
        if (show) expanded.Add(stop); else expanded.Remove(stop);
        if (!show) return;
        rect.y += 22;
        stop.title = EditorGUI.TextField(rect, "Title", stop.title); rect.y += 22;
        stop.id = EditorGUI.TextField(rect, "Stable ID", stop.id); rect.y += 22;
        stop.latitude = EditorGUI.DoubleField(rect, "Latitude", stop.latitude); rect.y += 22;
        stop.longitude = EditorGUI.DoubleField(rect, "Longitude", stop.longitude); rect.y += 22;
        stop.radiusMeters = EditorGUI.FloatField(rect, "Arrival radius (m)", stop.radiusMeters); rect.y += 22;
        stop.audioUrl = EditorGUI.TextField(rect, "Audio HTTPS URL", stop.audioUrl); rect.y += 22;
        stop.localAudioLabel = EditorGUI.TextField(rect, "Bundled audio label", stop.localAudioLabel);
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("Publish exported JSON and MP3/WAV/OGG files to HTTPS hosting. Set MapControl's Catalog URL before the initial build. Keep IDs stable to preserve progress; URL audio takes precedence over bundled audio.", MessageType.Info);
        if (catalog != null)
        {
            catalog.routeId = EditorGUILayout.TextField("Route ID", catalog.routeId);
            catalog.ordered = EditorGUILayout.Toggle("Play in list order", catalog.ordered);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            stops.DoLayoutList();
            EditorGUILayout.EndScrollView();
        }
        if (catalog != null && stops.index >= 0 && stops.index < catalog.stops.Count && Application.isPlaying)
        {
            if (GUILayout.Button("Place selected stop with next map click"))
            {
                CancelPick();
                var owner = FindFirstObjectByType<MapControl>();
                if (owner && owner.map && owner.map.control)
                {
                    pickingStop = catalog.stops[stops.index];
                    pickingControl = owner.map.control;
                    pickingControl.OnClick += PickLocation;
                    message = "Click the map in Game view, then save or export the catalog.";
                }
            }
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Import JSON"))
            {
                string path = EditorUtility.OpenFilePanel("Import story", "", "json");
                if (!string.IsNullOrEmpty(path)) Load(path);
            }
            if (GUILayout.Button("Save bundled copy")) Save("Assets/Resources/story.json");
            if (GUILayout.Button("Export for hosting"))
            {
                string path = EditorUtility.SaveFilePanel("Export story", "", "story", "json");
                if (!string.IsNullOrEmpty(path)) Save(path);
            }
        }
        EditorGUILayout.HelpBox(message ?? "", MessageType.None);
    }

    private void PickLocation()
    {
        var point = pickingControl.ScreenToLocation();
        pickingStop.latitude = point.latitude;
        pickingStop.longitude = point.longitude;
        CancelPick();
        message = "Coordinates updated. Save or export to keep this change.";
        Repaint();
    }
    private void CancelPick()
    {
        if (pickingControl) pickingControl.OnClick -= PickLocation;
        pickingControl = null;
        pickingStop = null;
    }
    private void OnDisable() => CancelPick();

    private void Save(string path)
    {
        try
        {
            string json = JsonUtility.ToJson(catalog, true);
            StoryCatalog.Parse(json);
            File.WriteAllText(path, json);
            AssetDatabase.Refresh();
            message = "Saved " + path;
        }
        catch (Exception e) { message = "Not saved: " + e.Message; }
    }
}
