using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Shared runtime UI primitives: a safe-area canvas, soft cards, readable labels and touch targets.
public static class AuroraUI
{
    public static readonly Color Ink = new(0.91f, 0.94f, 0.99f, 0.68f);
    public static readonly Color Accent = new(0.43f, 0.47f, 0.65f, 1f);
    private static Sprite rounded;
    public static RectTransform Canvas(string name)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(430, 900);
        scaler.matchWidthOrHeight = .5f;
        var area = Rect("Safe area", go.transform);
        area.gameObject.AddComponent<AuroraSafeArea>();
        return area;
    }
    public static RectTransform Rect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }
    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    public static Image Card(Transform parent, string name)
    {
        var rect = Rect(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = Rounded(); image.type = Image.Type.Sliced; image.color = Ink;
        var edge = rect.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(1, 1, 1, .12f); edge.effectDistance = new Vector2(1, -1);
        var shadow = rect.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(.12f, .16f, .25f, .05f); shadow.effectDistance = new Vector2(0, -3);
        return image;
    }
    public static TMP_Text Text(Transform parent, string value, float size = 16)
    {
        var rect = Rect("Text", parent);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value; text.fontSize = size; text.color = new Color(.13f, .17f, .24f);
        text.richText = false; text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }
    public static Button Button(Transform parent, string title, UnityAction action)
    {
        var card = Card(parent, title); card.color = new Color(.96f, .98f, 1, .65f);
        var button = card.gameObject.AddComponent<Button>(); button.targetGraphic = card;
        var colors = button.colors;
        colors.highlightedColor = new Color(.88f, .92f, 1);
        colors.pressedColor = new Color(.72f, .79f, .94f);
        colors.fadeDuration = .15f; button.colors = colors;
        button.onClick.AddListener(action);
        var text = Text(card.transform, title); Stretch(text.rectTransform);
        text.alignment = TextAlignmentOptions.Center;
        if (title == "X" || title == "×")
        {
            card.color = new Color(.45f, .47f, .5f, 1);
            text.color = Color.white;
            text.text = "×";
            text.fontSize = 32;
        }
        Height(card.gameObject, 44);
        return button;
    }
    public static TMP_InputField Field(Transform parent, string caption)
    {
        Height(Text(parent, caption, 13).gameObject, 20);
        var card = Card(parent, caption); card.color = new Color(1, 1, 1, .55f);
        Height(card.gameObject, 44);
        var input = card.gameObject.AddComponent<TMP_InputField>();
        var text = Text(card.transform, ""); Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(12, 4); text.rectTransform.offsetMax = new Vector2(-12, -4);
        text.alignment = TextAlignmentOptions.Center;
        input.textViewport = text.rectTransform; input.textComponent = text;
        input.characterLimit = 2048;
        return input;
    }
    public static void Scrollbar(Transform parent, ScrollRect scroll)
    {
        var track = Card(parent, "Scroll track");
        var rect = track.rectTransform;
        rect.anchorMin = new Vector2(1, 0); rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(-12, 16); rect.offsetMax = new Vector2(-6, -72);
        var handle = Card(rect, "Scroll handle"); handle.color = Accent;
        Stretch(handle.rectTransform);
        var bar = track.gameObject.AddComponent<Scrollbar>();
        bar.handleRect = handle.rectTransform; bar.targetGraphic = handle;
        bar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scroll.movementType = ScrollRect.MovementType.Clamped;
    }
    public static void Height(GameObject go, float height) => go.AddComponent<LayoutElement>().preferredHeight = height;
    public static void Vertical(GameObject go)
    {
        var group = go.AddComponent<VerticalLayoutGroup>(); group.spacing = 8;
        group.padding = new RectOffset(16, 16, 16, 16);
        group.childControlHeight = true; group.childForceExpandHeight = false;
        group.childControlWidth = true; group.childForceExpandWidth = true;
    }
    private static Sprite Rounded()
    {
        if (rounded) return rounded;
        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Max(8 - x, x - 23), dy = Mathf.Max(8 - y, y - 23);
            float distance = new Vector2(Mathf.Max(0, dx), Mathf.Max(0, dy)).magnitude;
            texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(8.5f - distance)));
        }
        texture.Apply();
        rounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(9, 9, 9, 9));
        return rounded;
    }
}
