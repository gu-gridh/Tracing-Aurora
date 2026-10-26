using UnityEngine;

// Keep model import scale and pivot offsets out of AR and map placement.
public static class WolfVisual
{
    public static GameObject Create(GameObject prefab, float height, string name, bool animate = true)
    {
        var root = new GameObject(name);
        var pivot = new GameObject("Visual").transform;
        pivot.SetParent(root.transform, false);
        var model = Object.Instantiate(prefab, pivot, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.SetActive(true);
        if (animate) root.AddComponent<WolfAnimationDriver>().Initialize();
        var animator = model.GetComponentInChildren<Animator>();
        if (animator) { animator.Rebind(); animator.Update(0); }

        Bounds bounds = default;
        bool hasBounds = false;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            if (renderer is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
            Bounds local = renderer.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var point = local.center + Vector3.Scale(local.extents,
                    new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                point = root.transform.InverseTransformPoint(point);
                if (!hasBounds) { bounds = new Bounds(point, Vector3.zero); hasBounds = true; }
                else bounds.Encapsulate(point);
            }
        }
        if (hasBounds && bounds.size.y > 0.001f)
        {
            float scale = Mathf.Max(0.1f, height) / bounds.size.y;
            pivot.localScale = Vector3.one * scale;
            pivot.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
        }
        return root;
    }

    public static bool IsInView(GameObject wolf, Camera camera)
    {
        var planes = GeometryUtility.CalculateFrustumPlanes(camera);
        foreach (var renderer in wolf.GetComponentsInChildren<Renderer>())
            if (renderer.enabled && GeometryUtility.TestPlanesAABB(planes, renderer.bounds)) return true;
        return false;
    }

    public static void SetLayer(GameObject root, int layer)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
    }
}
