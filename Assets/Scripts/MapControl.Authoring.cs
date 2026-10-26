using System;
using OnlineMaps;
using UnityEngine;

public partial class MapControl
{
    private StoryStop guideDestination;
    public StoryStop DirectionStop => guideDestination != null && catalog != null &&
        catalog.stops.Contains(guideDestination) && !IsCompleted(guideDestination)
        ? guideDestination : NextStop(position);
    public bool IsAuthoring { get; set; }
    public bool IsBusy => current != null;
    public bool HasLocation => hasPosition;
    public GeoPoint Position => position;
    public StoryCatalog Catalog => catalog;
    public string StorySource => content ? content.Source : "Loading stories";
    public bool CanRetry => !IsBusy && suppressed != null && !IsCompleted(suppressed) &&
        hasPosition && position.Distance(suppressed.Location) * 1000 <= suppressed.radiusMeters;
    public string Hint
    {
        get
        {
            if (IsBusy || Time.unscaledTime < noticeUntil) return Status;
            if (!hasPosition) return "Finding your location. Check that location access is allowed.";
            if (!gps.useGPSEmulator && Input.location.status != LocationServiceStatus.Running) return "Waiting for GPS. Check location access.";
            if (!gps.useGPSEmulator && (Input.location.lastData.horizontalAccuracy > 30 ||
                DateTimeOffset.UtcNow.ToUnixTimeSeconds() - Input.location.lastData.timestamp > 20))
                return "Waiting for a more accurate GPS position.";
            if (catalog == null) return "Loading your stories…";
            var next = NextStop(position);
            if (next == null) return "You’ve heard every story on this walk.";
            double metres = position.Distance(next.Location) * 1000;
            if (CanRetry) return "You’re at a story stop. Tap Try again to meet your guide.";
            return metres <= next.radiusMeters ? "You’ve arrived. Stay here for a moment…" :
                $"{next.title} · {metres:0} m away\nStories begin within {next.radiusMeters:0} m of their marker.";
        }
    }
    public StoryStop NextStop(GeoPoint from)
    {
        StoryStop next = null;
        double distance = double.MaxValue;
        if (catalog == null) return null;
        foreach (var stop in catalog.stops)
        {
            if (IsCompleted(stop)) continue;
            double metres = from.Distance(stop.Location);
            if (metres < distance) { distance = metres; next = stop; }
            if (catalog.ordered) break;
        }
        return next;
    }
    public void TestXR()
    {
        if (!enabled || IsBusy || IsAuthoring || catalog == null || catalog.stops.Count == 0) return;
        testingXR = true;
        current = catalog.stops[0];
        candidate = null;
        SetView(true);
        encounter = StartCoroutine(Encounter());
    }

    public void RetryArrival()
    {
        if (!CanRetry) return;
        suppressed = null; candidate = null; cooldownUntil = 0; noticeUntil = 0;
    }
    public void SaveLocalStories(StoryCatalog value)
    {
        if (IsBusy) throw new InvalidOperationException("Finish the story before editing.");
        content.SaveLocal(value);
        var pending = content.TakePending();
        if (pending != null) catalog = pending;
        markers.Rebuild(catalog, markerAudio);
        map.Redraw();
        if (firstPersonMap) firstPersonMap.Redraw();
        suppressed = candidate = null;
        GetComponent<MapWolfCompanion>()?.StopGuiding();
    }
    public void FocusStory(StoryStop stop)
    {
        foreach (var target in new[] { map, firstPersonMap })
        {
            if (!target) continue;
            var location = target.GetComponent<UserLocation>();
            if (location) location.allowUpdateLocation = false;
            target.view.center = stop.Location;
            target.Redraw();
        }
    }
    public void RestorePublishedStories(bool bundledOnly = false)
    {
        content.RestorePublished(bundledOnly);
        suppressed = candidate = null;
        GetComponent<MapWolfCompanion>()?.StopGuiding();
    }

}
