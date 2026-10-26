using OnlineMaps;
using UnityEngine;

public partial class MapNavigation
{
    private Marker2D overviewPlayer;
    private GameObject arrow;
    private Mesh playerRing;
    private UserLocation compass;

    private void CreatePlayer()
    {
        if (owner.playerMapIcon)
        {
            overviewPlayer = owner.map.marker2DManager.Create(owner.Position, owner.playerMapIcon, "You");
            overviewPlayer.align = Align.Bottom;
            overviewPlayer.scale = 110f / Mathf.Max(owner.playerMapIcon.width, owner.playerMapIcon.height);
        }
        if (owner.playerMapModel)
        {
            template = WolfVisual.Create(owner.playerMapModel, 1.5f, "Player peg", false);
            red = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = Color.red };
            playerRing = MapMarkerVisual.CreateRing(template.transform, red, 1.5f);
            template.SetActive(false);
            var manager = owner.firstPersonMap.marker3DManager;
            player = manager.Create(owner.Position, template);
            player.sizeType = Marker3D.SizeType.meters;
            player.scale = 1;
            WolfVisual.SetLayer(player.instance, manager.gameObject.layer);
        }
        compass = UserLocation.instance;
        if (owner.directionArrowModel)
        {
            arrow = WolfVisual.Create(owner.directionArrowModel, .18f, "Next story direction", false);
            arrow.transform.SetParent(owner.mapCamera.transform, false);
            WolfVisual.SetLayer(arrow, owner.firstPersonMap.gameObject.layer);
        }
    }

    private void UpdatePlayer()
    {
        bool visible = owner.HasLocation && !owner.IsInXRView && !owner.IsAuthoring;
        if (player?.instance)
        {
            player.location = owner.Position;
            player.enabled = visible;
            player.scale = MapMarkerVisual.ReadableHeight(owner.firstPersonMap, owner.mapCamera, player.instance.transform, 1.5f) / 1.5f;
        }
        if (overviewPlayer != null)
        {
            overviewPlayer.enabled = visible;
            if (overviewPlayer.location.Distance(owner.Position) > .0001)
            {
                overviewPlayer.location = owner.Position;
                owner.map.Redraw();
            }
        }
        if (!arrow) return;
        var next = owner.DirectionStop;
        arrow.SetActive(visible && next != null && owner.Position.Distance(next.Location) * 1000 > 5);
        if (!arrow.activeSelf) return;
        var camera = owner.mapCamera;
        // Bearing is geographic, independent of map panning and orbit rotation.
        double latitude = owner.Position.y * Mathf.Deg2Rad;
        double targetLatitude = next.latitude * Mathf.Deg2Rad;
        double longitude = (next.longitude - owner.Position.x) * Mathf.Deg2Rad;
        float bearing = (float)(System.Math.Atan2(System.Math.Sin(longitude) * System.Math.Cos(targetLatitude),
            System.Math.Cos(latitude) * System.Math.Sin(targetLatitude) -
            System.Math.Sin(latitude) * System.Math.Cos(targetLatitude) * System.Math.Cos(longitude)) * Mathf.Rad2Deg);
        float heading = compass ? compass.trueHeading : 0;
        float angle = Mathf.DeltaAngle(heading, bearing);
        arrow.transform.position = camera.ViewportToWorldPoint(new Vector3(.5f, .88f, 2));
        arrow.transform.localRotation = Quaternion.Slerp(arrow.transform.localRotation,
            Quaternion.Euler(0, 0, -angle), 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime));
    }
}
