using System.Collections;
using System.IO;
using System.Linq;
using OnlineMaps;
using UnityEditor;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.EventSystems;

public static class MapExperienceChecks
{
    [MenuItem("Aurora/Check Map Experience (Play Mode)")]
    public static void Run()
    {
        var owner = Object.FindFirstObjectByType<MapControl>();
        if (!Application.isPlaying || !owner) { Debug.LogWarning("Enter Play Mode first."); return; }
        owner.StartCoroutine(Check(owner));
    }
    private static IEnumerator Check(MapControl owner)
    {
        owner.ExitXRView();
        float dwell = owner.arrivalDwellSeconds;
        owner.arrivalDwellSeconds = 10000;
        yield return null;
        var map = owner.firstPersonMap;
        var navigation = Object.FindFirstObjectByType<MapNavigation>();
        Assert.IsNotNull(navigation);
        Assert.AreEqual(owner.mapCamera, map.control3D.activeCamera);
        Assert.AreNotEqual(owner.xrOriginCamera, map.control3D.activeCamera);
        Assert.AreEqual(ShowMarkerTooltip.none, map.showMarkerTooltip);
        var orbit = map.GetComponent<CameraOrbit>();
        float angle = orbit.rotation.y;
        navigation.Rotate(new Vector2(80, 0));
        Assert.IsTrue(orbit.rotation.y != angle, "Rotation must change heading.");
        float zoom = map.view.zoom;
        navigation.Zoom(-.5f);
        Assert.IsTrue(map.view.zoom < zoom, "Zoom out must change map scale.");
        navigation.Zoom(.5f);
        var start = map.view.center;
        var pointer = new PointerEventData(EventSystem.current) { position = new Vector2(Screen.width * .5f, Screen.height * .3f) };
        navigation.OnBeginDrag(pointer);
        pointer.position += new Vector2(60, 0);
        navigation.OnDrag(pointer);
        Assert.IsTrue(start.Distance(map.view.center) > .00001, "Dragging must move the map.");
        navigation.Recenter();
        Assert.IsTrue(System.Math.Abs(owner.Position.x - map.view.center.x) < 1e-9 && System.Math.Abs(owner.Position.y - map.view.center.y) < 1e-9, "Recenter must return to the player.");
        yield return MapDirectionChecks.Run(owner, navigation);
        var companion = owner.GetComponent<MapWolfCompanion>();
        companion.GuideTo(owner.Catalog.stops[0].Location, owner.Catalog.stops[1]);
        yield return new WaitForSeconds(1);
        bool wolf = false, square = false;
        Assert.IsNotNull(owner.playerMapIcon);
        Assert.IsNotNull(owner.directionArrowModel, "Direction model must be assigned.");
        foreach (var marker in map.marker3DManager.items.ToArray())
        {
            if (!marker.instance) continue;
            if (marker.instance.GetComponent<WolfAnimationDriver>())
            {
                wolf = marker.instance.activeSelf;
                var animator = marker.instance.GetComponentInChildren<Animator>();
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"), "Moving guide must use Walk.");
                var skin = marker.instance.GetComponentInChildren<SkinnedMeshRenderer>();
                var rotations = System.Array.ConvertAll(skin.bones, bone => bone.localRotation);
                yield return new WaitForSeconds(.2f);
                bool changed = false;
                for (int i = 0; i < rotations.Length; i++)
                    changed |= Quaternion.Angle(rotations[i], skin.bones[i].localRotation) > .1f;
                Assert.IsTrue(changed, "Walking must animate the bones, not just slide the marker.");
                Assert.IsNotNull(marker.instance.transform.Find("Base ring"), "Guide needs a base ring.");
                marker.instance.SetActive(false);
                marker.instance.SetActive(true);
                yield return new WaitForSeconds(.2f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"), "Walk must resume after marker visibility changes.");
                Assert.IsTrue(marker.location.Distance(owner.Catalog.stops[0].Location) * 1000 > .5, "The guide must walk after a story.");
            }
            if (marker.instance.name.Contains("Player peg")) square = marker.instance.activeSelf;
        }
        Assert.IsTrue(wolf, "Map wolf must be visible.");
        Assert.IsTrue(square, "Player peg must be visible.");
        companion.StopGuiding();
        var loader = map.GetComponent<Buildings>();
        Assert.IsFalse(loader.enabled, "Live buildings are disabled for now.");
        owner.ExitXRView();
        owner.GetComponent<StoryAuthoringPanel>().Open();
        Assert.IsTrue(owner.IsAuthoring, "Story editor must open.");
        yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot("/tmp/aurora-editor-check.png");
        File.WriteAllText("/tmp/aurora-map-check.txt", $"PASS: pan, rotate, zoom, recenter, walking bone animation, walk after hide/show, guide ring, buildings disabled, story editor.");
        owner.arrivalDwellSeconds = dwell;
        Debug.Log("Aurora map experience checks passed.");
    }
}
