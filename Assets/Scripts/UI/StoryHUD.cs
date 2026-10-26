using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StoryHUD : MonoBehaviour
{
    private MapControl owner;
    private RectTransform canvas, bubble;
    private TMP_Text title, detail;
    private Button stories, retry, testXR, recenter;
    private MapNavigation navigation;
    private string dismissed;
    public void Initialize(MapControl control)
    {
        owner = control;
        canvas = AuroraUI.Canvas("Aurora Story UI");
        bubble = AuroraUI.Card(canvas, "Story bubble").rectTransform;
        bubble.anchorMin = new Vector2(0, .5f); bubble.anchorMax = new Vector2(1, .5f);
        bubble.pivot = new Vector2(.5f, .5f); bubble.anchoredPosition = Vector2.zero;
        bubble.sizeDelta = new Vector2(-48, 164);
        title = AuroraUI.Text(bubble, "AURORA", 14); title.color = AuroraUI.Accent;
        AuroraUI.Stretch(title.rectTransform); title.rectTransform.offsetMin = new Vector2(20, 118); title.rectTransform.offsetMax = new Vector2(-68, -20);
        detail = AuroraUI.Text(bubble, "Finding your location…", 17);
        detail.alignment = TextAlignmentOptions.Center;
        AuroraUI.Stretch(detail.rectTransform); detail.rectTransform.offsetMin = new Vector2(20, 20); detail.rectTransform.offsetMax = new Vector2(-20, -58);
        var close = AuroraUI.Button(bubble, "×", () =>
        {
            if (owner.IsBusy) owner.ExitXRView();
            dismissed = owner.Hint;
        });
        Place((RectTransform)close.transform, new Vector2(1, 1), new Vector2(-8, -8), new Vector2(52, 52));
        stories = AuroraUI.Button(canvas, "Edit stories", () =>
        {
            var editor = GetComponent<StoryAuthoringPanel>();
            if (owner.IsAuthoring) editor.Close(); else editor.Open();
        });
        Place((RectTransform)stories.transform, new Vector2(1, 0), new Vector2(-16, 20), new Vector2(142, 48));
        retry = AuroraUI.Button(canvas, "Try again", () => { dismissed = null; owner.RetryArrival(); });
        Place((RectTransform)retry.transform, Vector2.zero, new Vector2(16, 80), new Vector2(130, 48));
        testXR = AuroraUI.Button(canvas, "Test XR", () => { dismissed = null; owner.TestXR(); });
        Place((RectTransform)testXR.transform, Vector2.zero, new Vector2(16, 20), new Vector2(130, 48));
        navigation = MapNavigation.Create(owner);
        recenter = AuroraUI.Button(canvas, "Recenter", navigation.Recenter);
        Place((RectTransform)recenter.transform, new Vector2(.5f, 0), new Vector2(0, 20), new Vector2(120, 48));
        gameObject.AddComponent<StoryAuthoringPanel>().Initialize(owner);
    }
    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position; rect.sizeDelta = size;
    }
    private void Update()
    {
        if (!owner) return;
        stories.gameObject.SetActive(!owner.IsInXRView);
        testXR.gameObject.SetActive(!owner.IsInXRView && !owner.IsAuthoring);
        testXR.interactable = !owner.IsBusy && owner.Catalog != null;
        retry.gameObject.SetActive(!owner.IsAuthoring && owner.CanRetry);
        bubble.gameObject.SetActive(!owner.IsAuthoring && (owner.IsBusy || dismissed != owner.Hint));
        recenter.gameObject.SetActive(!owner.IsInXRView && !owner.IsAuthoring);
        recenter.interactable = owner.HasLocation;
        float anchor = owner.IsInXRView ? 1 : .5f;
        bubble.anchorMin = new Vector2(0, anchor); bubble.anchorMax = new Vector2(1, anchor);
        bubble.pivot = new Vector2(.5f, anchor);
        bubble.anchoredPosition = new Vector2(0, owner.IsInXRView ? -16 : 0);
        float height = owner.IsInXRView ? 96 : 148;
        bubble.sizeDelta = new Vector2(-32, height);
        title.rectTransform.offsetMin = new Vector2(18, height - 36);
        title.rectTransform.offsetMax = new Vector2(-64, -14);
        detail.rectTransform.offsetMin = new Vector2(18, 12);
        detail.rectTransform.offsetMax = new Vector2(-64, -40);
        detail.fontSize = owner.IsInXRView ? 15 : 17;
        detail.alignment = TextAlignmentOptions.MidlineLeft;
        title.text = owner.IsInXRView ? (owner.audioSource.isPlaying ? "Now playing" : "Your guide") : "Your story walk";
        detail.text = owner.Hint;
    }
    private void OnDestroy() { if (navigation) Destroy(navigation.transform.root.gameObject); if (canvas) Destroy(canvas.parent.gameObject); }
}
