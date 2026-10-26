using OnlineMaps;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A background drag surface leaves buttons and the overview map in front of it.
public partial class MapNavigation : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    private MapControl owner;
    private GeoPoint dragPoint;
    private bool dragging;
    private Marker3D player;
    private GameObject template;
    private Material red;

    public static MapNavigation Create(MapControl control)
    {
        var canvas = AuroraUI.Canvas("Map navigation");
        canvas.GetComponentInParent<Canvas>().sortingOrder = -10;
        var surface = AuroraUI.Rect("Pan map", canvas); AuroraUI.Stretch(surface);
        surface.gameObject.AddComponent<Image>().color = Color.clear;
        var navigation = surface.gameObject.AddComponent<MapNavigation>();
        navigation.owner = control;
        navigation.CreatePlayer();
        navigation.SetupView();
        return navigation;
    }
    public void OnBeginDrag(PointerEventData data)
    {
        dragging = data.button == PointerEventData.InputButton.Left && !owner.IsInXRView && !owner.IsAuthoring &&
            owner.firstPersonMap.control.ScreenToLocation(data.position - data.delta, out dragPoint);
        if (dragging)
        {
            var gps = owner.firstPersonMap.GetComponent<UserLocation>();
            if (gps) gps.allowUpdateLocation = false;
        }
    }
    public void OnDrag(PointerEventData data)
    {
        if (owner.IsInXRView || owner.IsAuthoring || InputManager.GetRawTouchCount() > 1) return;
        if (data.button == PointerEventData.InputButton.Right)
        {
            return;
        }
        if (!dragging) return;
        var map = owner.firstPersonMap;
        if (!map.control.ScreenToLocation(data.position, out var point)) return;
        var centre = map.view.center;
        map.view.center = new GeoPoint(centre.x + dragPoint.x - point.x, centre.y + dragPoint.y - point.y);
    }
    public void Recenter()
    {
        if (!owner.HasLocation) return;
        foreach (var map in new[] { owner.map, owner.firstPersonMap })
        {
            map.view.center = owner.Position;
            var gps = map.GetComponent<UserLocation>();
            if (gps) gps.allowUpdateLocation = true;
        }
    }
    private void Update()
    {
        GetComponent<Image>().raycastTarget = !owner.IsInXRView && !owner.IsAuthoring;
        UpdateGestures();
        if (overviewCanvas) overviewCanvas.gameObject.SetActive(!owner.IsInXRView && !owner.IsAuthoring);
        UpdatePlayer();
    }
    private void OnDestroy()
    {
        if (owner && owner.firstPersonMap && player != null) owner.firstPersonMap.marker3DManager.Remove(player);
        if (owner && owner.map && overviewPlayer != null) owner.map.marker2DManager.Remove(overviewPlayer);
        if (arrow) Destroy(arrow);
        if (template) Destroy(template);
        if (red) Destroy(red);
        if (playerRing) Destroy(playerRing);
        if (overviewFrame && overviewParent) overviewFrame.SetParent(overviewParent, false);
        if (overviewCanvas) Destroy(overviewCanvas.gameObject);
    }
}
