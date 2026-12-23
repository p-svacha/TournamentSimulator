using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Overview screen of a single tournament, with a tab for the bracket (matches and results) and a tab for the participants.
/// </summary>
public class UI_Tournament : UI_Screen
{
    [Header("Elements")]
    public GameObject Container;
    public Button BackButton;

    // Tabs
    private UI_TabManager TabManager;
    private UI_TournamentBracketPanel BracketPanel;
    private UI_TournamentParticipantsPanel ParticipantsPanel;

    public Tournament Tournament { get; private set; }
    public bool IsShowingParticipants => TabManager.ActivePanel == ParticipantsPanel;

    public override void Init(UI_Base baseUI)
    {
        base.Init(baseUI);

        BackButton.onClick.AddListener(BaseUI.DisplayDashboard);
        InitTabs();
    }

    /// <summary>
    /// The scroll view with the bracket display becomes the bracket tab. The participants tab gets its own scroll view, cloned from the bracket one.
    /// </summary>
    private void InitTabs()
    {
        GameObject bracketView = Container.GetComponentInParent<ScrollRect>(true).gameObject;

        GameObject participantsView = Instantiate(bracketView, bracketView.transform.parent);
        participantsView.name = "ParticipantsView";
        participantsView.transform.SetSiblingIndex(0); // Tab order: Participants, Bracket
        ScrollRect participantsScrollRect = participantsView.GetComponent<ScrollRect>();
        HelperFunctions.DestroyAllChildredImmediately(participantsScrollRect.content.gameObject);

        ParticipantsPanel = participantsView.AddComponent<UI_TournamentParticipantsPanel>();
        ParticipantsPanel.TabName = "Participants";
        ParticipantsPanel.Screen = this;
        ParticipantsPanel.Content = participantsScrollRect.content;

        BracketPanel = bracketView.AddComponent<UI_TournamentBracketPanel>();
        BracketPanel.TabName = "Bracket";
        BracketPanel.Screen = this;
        BracketPanel.Container = Container;

        TabManager = gameObject.AddComponent<UI_TabManager>();
        TabManager.TabView = gameObject;
        TabManager.ForceSelection = true;
        TabManager.Init(BaseUI.Header.TabNavigationBar);
    }

    /// <summary>
    /// Shows the given tournament, opening the bracket or participants tab.
    /// </summary>
    public void DisplayTournament(Tournament t, bool showParticipants = false)
    {
        Tournament = t;
        TabManager.ShowNavigation();
        TabManager.ShowPanel(showParticipants ? ParticipantsPanel : BracketPanel);
    }
}
