using System.Collections.Generic;
using OnlineMaps;
using UnityEngine;

// GPS companion before a story; a visual guide toward the next stop after completion.
public class MapWolfCompanion : MonoBehaviour
{
    private MapControl owner;
    private UserLocation gps;
    private readonly List<(Marker3DManager manager, Marker3D marker)> markers = new();
    private GeoPoint displayed, target;
    private bool located, guiding;
    private float heading;
    private GameObject markerTemplate;
    private Material ringMaterial;

    public void Initialize(MapControl control, UserLocation location)
    {
        owner = control;
        gps = location;
        markerTemplate = WolfVisual.Create(owner.wolfPrefab, 1, "Map Wolf Template");
        var ring = new GameObject("Guide base ring").AddComponent<LineRenderer>();
        ring.transform.SetParent(markerTemplate.transform, false);
        ringMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        ringMaterial.color = new Color(.95f, .04f, .04f);
        ring.sharedMaterial = ringMaterial;
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.widthMultiplier = .045f;
        ring.positionCount = 48;
        ring.alignment = LineAlignment.View;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2 / ring.positionCount;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * .65f, .025f, Mathf.Sin(angle) * .65f));
        }
        markerTemplate.SetActive(false);
        markerTemplate.transform.SetParent(transform, false);
        var manager = owner.firstPersonMap ? owner.firstPersonMap.marker3DManager : null;
        if (manager != null)
        {
            var marker = manager.Create(GeoPoint.zero, markerTemplate);
            marker.sizeType = Marker3D.SizeType.meters;
            marker.scale = owner.mapWolfHeightMeters;
            WolfVisual.SetLayer(marker.instance, manager.gameObject.layer);
            marker.enabled = false;
            markers.Add((manager, marker));
        }
        gps.OnLocationChanged += OnLocation;
        gps.OnCompassChanged += OnHeading;
        if (gps.useGPSEmulator) OnLocation(gps.emulatedLocation);
        else if (Input.location.status == LocationServiceStatus.Running)
            OnLocation(new GeoPoint(Input.location.lastData.longitude, Input.location.lastData.latitude));
    }

    private void OnLocation(GeoPoint point)
    {
        if (guiding) return;
        target = point;
        if (!located || displayed.Distance(target) * 1000 > 50) displayed = target;
        located = true;
    }
    private void OnHeading(float value) { if (!guiding) heading = value; }
    public void GuideTo(GeoPoint start, StoryStop next)
    {
        if (next == null) { StopGuiding(); return; }
        displayed = start;
        // Stop next to the pin so the model does not cover it.
        target = new GeoPoint(next.longitude, next.latitude + 2.0 / 111320);
        guiding = located = true;
    }
    public void StopGuiding()
    {
        guiding = false;
        if (gps) OnLocation(gps.location);
    }

    private void Update()
    {
        if (!located || !owner) return;
        foreach (var item in markers)
        {
            if (!item.manager.isActiveAndEnabled) continue;
            if (!item.marker.instance) item.marker.Init(item.manager.container);
            item.marker.enabled = !owner.IsInXRView;
        }
        double distance = displayed.Distance(target) * 1000;
        if (owner.IsAuthoring || owner.IsInXRView) return;
        float t = guiding ? Mathf.Min(1, Mathf.Max(0.01f, owner.mapWolfSpeedMetersPerSecond) * Time.deltaTime / Mathf.Max(.01f, (float)distance)) : 1 - Mathf.Exp(-Time.deltaTime * 3);
        displayed = new GeoPoint(displayed.x + (target.x - displayed.x) * t, displayed.y + (target.y - displayed.y) * t);
        foreach (var item in markers)
        {
            if (!item.manager.isActiveAndEnabled || !item.marker.instance) continue;
            item.marker.location = displayed;
            if (guiding && distance > 0.3) item.marker.LookToLocation(target);
            else if (!guiding) item.marker.rotation = heading;
            WolfVisual.SetLayer(item.marker.instance, item.manager.gameObject.layer);
            // Keep the miniature readable even when a geographic 40 cm model is sub-pixel.
            var camera = owner.mapCamera;
            var map = owner.firstPersonMap;
            float distanceToCamera = Vector3.Distance(camera.transform.position, item.marker.instance.transform.position);
            float sceneHeight = 2 * distanceToCamera * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * 60 / Mathf.Max(1, camera.pixelHeight);
            float metresPerUnit = (float)(map.view.rect.Distances().y * 1000 / ((ControlBaseDynamicMesh)map.control).sizeInScene.y);
            item.marker.scale = Mathf.Max(owner.mapWolfHeightMeters, sceneHeight * metresPerUnit);
            var animation = item.marker.instance.GetComponent<WolfAnimationDriver>();
            if (!animation) animation = item.marker.instance.AddComponent<WolfAnimationDriver>();
            animation.SetWalking(distance > 0.7);
        }
    }

    private void OnDestroy()
    {
        if (gps) { gps.OnLocationChanged -= OnLocation; gps.OnCompassChanged -= OnHeading; }
        foreach (var item in markers) if (item.manager) item.manager.Remove(item.marker);
        if (markerTemplate) Destroy(markerTemplate);
        if (ringMaterial) Destroy(ringMaterial);
    }
}
