using System.Collections;
using System.Reflection;
using OnlineMaps;
using UnityEngine;
using UnityEngine.Assertions;

public static class MapDirectionChecks
{
    public static IEnumerator Run(MapControl owner, MapNavigation navigation)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var positionField = typeof(MapControl).GetField("position", flags);
        var arrow = (GameObject)typeof(MapNavigation).GetField("arrow", flags).GetValue(navigation);
        var player = (Marker3D)typeof(MapNavigation).GetField("player", flags).GetValue(navigation);
        var gps = UserLocation.instance;
        var position = owner.Position;
        float heading = gps.emulatedCompass, trueHeading = gps.trueHeading;
        float zoom = owner.firstPersonMap.view.zoom;
        var next = owner.NextStop(position);
        try
        {
            positionField.SetValue(owner, new GeoPoint(next.longitude, next.latitude - .001));
            gps.emulatedCompass = gps.trueHeading = 0;
            yield return new WaitForSeconds(.5f);
            Assert.IsTrue(arrow.activeSelf, "Arrow must appear away from the stop.");
            var rotation = arrow.transform.localRotation;
            gps.emulatedCompass = gps.trueHeading = 90;
            yield return new WaitForSeconds(.5f);
            Assert.IsTrue(Quaternion.Angle(rotation, arrow.transform.localRotation) > 80, "Turning the device must rotate the arrow.");
            positionField.SetValue(owner, next.Location);
            yield return null;
            yield return null;
            Assert.IsFalse(arrow.activeSelf, "Arrow must hide within five metres.");
            float scale = player.scale;
            owner.firstPersonMap.view.zoom = zoom - 1;
            yield return new WaitForSeconds(.3f);
            Assert.IsTrue(player.scale > scale, "Pawn must remain readable when zooming out.");
            var mesh = player.instance.transform.Find("Base ring").GetComponent<MeshFilter>().sharedMesh;
            foreach (var vertex in mesh.vertices)
            {
                float radius = new Vector2(vertex.x, vertex.z).magnitude;
                Assert.IsTrue(Mathf.Abs(radius - .885f) < .001f || Mathf.Abs(radius - 1.065f) < .001f, "Ring edges must have even radii.");
            }
            // Test XR must use the same destination for the wolf and arrow without saving completion.
            typeof(MapControl).GetField("current", flags).SetValue(owner, next);
            typeof(MapControl).GetField("testingXR", flags).SetValue(owner, true);
            typeof(MapControl).GetMethod("Finish", flags).Invoke(owner, new object[] { true });
            yield return new WaitForSeconds(.2f);
            Assert.AreNotEqual(next, owner.DirectionStop, "Finishing a preview must advance the arrow target.");
            Assert.IsTrue(arrow.activeSelf, "Arrow must reappear for the next stop after narration.");
            Debug.Log("Direction checks passed: compass turn, five-metre hiding, pawn zoom scale, even ring.");
        }
        finally
        {
            typeof(MapControl).GetField("guideDestination", flags).SetValue(owner, null);
            positionField.SetValue(owner, position);
            gps.emulatedCompass = heading; gps.trueHeading = trueHeading;
            owner.firstPersonMap.view.zoom = zoom;
        }
    }
}
