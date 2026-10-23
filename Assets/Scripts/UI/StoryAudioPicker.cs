using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public static class StoryAudioPicker
{
    public class Choice
    {
        public string name, url, label;
        public readonly List<string> aliases = new();
        public void Apply(StoryStop stop) { stop.audioUrl = url; stop.localAudioLabel = label; }
        public bool Matches(StoryStop stop) => string.IsNullOrEmpty(url) ?
            string.IsNullOrEmpty(stop.audioUrl) && (stop.localAudioLabel == label || aliases.Contains(stop.localAudioLabel)) : stop.audioUrl == url;
    }
    public static List<Choice> Choices(MapControl owner, StoryCatalog catalog)
    {
        var choices = new List<Choice>();
        var keys = new HashSet<string>();
        var clips = new Dictionary<AudioClip, Choice>();
        foreach (var entry in owner.markerAudio)
        {
            if (entry == null || !entry.clip) continue;
            if (clips.TryGetValue(entry.clip, out var existing)) { existing.aliases.Add(entry.label); continue; }
            var choice = new Choice { name = entry.clip.name, label = entry.label, url = "" };
            clips.Add(entry.clip, choice); choices.Add(choice);
        }
        foreach (var stop in catalog.stops)
            if (!string.IsNullOrWhiteSpace(stop.audioUrl) && keys.Add(stop.audioUrl))
                choices.Add(new Choice { name = stop.title + " — audio", url = stop.audioUrl, label = "" });
        return choices;
    }
    public static void Draw(Transform parent, StoryStop stop, List<Choice> choices, Action changed)
    {
        AuroraUI.Height(AuroraUI.Text(parent, "Audio", 13).gameObject, 20);
        var selected = choices.Find(choice => choice.Matches(stop));
        var button = AuroraUI.Button(parent, (selected?.name ?? "Choose audio") + "  +", () => { });
        var label = button.GetComponentInChildren<TMP_Text>();
        var options = AuroraUI.Rect("Audio options", parent);
        AuroraUI.Vertical(options.gameObject);
        options.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        foreach (var choice in choices)
            AuroraUI.Button(options, choice.name, () =>
            {
                changed(); choice.Apply(stop); label.text = choice.name + "  +"; options.gameObject.SetActive(false);
            });
        options.gameObject.SetActive(false);
        button.onClick.AddListener(() => options.gameObject.SetActive(!options.gameObject.activeSelf));
    }
}
