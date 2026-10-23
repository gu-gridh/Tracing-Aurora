using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Assertions;

public static class StoryContentChecks
{
    [MenuItem("Aurora/Run Content Checks")]
    public static void Run()
    {
        var json = Resources.Load<TextAsset>("story").text;
        var catalog = StoryCatalog.Parse(json);
        Assert.IsTrue(catalog.stops.Count > 0);
        var original = catalog.stops[0];
        Assert.AreEqual(original.longitude, original.Location.longitude);
        Assert.AreEqual(original.latitude, original.Location.latitude);
        Assert.IsTrue(StoryCatalog.IsHttps("https://example.com/story.json"));
        Assert.IsFalse(StoryCatalog.IsHttps("http://example.com/story.json"));
        Reject("{}");
        Reject("not json");
        catalog.stops.Add(original);
        Reject(JsonUtility.ToJson(catalog));
        catalog = StoryCatalog.Parse(json);
        catalog.stops[0].latitude = 91;
        Reject(JsonUtility.ToJson(catalog));
        catalog = StoryCatalog.Parse(json);
        catalog.stops[0].radiusMeters = 0;
        Reject(JsonUtility.ToJson(catalog));
        catalog = StoryCatalog.Parse(json);
        catalog.stops[0].audioUrl = "http://example.com/audio.mp3";
        Reject(JsonUtility.ToJson(catalog));
        catalog = StoryCatalog.Parse(json);
        catalog.stops[0].audioUrl = "";
        catalog.stops[0].localAudioLabel = "";
        Reject(JsonUtility.ToJson(catalog));
        Debug.Log("Aurora content checks passed: round trip, coordinate order, IDs, bounds, radius and audio URLs.");
    }

    private static void Reject(string json)
    {
        try { StoryCatalog.Parse(json); }
        catch (ArgumentException) { return; }
        throw new Exception("Expected invalid catalog to be rejected: " + json);
    }
}
