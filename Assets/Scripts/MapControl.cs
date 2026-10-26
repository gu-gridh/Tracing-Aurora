using System;
using System.Collections;
using System.Collections.Generic;
using OnlineMaps;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Coordinates the encounter; content, narration and map visuals own their lifecycles.
public partial class MapControl : MonoBehaviour
{
    public Map map;
    public Map firstPersonMap;
    [Header("Arrival")]
    public float enterDistanceMeters = 10;
    public float exitDistanceMeters = 15;
    public float switchCooldownSeconds = 2;
    public float arrivalDwellSeconds = 2;
    [Header("Content")]
    [Tooltip("HTTPS JSON endpoint. Empty uses Resources/story.json. Checked every 60 seconds.")]
    public string catalogUrl;
    [Header("View Switching")]
    public Camera xrOriginCamera;
    public Camera mapCamera;
    public GameObject enterXRButton;
    public GameObject closeXRButton;
    [Tooltip("Optional map-only UI to hide during narration.")]
    public GameObject mapUI;
    [Header("Automatic AR placement")]
    public XRRayInteractor arInteractor;
    public Transform xrCamera;
    public GameObject wolfPrefab;
    public bool requireHorizontalUpSurface = true;
    public float placementTimeoutSeconds = 30;
    [Min(0.8f)] public float wolfSpawnDistanceMeters = 2;
    [Min(0.1f)] public float wolfHeightMeters = 0.9f;
    [Header("Audio")]
    public AudioSource audioSource;
    [Serializable]
    public class MarkerAudio { public string label; public AudioClip clip; }
    public List<MarkerAudio> markerAudio = new();
    [Header("Wolf")]
    public GameObject spawnInstructionUI;
    public GameObject wolfActionButton;
    public string wolfAnimatorTriggerName = "Action";
    public bool showMapWolf = true;
    public Texture2D playerMapIcon;
    public GameObject playerMapModel;
    public GameObject directionArrowModel;
    public Texture2D wolfMapIcon;
    public Texture2D wolfPawTexture;
    [Tooltip("Companion height in geographic metres; independent of the model import scale.")]
    [Min(0.1f)] public float mapWolfHeightMeters = 0.6f;
    [Tooltip("Slow, constant speed toward the next story, in metres per second.")]
    [Min(0.01f)] public float mapWolfSpeedMetersPerSecond = 1.5f;
    public string Status { get; private set; }
    public bool IsInXRView { get; private set; }

    private UserLocation gps;
    private StoryContent content;
    private StoryNarration narration;
    private StoryMapMarkers markers;
    private StoryCatalog catalog;
    private StoryStop current, candidate, suppressed;
    private GeoPoint position;
    private bool hasPosition, paused, mapWasEnabled, uiWasActive;
    private float candidateSince, cooldownUntil;
    private GameObject wolf;
    private Coroutine encounter;
    private ARPlaneManager planes;
    private float noticeUntil;
    private bool testingXR;

    private void Start()
    {
        gps = UserLocation.instance;
        if (!gps || !map || !xrOriginCamera || !mapCamera || !xrCamera || !wolfPrefab || !audioSource)
        {
            Debug.LogError("MapControl: assign GPS, map, cameras, wolf prefab and audio source.");
            enabled = false;
            return;
        }
        // Each map has its own camera. Keep the XR camera exclusively under AR tracking.
        if (firstPersonMap && firstPersonMap.control3D) firstPersonMap.control3D.activeCamera = mapCamera;
        xrOriginCamera.cullingMask &= ~((1 << map.gameObject.layer) | (firstPersonMap ? 1 << firstPersonMap.gameObject.layer : 0));
        content = gameObject.AddComponent<StoryContent>();
        narration = gameObject.AddComponent<StoryNarration>();
        markers = gameObject.AddComponent<StoryMapMarkers>();
        planes = xrCamera.GetComponentInParent<ARPlaneManager>();
        content.Initialize(catalogUrl);
        gps.OnLocationChanged += OnLocation;
        if (gps.useGPSEmulator) OnLocation(gps.emulatedLocation);
        else if (Input.location.status == LocationServiceStatus.Running)
            OnLocation(new GeoPoint(Input.location.lastData.longitude, Input.location.lastData.latitude));
        xrOriginCamera.enabled = false;
        RefreshUI();
        if (showMapWolf) gameObject.AddComponent<MapWolfCompanion>().Initialize(this, gps);
        gameObject.AddComponent<StoryHUD>().Initialize(this);
    }

    private void OnLocation(GeoPoint point)
    {
        position = point;
        hasPosition = true;
    }

    private void Update()
    {
        if (paused || content == null) return;
        RefreshUI();
        if (current == null && content.Pending != null)
        {
            catalog = content.TakePending();
            markers.Rebuild(catalog, markerAudio);
            candidate = null;
        }
        if (IsAuthoring || !hasPosition || current != null || catalog == null || Time.unscaledTime < cooldownUntil) return;
        // Do not arrive on a stale GPS fix; editor emulation deliberately remains stationary.
        if (!gps.useGPSEmulator && (Input.location.status != LocationServiceStatus.Running ||
            DateTimeOffset.UtcNow.ToUnixTimeSeconds() - Input.location.lastData.timestamp > 20 ||
            Input.location.lastData.horizontalAccuracy > 30)) { candidate = null; return; }
        if (suppressed != null && position.Distance(suppressed.Location) * 1000 >
            suppressed.radiusMeters + Mathf.Max(1, exitDistanceMeters - enterDistanceMeters)) suppressed = null;
        StoryStop next = null;
        double nearest = double.MaxValue;
        foreach (var stop in catalog.stops)
        {
            if (IsCompleted(stop)) continue;
            double distance = position.Distance(stop.Location) * 1000;
            if (stop.id != suppressed?.id && distance <= stop.radiusMeters && distance < nearest)
            { next = stop; nearest = distance; }
            if (catalog.ordered) break;
        }
        if (next != candidate) { candidate = next; candidateSince = Time.unscaledTime; }
        if (candidate != null && Time.unscaledTime - candidateSince >= arrivalDwellSeconds) EnterXRView();
    }

    public void EnterXRView()
    {
        if (current != null || candidate == null) return;
        current = candidate; // Freeze identity while walking or downloading.
        candidate = null;
        encounter = StartCoroutine(Encounter());
    }

    private IEnumerator Encounter()
    {
        Status = "Loading story…";
        yield return narration.Load(current, markerAudio);
        if (!narration.Clip) { Status = "Story audio unavailable. Leave the area and return to retry."; Finish(false); yield break; }
        SetView(true);
        Status = "Finding a place for your guide…";
        float placementElapsed = 0;
        while (!wolf)
        {
            if (!planes || !planes.enabled)
            { Status = "Ground detection is unavailable. Check the AR Plane Manager on the XR rig."; Finish(false); yield break; }
            if (ARSession.state != ARSessionState.SessionTracking)
                Status = "Move your phone slowly while the camera finds its surroundings.";
            else if (placementElapsed > 4)
                Status = "Slowly scan the ground ahead. Your guide will appear automatically.";
            if (!paused && ARSession.state == ARSessionState.SessionTracking && TryPlacement(out Pose pose))
            {
                wolf = WolfVisual.Create(wolfPrefab, wolfHeightMeters, "AR Story Wolf");
                wolf.transform.SetPositionAndRotation(pose.position, pose.rotation);
                WolfVisual.SetLayer(wolf, 0);
                xrOriginCamera.cullingMask |= 1;
                Debug.Log($"AR wolf placed at {pose.position}, height {wolfHeightMeters:0.00}m, camera {xrCamera.position}");
                break;
            }
            if (ARSession.state == ARSessionState.Unsupported || placementElapsed > placementTimeoutSeconds)
            { Status = "No ground found yet. Tap Try again and slowly scan the ground ahead."; Finish(false); yield break; }
            if (!paused) placementElapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        yield return null;
        float visibilityWait = 0;
        while (!WolfVisual.IsInView(wolf, xrOriginCamera))
        {
            Status = "Your guide is on the ground ahead. Tilt your phone down slightly to see it.";
            if (!paused) visibilityWait += Time.unscaledDeltaTime;
            if (visibilityWait > placementTimeoutSeconds)
            { Status = "Your guide was outside the camera view. Tap Try again to place it again."; Finish(false); yield break; }
            yield return null;
        }
        RefreshUI();
        audioSource.loop = false;
        audioSource.clip = narration.Clip;
        audioSource.Play();
        Status = current.title;
        float playedSeconds = 0;
        float duration = audioSource.clip.length / Mathf.Max(0.01f, audioSource.pitch);
        yield return null;
        while (paused || AudioListener.pause || audioSource.isPlaying)
        {
            if (!paused && !AudioListener.pause && audioSource.isPlaying) playedSeconds += Time.unscaledDeltaTime;
            yield return null;
        }
        bool completed = playedSeconds >= duration - 0.25f;
        if (!completed) Status = "Audio was interrupted. Leave the area and return to retry.";
        Finish(completed);
    }

    private bool TryPlacement(out Pose pose)
    {
        return WolfGroundPlacement.TryFind(planes, xrCamera, wolfSpawnDistanceMeters, out pose);
    }

    public void ExitXRView()
    {
        if (encounter != null) StopCoroutine(encounter);
        Finish(false);
    }

    private void Finish(bool completed)
    {
        if (current != null)
        {
            if (completed && !testingXR)
            {
                PlayerPrefs.SetInt(ProgressKey(current), 1); PlayerPrefs.Save();
                Status = null;
                var next = NextStop(current.Location);
                guideDestination = next;
                GetComponent<MapWolfCompanion>()?.GuideTo(current.Location, next);
            }
            suppressed = current;
        }
        if (testingXR && completed)
        {
            Status = null;
            var next = catalog.stops.Find(stop => stop.id != current.id && !IsCompleted(stop));
            guideDestination = next;
            GetComponent<MapWolfCompanion>()?.GuideTo(current.Location, next);
        }
        testingXR = false;
        noticeUntil = completed ? 0 : Time.unscaledTime + 8;
        current = candidate = null;
        encounter = null;
        cooldownUntil = Time.unscaledTime + Mathf.Max(0, switchCooldownSeconds);
        if (audioSource) { audioSource.Stop(); audioSource.clip = null; }
        if (narration) narration.Release();
        if (wolf) Destroy(wolf);
        wolf = null;
        SetView(false);
    }

    private string ProgressKey(StoryStop stop) => "Story.Completed." + catalog.routeId + "." + stop.id;
    private bool IsCompleted(StoryStop stop) => PlayerPrefs.GetInt(ProgressKey(stop)) == 1;
    public void ResetProgress()
    {
        ExitXRView();
        if (catalog != null) foreach (var stop in catalog.stops) PlayerPrefs.DeleteKey(ProgressKey(stop));
        PlayerPrefs.Save();
        suppressed = null;
        GetComponent<MapWolfCompanion>()?.StopGuiding();
    }

    private void SetView(bool ar)
    {
        if (ar == IsInXRView) { RefreshUI(); return; }
        if (ar)
        {
            mapWasEnabled = mapCamera.enabled; uiWasActive = mapUI && mapUI.activeSelf;
        }
        // Disabling the map destroys marker instances and downloaded buildings.
        if (firstPersonMap)
        {
            var input = firstPersonMap.GetComponent<MouseController>();
            if (input) input.allowUserControl = !ar;
        }
        IsInXRView = ar;
        xrOriginCamera.enabled = ar;
        mapCamera.enabled = ar ? false : mapWasEnabled;
        if (mapUI) mapUI.SetActive(ar ? false : uiWasActive);
        var arListener = xrOriginCamera.GetComponent<AudioListener>();
        var mapListener = mapCamera.GetComponent<AudioListener>();
        if (arListener && mapListener) { arListener.enabled = ar; mapListener.enabled = !ar; }
        RefreshUI();
    }

    private void RefreshUI()
    {
        if (enterXRButton) enterXRButton.SetActive(false);
        if (closeXRButton) closeXRButton.SetActive(false);
        if (spawnInstructionUI) spawnInstructionUI.SetActive(false);
        if (wolfActionButton) wolfActionButton.SetActive(IsInXRView && wolf);
    }
    public void PlayWolfAnimation() { if (wolf) wolf.GetComponent<WolfAnimationDriver>()?.PlayIdle(); }
    private void OnApplicationPause(bool value)
    {
        paused = value;
        if (!audioSource || !IsInXRView) return;
        if (value) audioSource.Pause(); else audioSource.UnPause();
    }
    private void OnDisable() { if (content) ExitXRView(); }
    private void OnDestroy() { if (gps) gps.OnLocationChanged -= OnLocation; }
}
