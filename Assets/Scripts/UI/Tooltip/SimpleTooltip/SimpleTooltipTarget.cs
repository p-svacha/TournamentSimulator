using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Shows a simple text tooltip when the element is hovered. The text is requested when the tooltip is shown, so it is always up to date.
/// </summary>
public class SimpleTooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Func<string> GetText;
    private TMP_FontAsset Font;

    private bool IsFocussed;
    private const float DELAY = 0.3f;
    private float CurrentDelay;

    public void Init(Func<string> getText, TMP_FontAsset font = null)
    {
        GetText = getText;
        Font = font;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        IsFocussed = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        IsFocussed = false;
        CurrentDelay = 0;
        UI_SimpleTooltip.HideTooltip();
    }

    private void OnDisable()
    {
        if (IsFocussed) UI_SimpleTooltip.HideTooltip();
        IsFocussed = false;
        CurrentDelay = 0;
    }

    private void Update()
    {
        if (!IsFocussed || GetText == null) return;

        if (CurrentDelay < DELAY) CurrentDelay += Time.deltaTime;
        else UI_SimpleTooltip.Show(GetText(), Font);
    }
}
