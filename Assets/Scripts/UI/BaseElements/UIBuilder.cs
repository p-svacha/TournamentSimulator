using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Helper functions to build UI elements in code (for UI that is fully generated at runtime instead of using prefabs).
/// <br/>All images created through here have preserveAspect enabled.
/// </summary>
public static class UIBuilder
{
    /// <summary>
    /// The font used by the header, so generated UI looks the same as the rest.
    /// </summary>
    public static TMP_FontAsset DefaultFont => UI_Base.Instance != null && UI_Base.Instance.Header.TimeText != null ? UI_Base.Instance.Header.TimeText.font : null;

    /// <summary>
    /// Creates an empty UI object with a RectTransform under the given parent.
    /// </summary>
    public static GameObject CreateObject(Transform parent, string name)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    /// <summary>
    /// Creates a new object with the given component and a LayoutElement. Width and height are only set as preferred/min size if they are >= 0.
    /// </summary>
    public static T CreateElement<T>(Transform parent, string name, float width = -1, float height = -1) where T : Component
    {
        GameObject obj = CreateObject(parent, name);
        T component = obj.GetComponent<T>(); // Some components like RectTransform already exist
        if (component == null) component = obj.AddComponent<T>();
        if (component is Image image) image.preserveAspect = true;

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        if (width >= 0)
        {
            layout.preferredWidth = width;
            layout.minWidth = width;
        }
        if (height >= 0)
        {
            layout.preferredHeight = height;
            layout.minHeight = height;
        }
        return component;
    }

    public static Image CreateImage(Transform parent, string name, Sprite sprite, float width, float height)
    {
        Image image = CreateElement<Image>(parent, name, width, height);
        image.sprite = sprite;
        return image;
    }

    /// <summary>
    /// Creates a background image that fills its object, without a sprite.
    /// </summary>
    public static Image AddBackground(GameObject obj, Color color)
    {
        Image image = obj.AddComponent<Image>();
        image.preserveAspect = true;
        image.color = color;
        return image;
    }

    public static TextMeshProUGUI CreateText(Transform parent, string text, float fontSize, float width = -1, float height = -1, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        TextMeshProUGUI tmp = CreateElement<TextMeshProUGUI>(parent, "Text", width, height);
        if (DefaultFont != null) tmp.font = DefaultFont;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    public static HorizontalLayoutGroup AddHorizontalLayout(GameObject obj, float spacing, RectOffset padding = null, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        HorizontalLayoutGroup layout = obj.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
        layout.childAlignment = alignment;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return layout;
    }

    public static VerticalLayoutGroup AddVerticalLayout(GameObject obj, float spacing, RectOffset padding = null, TextAnchor alignment = TextAnchor.UpperLeft)
    {
        VerticalLayoutGroup layout = obj.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
        layout.childAlignment = alignment;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return layout;
    }

    /// <summary>
    /// Makes the object stretch over its whole parent.
    /// </summary>
    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
