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
    private Marker2D overviewPlayer;
    private Texture2D squareTexture;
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
    private void CreatePlayer()
    {
        squareTexture = new Texture2D(18, 18);
        var pixels = new Color[18 * 18];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.red;
        squareTexture.SetPixels(pixels); squareTexture.Apply();
        overviewPlayer = owner.map.marker2DManager.Create(owner.Position, squareTexture, "");
        overviewPlayer.scale = 1;
        var manager = owner.firstPersonMap.marker3DManager;
        template = new GameObject("Player square template");
        var square = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(square.GetComponent<Collider>());
        square.transform.SetParent(template.transform, false);
        square.transform.localScale = new Vector3(.16f, .025f, .16f);
        square.transform.localPosition = new Vector3(0, .02f, 0);
        red = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        red.color = new Color(.9f, .08f, .08f);
        square.GetComponent<Renderer>().sharedMaterial = red;
        template.SetActive(false);
        player = manager.Create(owner.Position, template);
        player.scale = 1;
        WolfVisual.SetLayer(player.instance, manager.gameObject.layer);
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
        owner.firstPersonMap.view.center = owner.Position;
        var gps = owner.firstPersonMap.GetComponent<UserLocation>();
        if (gps) gps.allowUpdateLocation = true;
    }
    private void Update()
    {
        GetComponent<Image>().raycastTarget = !owner.IsInXRView && !owner.IsAuthoring;
        UpdateGestures();
        if (overviewCanvas) overviewCanvas.gameObject.SetActive(!owner.IsInXRView && !owner.IsAuthoring);
        overviewPlayer.location = owner.Position; overviewPlayer.enabled = owner.HasLocation;
        if (player?.instance) { player.location = owner.Position; player.enabled = owner.HasLocation && !owner.IsInXRView; }
    }
    private void OnDestroy()
    {
        if (owner && owner.firstPersonMap && player != null) owner.firstPersonMap.marker3DManager.Remove(player);
        if (owner && owner.map && overviewPlayer != null) owner.map.marker2DManager.Remove(overviewPlayer);
        if (squareTexture) Destroy(squareTexture);
        if (template) Destroy(template);
        if (red) Destroy(red);
        if (overviewFrame && overviewParent) overviewFrame.SetParent(overviewParent, false);
        if (overviewCanvas) Destroy(overviewCanvas.gameObject);
    }
}
