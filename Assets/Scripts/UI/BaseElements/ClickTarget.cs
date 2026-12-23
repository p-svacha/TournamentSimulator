using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Makes a UI element (like a row in a list) clickable, highlighting it when hovered.
/// </summary>
public class ClickTarget : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    private const float HOVER_BRIGHTNESS = 1.25f;
    private static readonly Color HoverTextColor = new Color(1f, 0.87f, 0.45f);

    private System.Action OnClick;
    private Graphic Highlight; // Gets the hover color while hovered
    private Color DefaultColor;
    private Color HoverColor;

    /// <summary>
    /// Makes the given element clickable, adding a ClickTarget to it if it doesn't have one yet. The background is what gets highlighted and needs to have its final color already.
    /// </summary>
    /// <param name="hoverColor">Color of the background while hovered. A bit brighter than its normal color if not set.</param>
    public static void Attach(Graphic background, System.Action onClick, Color? hoverColor = null)
    {
        Color brighterColor = background.color * HOVER_BRIGHTNESS;
        brighterColor.a = background.color.a;
        Attach(background, onClick, background, hoverColor ?? brighterColor);
    }

    /// <summary>
    /// Makes the name and icon of a player or team clickable where there is no row background to highlight. Hovering either of them highlights the name.
    /// <br/>Passing null as onClick makes them not clickable anymore.
    /// </summary>
    public static void AttachToName(Graphic nameText, Graphic icon, System.Action onClick)
    {
        Attach(nameText, onClick, nameText, HoverTextColor);
        Attach(icon, onClick, nameText, HoverTextColor);
    }

    private static void Attach(Graphic element, System.Action onClick, Graphic highlight, Color hoverColor)
    {
        ClickTarget target = element.GetComponent<ClickTarget>();
        if (target == null) target = element.gameObject.AddComponent<ClickTarget>();
        if (onClick != null) element.raycastTarget = true;
        target.OnClick = onClick;
        target.Highlight = highlight;
        target.DefaultColor = highlight.color;
        target.HoverColor = hoverColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) OnClick?.Invoke();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (OnClick != null) Highlight.color = HoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Highlight.color = DefaultColor;
    }

    private void OnDisable()
    {
        // Clicking usually switches the screen, in which case there is no pointer exit event
        if (Highlight != null) Highlight.color = DefaultColor;
    }
}
