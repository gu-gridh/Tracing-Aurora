using System.Collections.Generic;
using OnlineMaps;
using UnityEngine;
using UnityEngine.Rendering;

// Geographic markers keep old footsteps on the ground when the map pans or zooms.
public class WolfMapTrail : MonoBehaviour
{
    private MapControl owner;
    private Marker3DManager manager;
    private readonly Queue<(Marker3D marker, float time)> prints = new();
    private GameObject template;
    private Material material;
    private GeoPoint previous;
    private bool hasPrevious;

    public void Initialize(MapControl control)
    {
        owner = control;
        manager = owner.firstPersonMap.marker3DManager;
        if (!owner.wolfPawTexture) return;
        template = new GameObject("Wolf paw template");
        template.transform.SetParent(transform, false);
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(template.transform, false);
        quad.transform.localRotation = Quaternion.Euler(90, 0, 0);
        quad.transform.localPosition = Vector3.up * .03f;
        material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        material.mainTexture = owner.wolfPawTexture;
        material.color = new Color(1, 1, 1, .65f);
        material.SetFloat("_Surface", 1);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;
        quad.GetComponent<Renderer>().sharedMaterial = material;
        WolfVisual.SetLayer(template, manager.gameObject.layer);
        template.SetActive(false);
    }
    public void Track(GeoPoint point)
    {
        if (!template) return;
        if (!hasPrevious) { previous = point; hasPrevious = true; return; }
        double distance = previous.Distance(point) * 1000;
        if (distance < 1.5) return;
        if (distance < 20)
        {
            var marker = manager.Create(previous, template);
            marker.sizeType = Marker3D.SizeType.meters;
            marker.scale = 1;
            marker.LookToLocation(point);
            prints.Enqueue((marker, Time.time));
            if (prints.Count > 40) manager.Remove(prints.Dequeue().marker);
        }
        previous = point;
    }
    private void Update()
    {
        if (!owner || !manager) return;
        while (prints.Count > 0 && Time.time - prints.Peek().time > 60)
            manager.Remove(prints.Dequeue().marker);
        foreach (var print in prints) print.marker.enabled = !owner.IsInXRView;
    }
    private void OnDestroy()
    {
        if (manager) foreach (var print in prints) manager.Remove(print.marker);
        if (template) Destroy(template);
        if (material) Destroy(material);
    }
}
