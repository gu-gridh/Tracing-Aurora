using OnlineMaps;
using UnityEngine;

// Disabled until live building downloads are reliable enough for the walk.
[DisallowMultipleComponent]
public class BuildingsReady : MonoBehaviour
{
    private void Awake()
    {
        var buildings = GetComponent<Buildings>();
        if (buildings) buildings.enabled = false;
    }
}
