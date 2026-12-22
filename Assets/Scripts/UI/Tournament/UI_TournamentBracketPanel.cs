using UnityEngine;

/// <summary>
/// Tab of the tournament screen showing all matches and results. The layout depends on the tournament format.
/// </summary>
public class UI_TournamentBracketPanel : UI_TabPanel
{
    [HideInInspector] public UI_Tournament Screen;
    [HideInInspector] public GameObject Container;

    public override void OnShow()
    {
        HelperFunctions.DestroyAllChildredImmediately(Container);
        Screen.Tournament.DisplayTournament(Screen.BaseUI, Container);
    }
}
