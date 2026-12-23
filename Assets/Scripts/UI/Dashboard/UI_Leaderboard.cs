using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

/// <summary>
/// The UI panel containing the elo and medal leaderboard, complete with player/team and tournament type selection.
/// </summary>
public class UI_Leaderboard : MonoBehaviour
{

    [Header("Display Settings")]
    public bool ShowMatchStatisticsInEloLeaderboard;

    [Header("Elements")]
    public TMP_Dropdown ParticipantTypeDropdown;
    public UI_PlayerList EloLeaderboard;
    public TMP_Dropdown MedalTournamentTypeDropdown;
    public UI_PlayerList MedalLeaderboard;

    [Header("Prefabs")]
    public UI_PlayerListElement PlayerListElement;

    public void Init()
    {
        ParticipantTypeDropdown.options = new List<TMP_Dropdown.OptionData>() { new TMP_Dropdown.OptionData("Players"), new TMP_Dropdown.OptionData("Nations"), new TMP_Dropdown.OptionData("Clubs") };
        ParticipantTypeDropdown.onValueChanged.AddListener(ParticipantTypeDropdown_OnValueChanged);
        MedalTournamentTypeDropdown.options = new List<TMP_Dropdown.OptionData>() { new TMP_Dropdown.OptionData("All"), new TMP_Dropdown.OptionData("Grand League"), new TMP_Dropdown.OptionData("Season Cup"), new TMP_Dropdown.OptionData("World Cup"), new TMP_Dropdown.OptionData("BIG Cup"), new TMP_Dropdown.OptionData("BRCC") };
        MedalTournamentTypeDropdown.onValueChanged.AddListener(MedalTournamentTypeDropdown_OnValueChanged);
    }

    private void ParticipantTypeDropdown_OnValueChanged(int value)
    {
        UpdateEloLeaderboard();
        UpdateMedalLeaderboard();
    }

    private void MedalTournamentTypeDropdown_OnValueChanged(int value)
    {
        UpdateMedalLeaderboard();
    }

    public void Refresh()
    {
        UpdateEloLeaderboard();

        Database.RefreshMedals();
        UpdateMedalLeaderboard();
    }

    private void UpdateEloLeaderboard()
    {
        EloLeaderboard.Clear();

        if (ParticipantTypeDropdown.value == 0) // Players
        {
            int rank = 1;
            foreach (Player p in Database.GetPlayerEloRanking())
            {
                UI_PlayerListElement elem = Instantiate(PlayerListElement, EloLeaderboard.ListContainer.transform);
                if (ShowMatchStatisticsInEloLeaderboard) elem.InitEloList_Player_Full(rank, p);
                else elem.InitEloList_Player_Short(rank, p);
                ClickTarget.Attach(elem.Background, () => UI_Base.Instance.DisplayPlayer(p));
                rank++;
            }
        }
        if (ParticipantTypeDropdown.value == 1 || ParticipantTypeDropdown.value == 2) // Nations / Clubs
        {
            int rank = 1;
            List<Team> ranking = ParticipantTypeDropdown.value == 1 ? Database.GetNationalTeamEloRanking() : Database.GetClubEloRanking();
            foreach (Team t in ranking)
            {
                UI_PlayerListElement elem = Instantiate(PlayerListElement, EloLeaderboard.ListContainer.transform);
                if (ShowMatchStatisticsInEloLeaderboard) elem.InitEloList_Team_Full(rank, t);
                else elem.InitEloList_Team_Short(rank, t);
                ClickTarget.Attach(elem.Background, () => UI_Base.Instance.DisplayTeam(t));
                rank++;
            }
        }
    }
    private void UpdateMedalLeaderboard()
    {
        MedalLeaderboard.Clear();

        TournamentType filter = TournamentType.None;
        if (MedalTournamentTypeDropdown.value == 1) filter = TournamentType.GrandLeague;
        if (MedalTournamentTypeDropdown.value == 2) filter = TournamentType.SeasonCup;
        if (MedalTournamentTypeDropdown.value == 3) filter = TournamentType.WorldCup;
        if (MedalTournamentTypeDropdown.value == 4) filter = TournamentType.BIGCup;
        if (MedalTournamentTypeDropdown.value == 5) filter = TournamentType.BRCC;

        if (ParticipantTypeDropdown.value == 0) // Players
        {
            // Get medals
            Dictionary<Player, Vector3Int> medals = Database.GetPlayerMedalLeaderboard(filter);

            // Display
            int rank = 1;
            foreach (var medal in medals)
            {
                UI_PlayerListElement elem = Instantiate(PlayerListElement, MedalLeaderboard.ListContainer.transform);
                elem.InitMedalList_Player(rank, medal.Key, medal.Value);
                ClickTarget.Attach(elem.Background, () => UI_Base.Instance.DisplayPlayer(medal.Key));
                rank++;
            }
        }

        if (ParticipantTypeDropdown.value == 1 || ParticipantTypeDropdown.value == 2) // Nations / Clubs
        {
            // Get medals
            Dictionary<Team, Vector3Int> medals = Database.GetTeamMedalLeaderboard(filter, clubs: ParticipantTypeDropdown.value == 2);

            // Display
            int rank = 1;
            foreach (var medal in medals)
            {
                UI_PlayerListElement elem = Instantiate(PlayerListElement, MedalLeaderboard.ListContainer.transform);
                elem.InitMedalList_Team(rank, medal.Key, medal.Value);
                ClickTarget.Attach(elem.Background, () => UI_Base.Instance.DisplayTeam(medal.Key));
                rank++;
            }
        }
    }
}
