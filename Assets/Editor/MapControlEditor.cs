using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MapControl))]
public class MapControlEditor : Editor
{
    public override void OnInspectorGUI()
    {
        if (GUILayout.Button("Open Story Authoring")) EditorApplication.ExecuteMenuItem("Aurora/Story Authoring");
        EditorGUILayout.HelpBox("Both maps use Assets/Resources/story.json; edit coordinates once in Story Authoring. Marker Audio maps labels to clips anywhere under Assets. AR uses detected ground in front of the camera; wolf sizes below are measured in metres.", MessageType.Info);
        DrawDefaultInspector();
        var control = (MapControl)target;
        if (!Application.isPlaying) return;
        EditorGUILayout.HelpBox(control.Status ?? "Waiting for location", MessageType.Info);
        if (GUILayout.Button("Reset this route's progress")) control.ResetProgress();
    }
}
