using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UI_1v1TeamMatchOverviewScreen : UI_Screen
{
    [Header("Elements")]
    public UI_MatchOverviewHeader OverviewHeader;
    public UI_1v1ResultDisplay Result1v1Header;
    public UI_MatchOverviewPlayerResults PlayerResultList;

    public TeamMatch Match { get; private set; }

    public override void Init(UI_Base baseUI)
    {
        base.Init(baseUI);
    }

    public void DisplayMatch(TeamMatch m)
    {
        Match = m;
        OverviewHeader.DisplayMatch(BaseUI, m);
        Result1v1Header.DisplayMatch(m);
        MakeTeamClickable(Result1v1Header.Team1NameText, Result1v1Header.Team1Flag, 0);
        MakeTeamClickable(Result1v1Header.Team2NameText, Result1v1Header.Team2Flag, 1);
        PlayerResultList.DisplayMatch(m);
    }

    /// <summary>
    /// Makes the name and flag of a team in the header open its page. Does nothing on click as long as the team is not known yet.
    /// </summary>
    private void MakeTeamClickable(Graphic nameText, Graphic flag, int teamIndex)
    {
        Team team = teamIndex < Match.TeamParticipants.Count ? Match.TeamParticipants[teamIndex].Team : null;
        ClickTarget.AttachToName(nameText, flag, team == null ? null : () => BaseUI.DisplayTeam(team));
    }
}
