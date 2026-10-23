using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

// Download into a pending catalog. MapControl applies it only between encounters.
public class StoryContent : MonoBehaviour
{
    public StoryCatalog Pending { get; private set; }
    public string Status { get; private set; }
    public string Source { get; private set; }
    public bool HasLocalOverride { get; private set; }
    private string LocalPath => Path.Combine(Application.persistentDataPath, "story-local.json");
    private string url;
    private string lastJson;
    private string CachePath => Path.Combine(Application.persistentDataPath, "story-catalog.json");

    public void Initialize(string catalogUrl)
    {
        url = catalogUrl;
        var bundled = Resources.Load<TextAsset>("story");
        if (bundled) Accept(bundled.text, "Bundled story.json");
        if (!string.IsNullOrWhiteSpace(url))
        {
            try
            {
                if (PlayerPrefs.GetString("Story.CacheSource") == url && File.Exists(CachePath))
                    Accept(File.ReadAllText(CachePath), "Cached published stories");
            }
            catch (Exception e) { Debug.LogWarning("Story cache: " + e.Message); }
            StartCoroutine(RefreshLoop());
        }
        try
        {
            if (File.Exists(LocalPath) && Accept(File.ReadAllText(LocalPath), "Saved stories on this device")) HasLocalOverride = true;
        }
        catch (Exception e) { Debug.LogWarning("Local stories: " + e.Message); }
    }

    public void SaveLocal(StoryCatalog catalog)
    {
        string json = JsonUtility.ToJson(catalog, true);
        StoryCatalog.Parse(json);
        File.WriteAllText(LocalPath + ".tmp", json);
        if (File.Exists(LocalPath)) File.Replace(LocalPath + ".tmp", LocalPath, null);
        else File.Move(LocalPath + ".tmp", LocalPath);
        HasLocalOverride = true;
        Accept(json, "Saved stories on this device");
    }

    public void RestorePublished(bool bundledOnly = false)
    {
        string json = Resources.Load<TextAsset>("story").text;
        string source = "Bundled story.json";
        if (!bundledOnly && !string.IsNullOrWhiteSpace(url) && PlayerPrefs.GetString("Story.CacheSource") == url && File.Exists(CachePath))
        { json = File.ReadAllText(CachePath); source = "Cached published stories"; }
        StoryCatalog.Parse(json);
        if (File.Exists(LocalPath)) File.Delete(LocalPath);
        HasLocalOverride = false;
        lastJson = null;
        Accept(json, source);
    }

    public StoryCatalog TakePending()
    {
        var value = Pending;
        Pending = null;
        return value;
    }

    private bool Accept(string json, string source)
    {
        try
        {
            var catalog = StoryCatalog.Parse(json);
            if (lastJson != json) Pending = catalog;
            lastJson = json;
            Source = source;
            Status = "Story content ready";
            return true;
        }
        catch (Exception e)
        {
            Status = "Invalid story content: " + e.Message;
            Debug.LogWarning(Status);
            return false;
        }
    }

    private IEnumerator RefreshLoop()
    {
        if (!StoryCatalog.IsHttps(url))
        {
            Debug.LogError("Story catalog URL must use HTTPS.");
            yield break;
        }
        while (true)
        {
            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = 20;
                yield return request.SendWebRequest();
                if (!HasLocalOverride && request.result == UnityWebRequest.Result.Success && Accept(request.downloadHandler.text, "Published stories"))
                {
                    try
                    {
                        File.WriteAllText(CachePath + ".tmp", request.downloadHandler.text);
                        if (File.Exists(CachePath)) File.Delete(CachePath);
                        File.Move(CachePath + ".tmp", CachePath);
                        PlayerPrefs.SetString("Story.CacheSource", url);
                        PlayerPrefs.Save();
                    }
                    catch (Exception e) { Debug.LogWarning("Could not cache story: " + e.Message); }
                }
                else if (!HasLocalOverride) Status = "Using previous story content; refresh failed.";
            }
            yield return new WaitForSecondsRealtime(60);
        }
    }
}
