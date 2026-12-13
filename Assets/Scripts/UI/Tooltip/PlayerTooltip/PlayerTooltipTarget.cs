using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;


public class PlayerTooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Player Player;

    [HideInInspector] public bool IsFocussed;
    private float Delay = 0.5f;
    [HideInInspector] public float CurrentDelay;

    public void Init(Player player)
    {
        Player = player;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        IsFocussed = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTooltip();
    }

    private void Update()
    {
        if(IsFocussed)
        {
            // A team element within this one (like a flag) is hovered and shows its own tooltip instead
            if (TeamTooltipTarget.Hovered != null && TeamTooltipTarget.Hovered.transform.IsChildOf(transform))
            {
                if (CurrentDelay >= Delay) UI_PlayerTooltip.Instance.Hide();
                CurrentDelay = 0;
                return;
            }

            if(CurrentDelay < Delay) CurrentDelay += Time.deltaTime;
            else ShowTooltip();
        }
    }

    private void ShowTooltip()
    {
        if (Player == null) return;
        UI_PlayerTooltip.Instance.Init(Player);
    }

    private void HideTooltip()
    {
        IsFocussed = false;
        CurrentDelay = 0;
        UI_PlayerTooltip.Instance.Hide();
    }
}

