using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TeamTooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Team Team;

    [HideInInspector] public bool IsFocussed;
    private float Delay = 0.5f;
    [HideInInspector] public float CurrentDelay;

    /// <summary>
    /// The target with a team that is currently hovered, if any. Used by player tooltips to step aside when a team element within them (like a flag) is hovered.
    /// </summary>
    public static TeamTooltipTarget Hovered { get; private set; }

    /// <summary>
    /// Makes the given UI element show the tooltip of the given team when hovered, adding a TeamTooltipTarget to it if it doesn't have one yet.
    /// <br/>Passing null as team disables the tooltip on that element.
    /// </summary>
    public static void Attach(Component element, Team team)
    {
        TeamTooltipTarget target = element.GetComponent<TeamTooltipTarget>();
        if (target == null) target = element.gameObject.AddComponent<TeamTooltipTarget>();
        if (team != null && element is Graphic graphic) graphic.raycastTarget = true;
        target.Init(team);
    }

    /// <summary>
    /// Makes the flag of a player show the tooltip of their national team when hovered.
    /// </summary>
    public static void AttachNationalTeam(Image flag, Player player)
    {
        Team nationalTeam = Database.GetNationalTeam(player.Country);
        if (nationalTeam != null && nationalTeam.GetMatches().Count == 0) nationalTeam = null; // Team has no rating yet
        Attach(flag, nationalTeam);
    }

    public void Init(Team team)
    {
        Team = team;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        IsFocussed = true;
        if (Team != null) Hovered = this;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTooltip();
    }

    private void OnDisable()
    {
        if (Hovered == this) Hovered = null;
    }

    private void Update()
    {
        if (IsFocussed)
        {
            if (CurrentDelay < Delay) CurrentDelay += Time.deltaTime;
            else ShowTooltip();
        }
    }

    private void ShowTooltip()
    {
        if (Team == null) return;
        if (Team.IsClub) UI_ClubTooltip.Instance.Init(Team);
        else UI_TeamTooltip.Instance.Init(Team);
    }

    private void HideTooltip()
    {
        IsFocussed = false;
        CurrentDelay = 0;
        if (Hovered == this) Hovered = null;
        UI_TeamTooltip.Instance.Hide();
        UI_ClubTooltip.Instance.Hide();
    }
}
