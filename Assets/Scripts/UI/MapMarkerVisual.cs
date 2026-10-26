using OnlineMaps;
using UnityEngine;

public static class MapMarkerVisual
{
    // A flat annulus has constant width; a camera-facing line twists at shallow angles.
    public static Mesh CreateRing(Transform parent, Material material, float modelHeight = 1)
    {
        const int segments = 64;
        float radius = .65f * modelHeight, width = .12f * modelHeight;
        var vertices = new Vector3[segments * 2];
        var triangles = new int[segments * 6];
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2 / segments;
            var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            vertices[i * 2] = direction * (radius - width / 2) + Vector3.up * .035f;
            vertices[i * 2 + 1] = direction * (radius + width / 2) + Vector3.up * .035f;
            int a = i * 2, b = (i + 1) % segments * 2, t = i * 6;
            triangles[t] = a; triangles[t + 1] = b; triangles[t + 2] = a + 1;
            triangles[t + 3] = a + 1; triangles[t + 4] = b; triangles[t + 5] = b + 1;
        }
        var mesh = new Mesh { name = "Base ring", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var ring = new GameObject("Base ring", typeof(MeshFilter), typeof(MeshRenderer));
        ring.transform.SetParent(parent, false);
        ring.GetComponent<MeshFilter>().sharedMesh = mesh;
        ring.GetComponent<MeshRenderer>().sharedMaterial = material;
        return mesh;
    }

    public static float ReadableHeight(Map map, Camera camera, Transform marker, float minimumMetres)
    {
        float distance = Vector3.Distance(camera.transform.position, marker.position);
        float sceneHeight = 2 * distance * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * 60 / Mathf.Max(1, camera.pixelHeight);
        float metresPerUnit = (float)(map.view.rect.Distances().y * 1000 / ((ControlBaseDynamicMesh)map.control).sizeInScene.y);
        return Mathf.Max(minimumMetres, sceneHeight * metresPerUnit);
    }
}
