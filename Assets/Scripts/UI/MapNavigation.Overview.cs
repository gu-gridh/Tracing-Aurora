using OnlineMaps;
using UnityEngine;
using UnityEngine.UI;

public partial class MapNavigation
{
    private Transform overviewCanvas, overviewParent;
    private RectTransform overviewFrame;

    private void SetupOverview()
    {
        foreach (var image in Object.FindObjectsByType<RawImage>(FindObjectsSortMode.None))
        {
            if (image.texture != owner.map.control3D.activeCamera.targetTexture) continue;
            overviewFrame = image.transform.parent as RectTransform;
            if (!overviewFrame) return;
            overviewParent = overviewFrame.parent;
            var safe = AuroraUI.Canvas("Overview map");
            overviewCanvas = safe.parent;
            overviewCanvas.GetComponent<Canvas>().sortingOrder = 0;
            var rim = AuroraUI.Rect("Overview border", safe);
            rim.anchorMin = rim.anchorMax = rim.pivot = Vector2.one;
            rim.anchoredPosition = new Vector2(-16, -16);
            rim.sizeDelta = new Vector2(144, 144);
            var graphic = rim.gameObject.AddComponent<Image>();
            graphic.sprite = overviewFrame.GetComponent<Image>().sprite;
            graphic.color = AuroraUI.Accent;
            graphic.raycastTarget = false;
            overviewFrame.SetParent(rim, false);
            AuroraUI.Stretch(overviewFrame);
            overviewFrame.pivot = new Vector2(.5f, .5f);
            overviewFrame.localScale = Vector3.one;
            overviewFrame.offsetMin = Vector2.one * 4;
            overviewFrame.offsetMax = Vector2.one * -4;
            AuroraUI.Stretch(image.rectTransform);
            image.rectTransform.localScale = Vector3.one;
            return;
        }
    }
}
