using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A round within a match, where the values of a single skill of a set of players are pitted against each other.
/// <br/>Which players take part in a round and how points are distributed is defined by the match mode.
/// </summary>
public class MatchRound
{
    public Match Match { get; private set; }
    public SkillDef Skill { get; private set; }
    public List<PlayerMatchRound> PlayerResults { get; private set; }

    public MatchRound(Match match, SkillDef skill, List<PlayerMatchRound> playerResults)
    {
        Match = match;
        Skill = skill;
        PlayerResults = playerResults;
    }

    public int NumParticipants => PlayerResults.Count;
    public bool HasParticipated(Player p) => PlayerResults.Any(r => r.Player == p);
    public PlayerMatchRound GetPlayerResult(Player p) => PlayerResults.FirstOrDefault(r => r.Player == p);
    public int GetPointsGained(Player p) => HasParticipated(p) ? GetPlayerResult(p).PointsGained : 0;
    public int GetScore(Player p) => HasParticipated(p) ? GetPlayerResult(p).Score : 0;
    public List<Player> PlayerRanking => PlayerResults.OrderByDescending(x => x.Score).Select(x => x.Player).ToList();

    #region Save / Load

    public MatchRoundData ToData()
    {
        MatchRoundData data = new MatchRoundData();
        data.Skill = Skill.DefName;
        data.PlayerResults = PlayerResults.Select(x => x.ToData()).ToList();
        return data;
    }

    public MatchRound(Match match, MatchRoundData data)
    {
        Match = match;
        Skill = DefDatabase<SkillDef>.GetNamed(data.Skill);
        PlayerResults = data.PlayerResults.Select(x => new PlayerMatchRound(x)).ToList();
    }

    #endregion
}
