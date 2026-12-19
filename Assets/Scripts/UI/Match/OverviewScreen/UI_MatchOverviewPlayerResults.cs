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

    public void DisplayMatch(Match match)
    {
        // Title Row
        TitleRow.InitAsTitleRow(match);
        HelperFunctions.DestroyAllChildredImmediately(TitleRow.SkillContainer);

        bool isBattleRoyale = match.Mode is MatchMode_BattleRoyale;

        // Skill columns (battle royale shows a duel log instead)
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

        // Team rows (battle royale team matches)
        if (isBattleRoyale && match is TeamMatch teamMatch)
        {
            int teamRank = 0;
            foreach (MatchParticipant_Team team in teamMatch.GetTeamRanking())
            {
                UI_MatchOverviewPlayer row = Instantiate(PlayerRowPrefab, Container.transform);
                row.InitTeam(teamMatch, team, teamRank);
                if (match.AdvancementLimits.Contains(teamRank)) Instantiate(AdvancementSeparatorPrefab, Container.transform);
                teamRank++;
            }
            Instantiate(AdvancementSeparatorPrefab, Container.transform);
        }

        // Player rows
        int rank = 0;
        foreach (MatchParticipant_Player part in match.GetPlayerRanking())
        {
            UI_MatchOverviewPlayer row = Instantiate(PlayerRowPrefab, Container.transform);
            row.Init(match, part, rank);

            if (!match.IsTeamMatch && match.AdvancementLimits.Contains(rank)) Instantiate(AdvancementSeparatorPrefab, Container.transform);

            rank++;
        }

        // Duel log
        if (isBattleRoyale && match.IsDone)
        {
            Instantiate(AdvancementSeparatorPrefab, Container.transform);
            MatchMode_BattleRoyale br = (MatchMode_BattleRoyale)match.Mode;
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
}
