using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Makes a UI element (like a row in a list) clickable, highlighting its background when hovered.
/// </summary>
public class ClickTarget : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    private const float HOVER_BRIGHTNESS = 1.25f;

    private System.Action OnClick;
    private Graphic Background;
    private Color DefaultColor;

    /// <summary>
    /// Makes the given element clickable, adding a ClickTarget to it if it doesn't have one yet. The background is what gets highlighted and needs to have its final color already.
    /// </summary>
    public static void Attach(Graphic background, System.Action onClick)
    {
        ClickTarget target = background.GetComponent<ClickTarget>();
        if (target == null) target = background.gameObject.AddComponent<ClickTarget>();
        background.raycastTarget = true;
        target.Background = background;
        target.DefaultColor = background.color;
        target.OnClick = onClick;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) OnClick?.Invoke();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Color color = DefaultColor * HOVER_BRIGHTNESS;
        color.a = DefaultColor.a;
        Background.color = color;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Background.color = DefaultColor;
    }
}
