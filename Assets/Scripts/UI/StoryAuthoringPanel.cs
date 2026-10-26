using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StoryAuthoringPanel : MonoBehaviour
{
    private class Row
    {
        public StoryStop stop;
        public TMP_InputField title, latitude, longitude, radius;
    }
    private MapControl owner;
    private RectTransform canvas, body;
    private StoryCatalog draft;
    private readonly List<Row> rows = new();
    private readonly HashSet<string> expanded = new();
    private TMP_Text feedback, source;
    private AudioSource preview;
    private StoryNarration loader;
    private Coroutine playback;
    private Button playingButton;
    public void Initialize(MapControl control)
    {
        owner = control;
        preview = gameObject.AddComponent<AudioSource>(); preview.playOnAwake = false; preview.spatialBlend = 0;
        loader = gameObject.AddComponent<StoryNarration>();
    }
    public void Open()
    {
        if (canvas || owner.Catalog == null || owner.IsInXRView) return;
        if (owner.IsBusy) owner.ExitXRView();
        draft = StoryCatalog.Parse(JsonUtility.ToJson(owner.Catalog));
        owner.IsAuthoring = true;
        canvas = AuroraUI.Canvas("Aurora Story Editor");
        canvas.GetComponentInParent<Canvas>().sortingOrder = 90;
        var card = AuroraUI.Card(canvas, "Editor"); AuroraUI.Stretch(card.rectTransform);
        card.rectTransform.offsetMin = new Vector2(12, 86); card.rectTransform.offsetMax = new Vector2(-12, -12);
        var viewport = AuroraUI.Rect("Viewport", card.transform); AuroraUI.Stretch(viewport);
        viewport.offsetMax = new Vector2(-24, -64);
        viewport.gameObject.AddComponent<RectMask2D>();
        var heading = AuroraUI.Text(card.transform, "Your stories", 26);
        heading.rectTransform.anchorMin = new Vector2(0, 1); heading.rectTransform.anchorMax = Vector2.one;
        heading.rectTransform.pivot = new Vector2(0, 1);
        heading.rectTransform.offsetMin = new Vector2(16, -56); heading.rectTransform.offsetMax = new Vector2(-68, -16);
        var close = AuroraUI.Button(card.transform, "X", Close);
        var closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = Vector2.one;
        closeRect.anchoredPosition = new Vector2(-12, -12); closeRect.sizeDelta = new Vector2(52, 52);
        body = AuroraUI.Rect("Content", viewport);
        body.anchorMin = new Vector2(0, 1); body.anchorMax = Vector2.one; body.pivot = new Vector2(.5f, 1);
        body.sizeDelta = Vector2.zero; AuroraUI.Vertical(body.gameObject);
        body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = card.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = body; scroll.horizontal = false;
        AuroraUI.Scrollbar(card.transform, scroll);
        Draw();
    }
    private void Draw()
    {
        StopPreview(); rows.Clear();
        foreach (Transform child in body) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        AuroraUI.Height(AuroraUI.Text(body, "Use the arrows to set the story order. Save keeps changes on this device.", 14).gameObject, 42);
        source = AuroraUI.Text(body, owner.StorySource + " | " + draft.stops.Count + " stops", 14);
        AuroraUI.Height(source.gameObject, 42);
        var choices = StoryAudioPicker.Choices(owner, draft);
        for (int i = 0; i < draft.stops.Count; i++)
        {
            int index = i;
            var stop = draft.stops[i];
            var card = AuroraUI.Card(body, "Story " + (i + 1));
            AuroraUI.Vertical(card.gameObject);
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var header = AuroraUI.Rect("Order", card.transform); AuroraUI.Height(header.gameObject, 44);
            var layout = header.gameObject.AddComponent<HorizontalLayoutGroup>(); layout.spacing = 8;
            var details = AuroraUI.Rect("Story options", card.transform);
            AuroraUI.Vertical(details.gameObject);
            details.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var toggle = AuroraUI.Button(header, "", () =>
            {
                bool show = !details.gameObject.activeSelf;
                details.gameObject.SetActive(show);
                if (show) expanded.Add(stop.id); else { expanded.Remove(stop.id); StopPreview(); }
                header.GetComponentInChildren<Button>().GetComponentInChildren<TMP_Text>().text =
                    (show ? "- " : "+ ") + stop.title;
            });
            toggle.GetComponent<LayoutElement>().flexibleWidth = 1;
            toggle.GetComponentInChildren<TMP_Text>().text = (expanded.Contains(stop.id) ? "- " : "+ ") + stop.title;
            details.gameObject.SetActive(expanded.Contains(stop.id));
            var up = AuroraUI.Button(header, "↑", () => Move(index, -1)); up.interactable = i > 0;
            var down = AuroraUI.Button(header, "↓", () => Move(index, 1)); down.interactable = i < draft.stops.Count - 1;
            up.GetComponent<LayoutElement>().preferredWidth = down.GetComponent<LayoutElement>().preferredWidth = 44;
            var row = new Row { stop = stop };
            row.title = AuroraUI.Field(details, "Story title"); row.title.text = stop.title;
            row.latitude = AuroraUI.Field(details, "Latitude"); row.latitude.text = stop.latitude.ToString("R", CultureInfo.InvariantCulture);
            row.longitude = AuroraUI.Field(details, "Longitude"); row.longitude.text = stop.longitude.ToString("R", CultureInfo.InvariantCulture);
            row.radius = AuroraUI.Field(details, "Arrival radius (m)"); row.radius.text = stop.radiusMeters.ToString(CultureInfo.InvariantCulture);
            rows.Add(row);
            var location = AuroraUI.Button(details, "Use current location", () =>
            {
                if (!owner.HasLocation) { feedback.text = "Waiting for your current location."; return; }
                row.latitude.text = owner.Position.latitude.ToString("R", CultureInfo.InvariantCulture);
                row.longitude.text = owner.Position.longitude.ToString("R", CultureInfo.InvariantCulture);
            });
            AuroraUI.Button(details, "Save and show on map", () =>
            {
                if (!Save()) return;
                owner.FocusStory(stop);
                Close();
            });
            StoryAudioPicker.Draw(details, stop, choices, StopPreview);
            Button sample = null;
            sample = AuroraUI.Button(details, "Play sample", () => PlaySample(stop, sample));
        }
        AuroraUI.Height(AuroraUI.Text(body, "Reload replaces device edits with the stories included in this build.", 14).gameObject, 42);
        AuroraUI.Button(body, "Reload bundled stories", () =>
        {
            try { owner.RestorePublishedStories(true); Close(); }
            catch (Exception e) { feedback.text = e.Message; }
        });
        AuroraUI.Button(body, "Save stories", () => Save());
        feedback = AuroraUI.Text(body, "", 14); AuroraUI.Height(feedback.gameObject, 44);
    }
    private bool ReadFields()
    {
        foreach (var row in rows)
        {
            if (!double.TryParse(row.latitude.text, NumberStyles.Float, CultureInfo.InvariantCulture, out double lat) ||
                !double.TryParse(row.longitude.text, NumberStyles.Float, CultureInfo.InvariantCulture, out double lon) ||
                !float.TryParse(row.radius.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float metres))
            { feedback.text = "Use decimal numbers for coordinates and radius."; return false; }
            row.stop.title = row.title.text; row.stop.latitude = lat; row.stop.longitude = lon; row.stop.radiusMeters = metres;
        }
        try { StoryCatalog.Parse(JsonUtility.ToJson(draft)); return true; }
        catch (Exception e) { feedback.text = e.Message; return false; }
    }
    private bool Save()
    {
        if (!ReadFields()) return false;
        try
        {
            owner.SaveLocalStories(draft);
            source.text = owner.StorySource + " | " + draft.stops.Count + " stops";
            feedback.text = "Saved on this device. Map markers updated.";
            return true;
        }
        catch (Exception e) { feedback.text = e.Message; return false; }
    }
    private void Move(int index, int direction)
    {
        if (!ReadFields()) return;
        int next = Mathf.Clamp(index + direction, 0, draft.stops.Count - 1);
        (draft.stops[index], draft.stops[next]) = (draft.stops[next], draft.stops[index]);
        draft.ordered = true;
        Draw();
    }
    private void PlaySample(StoryStop stop, Button button)
    {
        bool wasPlaying = playingButton == button;
        StopPreview();
        if (wasPlaying) return;
        playingButton = button;
        playback = StartCoroutine(Preview(stop));
    }
    private IEnumerator Preview(StoryStop stop)
    {
        playingButton.GetComponentInChildren<TMP_Text>().text = "Loading… Tap to stop";
        yield return loader.Load(stop, owner.markerAudio);
        if (loader.Clip)
        {
            preview.clip = loader.Clip; preview.Play();
            playingButton.GetComponentInChildren<TMP_Text>().text = "Stop sample";
            while (preview.isPlaying) yield return null;
        }
        else feedback.text = "This audio could not be loaded.";
        playback = null; StopPreview();
    }
    private void StopPreview()
    {
        if (playback != null) StopCoroutine(playback);
        playback = null;
        if (playingButton) playingButton.GetComponentInChildren<TMP_Text>().text = "Play sample";
        playingButton = null;
        if (preview) { preview.Stop(); preview.clip = null; }
        if (loader) loader.Release();
    }
    public void Close()
    {
        StopPreview(); owner.IsAuthoring = false;
        if (canvas) Destroy(canvas.parent.gameObject);
        canvas = null;
    }
    private void OnDestroy() { StopPreview(); if (canvas) Destroy(canvas.parent.gameObject); }
}
