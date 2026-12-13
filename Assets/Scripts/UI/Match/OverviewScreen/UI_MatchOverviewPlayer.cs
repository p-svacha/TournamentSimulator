using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UI;

public class UI_MatchOverviewPlayer : MonoBehaviour
{
    [Header("Elements")]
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

        FlagIcon.sprite = p.Player.FlagBig;
        NameText.text = p.Player.Name;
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
            EloChangeText.text = (p.EloChange >= 0 ? "+" : "") + p.EloChange;
            if (p.EloChange < 0) EloChangeText.color = ColorManager.Singleton.RedTextColor;
            else if (p.EloChange > 0) EloChangeText.color = ColorManager.Singleton.GreenTextColor;

            if (m.Games.Count == 1)
            {
                Game game = m.Games[0];

                foreach (GameRound round in game.Rounds)
                {
                    TextMeshProUGUI skillText = Instantiate(SkillTextPrefab, SkillContainer.transform);

                    if (round == null)
                    {
                        skillText.text = "";
                        continue;
                    }

                    PlayerGameRound pRound = round.PlayerResults.FirstOrDefault(x => x.Player == p.Player);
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

            else throw new System.Exception("Not implemented yet for games with multiple matches.");
        }
    }
}
