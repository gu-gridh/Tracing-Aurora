using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class WolfVisualChecks
{
    [MenuItem("Aurora/Check Wolf Visual")]
    public static void Run()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/White_Swiss_Rotation_New (1).prefab");
        var wolf = WolfVisual.Create(prefab, .9f, "Wolf visual check");
        var report = new StringBuilder();
        foreach (var skin in wolf.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh = new Mesh(); skin.BakeMesh(mesh);
            report.AppendLine($"Local bounds={skin.localBounds}, baked={mesh.bounds}, shared={skin.sharedMesh.bounds}, root={skin.rootBone.lossyScale}");
            Object.DestroyImmediate(mesh);
        }
        foreach (var renderer in wolf.GetComponentsInChildren<Renderer>(true))
            report.AppendLine($"{renderer.name}: active={renderer.gameObject.activeInHierarchy}, enabled={renderer.enabled}, bounds={renderer.bounds}, scale={renderer.transform.lossyScale}");
        foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            report.AppendLine($"Camera {camera.name}: enabled={camera.enabled}, position={camera.transform.position}, mask={camera.cullingMask}, target={camera.targetTexture}");
        var preview = new PreviewRenderUtility();
        preview.AddSingleGO(wolf);
        preview.camera.transform.position = new Vector3(3, 1.6f, 3);
        preview.camera.transform.LookAt(new Vector3(0, .45f, 0));
        preview.camera.nearClipPlane = .01f; preview.camera.farClipPlane = 10;
        preview.lights[0].intensity = 1.5f;
        preview.BeginStaticPreview(new Rect(0, 0, 512, 512));
        preview.Render(true);
        var image = preview.EndStaticPreview();
        File.WriteAllBytes("/tmp/aurora-wolf-check.png", image.EncodeToPNG());
        Object.DestroyImmediate(image);
        preview.Cleanup();
        foreach (var owner in Object.FindObjectsByType<MapControl>(FindObjectsSortMode.None))
        {
            report.AppendLine($"Runtime={Application.isPlaying}, XR={owner.IsInXRView}, status={owner.Status}");
            if (owner.firstPersonMap && owner.firstPersonMap.marker3DManager)
                foreach (var marker in owner.firstPersonMap.marker3DManager.items)
                    report.AppendLine($"Map marker {marker.label}: enabled={marker.enabled}, instance={marker.instance}, location={marker.location}, scale={marker.scale}");
        }
        File.WriteAllText("/tmp/aurora-wolf-check.txt", report.ToString());
        if (wolf) Object.DestroyImmediate(wolf);
        Debug.Log(report.ToString());
    }
}
