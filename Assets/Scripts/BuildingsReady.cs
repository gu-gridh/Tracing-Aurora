using System.Collections;
using OnlineMaps;
using OnlineMaps.Webservices;
using UnityEngine;

[DisallowMultipleComponent]
public class BuildingsReady : MonoBehaviour
{
    public float timeoutSeconds = 15;
    private Buildings buildings;
    private int server;
    private readonly OSMOverpassServer[] servers = { OSMOverpassServer.kumiSystems, OSMOverpassServer.main };

    private IEnumerator Start()
    {
        buildings = GetComponent<Buildings>();
        var map = GetComponent<Map>();
        if (!buildings || !map) yield break;
        buildings.enabled = false;
        float started = Time.realtimeSinceStartup;
        while (map.view == null || !(map.control is ControlBaseDynamicMesh))
        {
            if (timeoutSeconds > 0 && Time.realtimeSinceStartup - started >= timeoutSeconds)
            {
                Debug.LogWarning("Buildings remain disabled: map initialization timed out.", this);
                yield break;
            }
            yield return null;
        }
        OSMOverpassRequest.InitOSMServer(servers[server]);
        WebRequest.OnCreateRequest += SetTimeout;
        buildings.OnRequestFailed += RequestFailed;
        yield return null;
        // Buildings requests the current viewport and refreshes it on pan/zoom.
        buildings.enabled = true;
    }
    private void RequestFailed()
    {
        server = (server + 1) % servers.Length;
        OSMOverpassRequest.InitOSMServer(servers[server]);
        Debug.LogWarning("Live building download failed; retrying the visible map area on another server. " + buildings.osmRequest?.www?.error, this);
    }
    private void SetTimeout(WebRequest request)
    {
        if (request.url.Contains("/api/interpreter")) request.request.timeout = 30;
    }
    private void OnDestroy()
    {
        WebRequest.OnCreateRequest -= SetTimeout;
        if (buildings) buildings.OnRequestFailed -= RequestFailed;
    }
}
