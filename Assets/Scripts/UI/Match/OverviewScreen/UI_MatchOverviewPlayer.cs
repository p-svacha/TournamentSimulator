using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_MatchOverviewPlayer : MonoBehaviour
{
    [Header("Elements")]
    public Image Background;
    public TextMeshProUGUI RankText;
    public Image FlagIcon;
    public TextMeshProUGUI NameText;
    public TextMeshProUGUI ScoreText;
    public TextMeshProUGUI TiebreakerText;
    public TextMeshProUGUI EloChangeText;
    public GameObject SkillContainer;

    [Header("Prefabs")]
    public TextMeshProUGUI SkillTextPrefab;

    /// <summary>
    /// Sets the column titles of this row, used when this row acts as the title row of a match overview.
    /// </summary>
    public void InitAsTitleRow(Match m)
    {
        RankText.text = "";
        if (IsPreview(m))
        {
            ScoreText.text = "Elo";
            TiebreakerText.text = "World Rank";
            EloChangeText.text = "";
        }
        else if (m.Mode is MatchMode_BattleRoyale)
        {
            ScoreText.text = "Score";
            TiebreakerText.text = m.IsTeamMatch ? "Eliminations" : "Eliminations + Placement";
            EloChangeText.text = "Elo Change";
        }
        else
        {
            ScoreText.text = "Points";
            TiebreakerText.text = "Total Score (Tiebreaker)";
            EloChangeText.text = "Elo Change";
        }
    }

    /// <summary>
    /// A match that has not started yet shows a preview of the participants instead of results.
    /// </summary>
    private static bool IsPreview(Match m) => !m.IsDone && !m.IsRunning;

    /// <param name="rank">0-based rank of the participant within the match.</param>
    public void Init(Match m, MatchParticipant_Player p, int rank)
    {
        GetComponent<PlayerTooltipTarget>().Init(p.Player);
        TeamTooltipTarget.AttachNationalTeam(FlagIcon, p.Player);
        ClickTarget.Attach(Background, () => UI_Base.Instance.DisplayPlayer(p.Player));

        FlagIcon.sprite = p.Player.FlagBig;
        NameText.text = p.Player.Name + MatchLocation.GetBonusSuffix(m, p.Player);
        RankText.text = "";
        ScoreText.text = "";
        TiebreakerText.text = "";
        EloChangeText.text = "";

        if (IsPreview(m))
        {
            ScoreText.text = p.Player.Elo.ToString();
            TiebreakerText.text = "#" + p.Player.GetWorldRank();
        }

        if (m.IsDone)
        {
            RankText.text = (rank + 1) + ".";
            ScoreText.text = m.GetPlayerMatchScore(p).ToString();
            TiebreakerText.text = m.GetPlayerMatchTiebreakerScore(p).ToString();
            DisplayEloChange(p.EloChange);

            if (m.Mode is MatchMode_BattleRoyale br)
            {
                int elims = br.GetEliminationPoints(p.Player);
                ScoreText.text = m.GetPlayerMatchScore(p).ToString();
                TiebreakerText.text = m.IsTeamMatch ? elims.ToString() : $"{elims} + {br.GetPlacementPoints(p.Player)}";
            }
            else
            {
                foreach (MatchRound round in m.Rounds)
                {
                    TextMeshProUGUI skillText = Instantiate(SkillTextPrefab, SkillContainer.transform);

                    if (round == null)
                    {
                        skillText.text = "";
                        continue;
                    }

                    PlayerMatchRound pRound = round.PlayerResults.FirstOrDefault(x => x.Player == p.Player);
                    if (pRound == null)
                    {
                        skillText.text = "-";
                    }
                    else
                    {
                        int score = pRound.Score;
                        skillText.text = score.ToString();
                        if (pRound.Modifiers != null && pRound.Modifiers.Contains(Player.MISTAKE_MODIFIER)) skillText.color = Color.red;
                    }
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(GetComponent<RectTransform>());
            }

        }
    }

    private void DisplayEloChange(int eloChange)
    {
        EloChangeText.text = (eloChange >= 0 ? "+" : "") + eloChange;
        if (eloChange < 0) EloChangeText.color = ColorManager.Singleton.RedTextColor;
        else if (eloChange > 0) EloChangeText.color = ColorManager.Singleton.GreenTextColor;
    }

    /// <summary>
    /// Shows the result of a team in a finished battle royale team match.
    /// </summary>
    /// <param name="rank">0-based rank of the team within the match.</param>
    public void InitTeam(TeamMatch m, MatchParticipant_Team t, int rank)
    {
        GetComponent<PlayerTooltipTarget>().Init(null);
        TeamTooltipTarget.Attach(FlagIcon, t.Team);
        TeamTooltipTarget.Attach(NameText, t.Team);
        ClickTarget.Attach(Background, () => UI_Base.Instance.DisplayTeam(t.Team));

        FlagIcon.sprite = t.Team.FlagBig;
        NameText.text = t.Team.Name;
        RankText.text = m.IsDone ? (rank + 1) + "." : "";
        ScoreText.text = m.IsDone ? m.GetTeamMatchScore(t).ToString() : t.Team.Elo.ToString();
        TiebreakerText.text = "";
        EloChangeText.text = "";

        if (m.IsDone)
        {
            if (m.Mode is MatchMode_BattleRoyale br) TiebreakerText.text = $"{br.GetTeamEliminationPoints(t.Team)} + {br.GetTeamPlacementPoints(t.Team)}";
            DisplayEloChange(t.EloAfterMatch - t.EloBeforeMatch);
        }
    }

    /// <summary>
    /// Uses this row to display a single line of text, like an entry of a duel log.
    /// </summary>
    public void InitTextLine(string text)
    {
        GetComponent<PlayerTooltipTarget>().Init(null);
        FlagIcon.enabled = false;
        RankText.text = "";
        NameText.text = text;
        NameText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        NameText.overflowMode = TMPro.TextOverflowModes.Overflow;
        ScoreText.text = "";
        TiebreakerText.text = "";
        EloChangeText.text = "";
    }
}
