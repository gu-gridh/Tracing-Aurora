using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class StoryNarration : MonoBehaviour
{
    public AudioClip Clip { get; private set; }
    private AudioClip downloaded;
    private UnityWebRequest request;

    public IEnumerator Load(StoryStop stop, List<MapControl.MarkerAudio> localAudio)
    {
        Release();
        if (string.IsNullOrWhiteSpace(stop.audioUrl))
        {
            Clip = localAudio.Find(entry => entry != null && entry.label == stop.localAudioLabel)?.clip;
            yield break;
        }
        string path = new Uri(stop.audioUrl).AbsolutePath.ToLowerInvariant();
        AudioType type = path.EndsWith(".mp3") ? AudioType.MPEG : path.EndsWith(".wav") ? AudioType.WAV : AudioType.OGGVORBIS;
        request = UnityWebRequestMultimedia.GetAudioClip(stop.audioUrl, type);
        request.timeout = 30;
        yield return request.SendWebRequest();
        if (request.result == UnityWebRequest.Result.Success)
        {
            try { Clip = downloaded = DownloadHandlerAudioClip.GetContent(request); }
            catch (Exception e) { Debug.LogWarning("Could not decode narration: " + e.Message); }
        }
        else Debug.LogWarning("Narration download failed: " + request.error);
        request.Dispose();
        request = null;
    }

    public void Release()
    {
        if (request != null) { request.Abort(); request.Dispose(); request = null; }
        Clip = null;
        if (downloaded) Destroy(downloaded);
        downloaded = null;
    }
    private void OnDestroy() => Release();
}
