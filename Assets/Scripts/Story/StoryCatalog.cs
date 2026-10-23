using System;
using System.Collections.Generic;
using OnlineMaps;
using UnityEngine;

[Serializable]
public class StoryStop
{
    public string id;
    public string title;
    public double latitude;
    public double longitude;
    public float radiusMeters = 10;
    public string audioUrl;
    public string localAudioLabel;
    public GeoPoint Location => new GeoPoint(longitude, latitude);
}

[Serializable]
public class StoryCatalog
{
    public int version = 1;
    public string routeId = "aurora";
    public bool ordered;
    public List<StoryStop> stops = new List<StoryStop>();

    public static StoryCatalog Parse(string json)
    {
        var catalog = JsonUtility.FromJson<StoryCatalog>(json);
        if (catalog == null || catalog.version != 1 || string.IsNullOrWhiteSpace(catalog.routeId) ||
            catalog.stops == null || catalog.stops.Count == 0)
            throw new ArgumentException("Expected a version 1 catalog, routeId and at least one stop.");
        var ids = new HashSet<string>();
        foreach (var stop in catalog.stops)
        {
            if (stop == null || string.IsNullOrWhiteSpace(stop.id) || !ids.Add(stop.id) ||
                string.IsNullOrWhiteSpace(stop.title) ||
                double.IsNaN(stop.latitude) || double.IsNaN(stop.longitude) ||
                Math.Abs(stop.latitude) > 90 || Math.Abs(stop.longitude) > 180 ||
                float.IsNaN(stop.radiusMeters) || stop.radiusMeters < 1 || stop.radiusMeters > 500 ||
                (string.IsNullOrWhiteSpace(stop.audioUrl) && string.IsNullOrWhiteSpace(stop.localAudioLabel)))
                throw new ArgumentException("Invalid stop: unique id, title, coordinates, 1–500m radius and audio are required.");
            if (!string.IsNullOrWhiteSpace(stop.audioUrl) && !IsHttps(stop.audioUrl))
                throw new ArgumentException("Audio URLs must be absolute HTTPS URLs.");
        }
        return catalog;
    }

    public static bool IsHttps(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == "https";
}
