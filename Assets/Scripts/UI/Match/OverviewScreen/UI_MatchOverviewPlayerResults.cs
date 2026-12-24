using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_MatchOverviewPlayerResults : MonoBehaviour
{
    [Header("Element")]
    public UI_MatchOverviewPlayer TitleRow;
    public GameObject Container;

    [Header("Prefabs")]
    public UI_MatchOverviewPlayer PlayerRowPrefab;
    public GameObject AdvancementSeparatorPrefab;
    public UI_EngagementList EngagementListPrefab;

    public void DisplayMatch(Match match)
    {
        // Title Row
        TitleRow.InitAsTitleRow(match);
        HelperFunctions.DestroyAllChildredImmediately(TitleRow.SkillContainer);

        bool isBattleRoyale = match.Mode is MatchMode_BattleRoyale;

        // Skill columns (battle royale shows a list of engagements instead)
        if (match.IsDone && !isBattleRoyale)
        {
            foreach (MatchRound round in match.Rounds)
            {
                TextMeshProUGUI skillText = Instantiate(TitleRow.SkillTextPrefab, TitleRow.SkillContainer.transform);
                skillText.text = round.Skill.Triplet;
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(TitleRow.GetComponent<RectTransform>());

        HelperFunctions.DestroyAllChildredImmediately(Container);

        // Battle royale matches list the teams, engagements both teams and players, all others the players
        if (isBattleRoyale || match.IsEngagement) DisplayTeamRows((TeamMatch)match);
        if (match.IsEngagement) Instantiate(AdvancementSeparatorPrefab, Container.transform);
        if (!isBattleRoyale) DisplayPlayerRows(match);

        if (match.IsDone && match.Mode is MatchMode_BattleRoyale battleRoyale)
        {
            if (battleRoyale.IsDuelMatch) DisplayDuelLog(battleRoyale);
            else Instantiate(EngagementListPrefab, Container.transform).Init(battleRoyale);
        }
    }

    private void DisplayTeamRows(TeamMatch match)
    {
        int rank = 0;
        foreach (MatchParticipant_Team team in match.GetTeamRanking())
        {
            UI_MatchOverviewPlayer row = Instantiate(PlayerRowPrefab, Container.transform);
            row.InitTeam(match, team, rank);

            if (match.AdvancementLimits.Contains(rank)) Instantiate(AdvancementSeparatorPrefab, Container.transform);

            rank++;
        }
    }

    private void DisplayPlayerRows(Match match)
    {
        int rank = 0;
        foreach (MatchParticipant_Player part in match.GetPlayerRanking())
        {
            UI_MatchOverviewPlayer row = Instantiate(PlayerRowPrefab, Container.transform);
            row.Init(match, part, rank);

            if (!match.IsTeamMatch && match.AdvancementLimits.Contains(rank)) Instantiate(AdvancementSeparatorPrefab, Container.transform);

            rank++;
        }
    }

    /// <summary>
    /// Lists all duels of a match that was played with the old battle royale ruleset.
    /// </summary>
    private void DisplayDuelLog(MatchMode_BattleRoyale br)
    {
        Instantiate(AdvancementSeparatorPrefab, Container.transform);
        for (int i = 0; i < br.Duels.Count; i++)
        {
            BattleRoyaleDuel duel = br.Duels[i];
            string line;
            if (duel.IsTie) line = $"{duel.Player1.Name} vs {duel.Player2.Name} - tie {duel.GetPoints(duel.Player1)}:{duel.GetPoints(duel.Player2)}";
            else line = $"{duel.Winner.Name} beat {duel.Loser.Name} {duel.GetPoints(duel.Winner)}:{duel.GetPoints(duel.Loser)}";

            UI_MatchOverviewPlayer row = Instantiate(PlayerRowPrefab, Container.transform);
            row.InitTextLine($"<size=70%>Duel {i + 1}:</size> {line}");
        }
    }
}
