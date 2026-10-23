using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public static class WolfGroundPlacement
{
    private static readonly float[] Offsets = { 0, -0.5f, 0.5f, -1f };
    // Test detected polygons directly: this also works without provider world-raycast support.
    public static bool TryFind(ARPlaneManager planes, Transform camera, float distance, out Pose pose)
    {
        pose = default;
        if (!planes || !planes.enabled) return false;
        Vector3 forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.ProjectOnPlane(camera.up, Vector3.up);
        if (forward.sqrMagnitude < 0.01f) return false;
        forward.Normalize();
        bool found = false, foundFloor = false;
        foreach (float offset in Offsets)
        {
            Vector3 origin = camera.position + forward * Mathf.Max(0.8f, distance + offset);
            var ray = new Ray(origin, Vector3.down);
            foreach (var plane in planes.trackables)
            {
                if (plane.subsumedBy || plane.trackingState != TrackingState.Tracking || plane.alignment != PlaneAlignment.HorizontalUp) continue;
                var classification = plane.classifications;
                bool floor = (classification & PlaneClassifications.Floor) != 0;
                if (!floor && classification != PlaneClassifications.None && classification != PlaneClassifications.Other) continue;
                var surface = new Plane(plane.transform.up, plane.transform.position);
                if (!surface.Raycast(ray, out float depth) || depth < (floor ? 0.2f : 0.5f) || depth > 3) continue;
                Vector3 point = ray.GetPoint(depth);
                Vector3 local = plane.transform.InverseTransformPoint(point);
                if (!Contains(plane, new Vector2(local.x, local.z))) continue;
                if (found && (foundFloor || !floor && point.y >= pose.position.y)) continue;
                pose = new Pose(point, Quaternion.LookRotation(-forward, Vector3.up));
                found = true; foundFloor = floor;
            }
            if (foundFloor) break;
        }
        return found;
    }
    private static bool Contains(ARPlane plane, Vector2 point)
    {
        var polygon = plane.boundary;
        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            Vector2 a = polygon[i], b = polygon[j];
            if ((a.y > point.y) != (b.y > point.y) && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }
}
