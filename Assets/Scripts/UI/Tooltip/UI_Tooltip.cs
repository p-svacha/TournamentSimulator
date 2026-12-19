using UnityEngine;
using UnityEngine.UI;

public class UI_Tooltip : MonoBehaviour
{
    public float Width;
    public float Height;

    // Both offsets are in canvas units (reference resolution 1920x1080) and get scaled to screen pixels.
    private const int MouseOffset = 5;
    private const int ScreenEdgeOffset = 20;

    protected void ShowTooltip()
    {
        gameObject.SetActive(true);
        RectTransform rt = (RectTransform)transform;

        // Make sure content size fitters / layout groups have produced the final size before measuring.
        LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        Width = rt.rect.width;
        Height = rt.rect.height;

        // Rect sizes are in canvas units, the mouse and screen are in pixels.
        // On a Screen Space Overlay canvas the lossy scale is the canvas scale factor (pixels per canvas unit).
        Vector3 scale = rt.lossyScale;
        float w = Width * scale.x;
        float h = Height * scale.y;
        float mouseOffset = MouseOffset * scale.x;
        float edge = ScreenEdgeOffset * scale.x;

        Vector2 mouse = Input.mousePosition;

        // Default: top-left corner just to the right of (and slightly above) the cursor.
        float left = mouse.x + mouseOffset;
        float top = mouse.y + mouseOffset;

        // Not enough space on the right: flip to the left side of the cursor so it doesn't cover it.
        if (left + w > Screen.width - edge) left = mouse.x - mouseOffset - w;

        // Clamp to all four screen edges (left/top win if the tooltip is larger than the screen).
        left = Mathf.Max(Mathf.Min(left, Screen.width - edge - w), edge);
        top = Mathf.Min(Mathf.Max(top, edge + h), Screen.height - edge);

        // Convert the top-left corner to the pivot position.
        Vector2 pivot = rt.pivot;
        transform.position = new Vector3(left + pivot.x * w, top - (1f - pivot.y) * h, transform.position.z);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
