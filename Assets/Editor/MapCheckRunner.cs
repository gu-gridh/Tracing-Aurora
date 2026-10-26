using UnityEditor;
using UnityEngine;

// Runs the project checks after Play Mode and the story catalog are ready.
[InitializeOnLoad]
public static class MapCheckRunner
{
    private const string Pending = "Aurora.MapChecksPending";
    static MapCheckRunner() => EditorApplication.update += Update;

    [MenuItem("Aurora/Start Map Checks")]
    public static void Start()
    {
        SessionState.SetBool(Pending, true);
        EditorApplication.isPlaying = true;
    }
    private static void Update()
    {
        if (!SessionState.GetBool(Pending, false) || !Application.isPlaying) return;
        var owner = Object.FindFirstObjectByType<MapControl>();
        if (!owner || owner.Catalog == null) return;
        SessionState.SetBool(Pending, false);
        MapExperienceChecks.Run();
    }
}
