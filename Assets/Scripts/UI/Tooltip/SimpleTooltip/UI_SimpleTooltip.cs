using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A small tooltip that only shows a text. It builds its own UI the first time it is used, so it needs no setup in the scene.
/// </summary>
public class UI_SimpleTooltip : UI_Tooltip
{
    private static UI_SimpleTooltip instance;
    private TextMeshProUGUI Text;

    private const float FONT_SIZE = 16;
    private const int PADDING = 6;

    public static void Show(string text, TMP_FontAsset font = null)
    {
        if (instance == null) instance = Create(font);
        instance.Text.text = text;
        instance.transform.SetAsLastSibling();
        LayoutRebuilder.ForceRebuildLayoutImmediate(instance.GetComponent<RectTransform>());
        instance.ShowTooltip();
    }

    public static void HideTooltip()
    {
        if (instance != null) instance.Hide();
    }

    private static UI_SimpleTooltip Create(TMP_FontAsset font)
    {
        Canvas canvas = UI_Base.Instance.GetComponentInParent<Canvas>().rootCanvas;

        GameObject obj = new GameObject("SimpleTooltip", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.pivot = new Vector2(0, 1); // Top left at mouse position, like the other tooltips

        Image background = obj.AddComponent<Image>();
        background.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
        background.raycastTarget = false;

        VerticalLayoutGroup layout = obj.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(PADDING, PADDING, PADDING, PADDING);
        layout.childControlWidth = true;
        layout.childControlHeight = true;

        ContentSizeFitter fitter = obj.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject textObj = new GameObject("Text", typeof(RectTransform));
        textObj.transform.SetParent(obj.transform, false);
        TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = FONT_SIZE;
        text.color = Color.white;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;

        UI_SimpleTooltip tooltip = obj.AddComponent<UI_SimpleTooltip>();
        tooltip.Text = text;
        return tooltip;
    }
}
