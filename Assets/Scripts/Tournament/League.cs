using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class League
{
    public int Id { get; private set; }
    public string Name { get; private set; }
    public int Season { get; private set; }
    public TournamentType LeagueType { get; private set; }
    public Dictionary<Player, int> Standings { get; private set; }
    public int NumPromotions { get; private set; }
    public int NumRelegations { get; private set; }
    public List<Tournament> Tournaments { get; private set; }
    

    public Sprite Icon => ColorManager.Singleton.LeagueIcons[(int)LeagueType];
    public Color Color => ColorManager.Singleton.LeagueColors[(int)LeagueType];
    public List<Player> Players => Standings.Keys.ToList();
    public bool IsDone => Tournaments.All(x => x.IsDone);

    public League(string name, int season, int formatId, List<Player> players, int numPromotions, int numRelegations)
    {
        Id = Database.GetNewLeagueId();
        Name = name;
        Season = season;
        LeagueType = (TournamentType)formatId;
        NumPromotions = numPromotions;
        NumRelegations = numRelegations;

        Standings = new Dictionary<Player, int>();
        foreach (Player p in players) Standings.Add(p, 0);

        Tournaments = new List<Tournament>();
    }

    /// <summary>
    /// All league players ordered by league points, with the average match score as tiebreaker.
    /// </summary>
    public List<Player> Ranking
    {
        get
        {
            Dictionary<Player, float> averageScores = GetAverageMatchScores();
            return Standings.OrderByDescending(x => x.Value).ThenByDescending(x => averageScores.TryGetValue(x.Key, out float avg) ? avg : float.NaN).Select(x => x.Key).ToList();
        }
    }
    public Dictionary<int, List<Player>> PlayerRanking
    {
        get
        {
            List<Player> ranking = Ranking;
            Dictionary<int, List<Player>> dict = new Dictionary<int, List<Player>>();
            for (int i = 0; i < ranking.Count; i++) dict.Add(i, new List<Player>() { ranking[i] });
            return dict;
        }
    }
    public Dictionary<int, List<Team>> TeamRanking
    {
        get
        {
            List<Player> ranking = Ranking;
            Dictionary<int, List<Team>> dict = new Dictionary<int, List<Team>>();
            for (int i = 0; i < ranking.Count; i++) dict.Add(i, new List<Team>() { Database.GetNationalTeam(ranking[i].Country) });
            return dict;
        }
    }
    public int GetRankOf(Player p) => Ranking.IndexOf(p) + 1;

    /// <summary>
    /// Returns the average match score a player has scored across all matches in all tournaments of this league.
    /// </summary>
    public float GetAverageMatchScore(Player player) => GetAverageMatchScores().TryGetValue(player, out float avg) ? avg : float.NaN;

    /// <summary>
    /// Returns the average match score of every player that played a match in this league, computed in a single pass over all league matches.
    /// </summary>
    private Dictionary<Player, float> GetAverageMatchScores()
    {
        Dictionary<Player, int> totalScores = new Dictionary<Player, int>();
        Dictionary<Player, int> numMatches = new Dictionary<Player, int>();
        foreach (Tournament t in Tournaments)
        {
            foreach (Match m in t.Matches)
            {
                if (!m.IsDone) continue;
                foreach (MatchParticipant_Player participant in m.PlayerParticipants)
                {
                    totalScores.TryGetValue(participant.Player, out int total);
                    totalScores[participant.Player] = total + m.GetPlayerMatchScore(participant);
                    numMatches.Increment(participant.Player);
                }
            }
        }
        return totalScores.ToDictionary(x => x.Key, x => (float)x.Value / numMatches[x.Key]);
    }

    #region Qualification

    /// <summary>
    /// How a player got into this league season. The order is the display order in the participants tab.
    /// </summary>
    private enum QualificationType { Initial, Stayed, Promoted, Relegated, Revived, NewGeneration }

    /// <summary>
    /// Derives how the given player got into this league from the leagues of the previous season. Also returns the previous league the player was in (null if none).
    /// </summary>
    private (QualificationType type, League previousLeague) GetQualification(Player p)
    {
        League previousSame = Database.GetLeague(LeagueType, Season - 1);
        if (previousSame == null) return (QualificationType.Initial, null);
        if (previousSame.Standings.ContainsKey(p)) return (QualificationType.Stayed, previousSame);

        League previousUpper = LeagueType == TournamentType.GrandLeague ? null : Database.GetLeague(LeagueType - 1, Season - 1);
        if (previousUpper != null && previousUpper.Standings.ContainsKey(p)) return (QualificationType.Relegated, previousUpper);

        League previousLower = LeagueType == TournamentType.OpenLeague ? null : Database.GetLeague(LeagueType + 1, Season - 1);
        if (previousLower != null && previousLower.Standings.ContainsKey(p)) return (QualificationType.Promoted, previousLower);

        // Not in any league last season: either revived (played before) or newly generated
        bool hasPlayedBefore = p.GetMatches().Any(m => m.Season < Season);
        return (hasPlayedBefore ? QualificationType.Revived : QualificationType.NewGeneration, null);
    }

    public string GetQualificationLabel(Player p)
    {
        (QualificationType type, League previousLeague) = GetQualification(p);
        return type switch
        {
            QualificationType.Initial => "Initial player",
            QualificationType.Stayed => $"S{previousLeague.Season} {previousLeague.Name}",
            QualificationType.Promoted => $"Promoted from {previousLeague.Name}",
            QualificationType.Relegated => $"Relegated from {previousLeague.Name}",
            QualificationType.Revived => "Revived for best Elo",
            QualificationType.NewGeneration => "New generation",
            _ => null
        };
    }

    /// <summary>
    /// Orders the given players by how they got into this league (stayed, promoted, relegated, revived, new generation), then by their rank in their previous league, then by elo.
    /// </summary>
    public List<Player> OrderByQualification(List<Player> players)
    {
        Dictionary<League, List<Player>> previousRankings = new Dictionary<League, List<Player>>();
        int GetPreviousRank(League league, Player p)
        {
            if (league == null) return 0;
            if (!previousRankings.TryGetValue(league, out List<Player> ranking))
            {
                ranking = league.Ranking;
                previousRankings.Add(league, ranking);
            }
            return ranking.IndexOf(p);
        }

        return players
            .Select(p => (player: p, qualification: GetQualification(p)))
            .OrderBy(x => (int)x.qualification.type)
            .ThenBy(x => GetPreviousRank(x.qualification.previousLeague, x.player))
            .ThenByDescending(x => x.player.Elo)
            .Select(x => x.player)
            .ToList();
    }

    #endregion

    #region Save / Load

    public LeagueData ToData()
    {
        LeagueData data = new LeagueData();
        data.Id = Id;
        data.Name = Name;
        data.Season = Season;
        data.LeagueType = (int)LeagueType;
        data.Participants = Standings.Select(x => new LeagueParticipantData() { PlayerId = x.Key.Id, LeaguePoints = x.Value }).ToList();
        data.NumPromotions = NumPromotions;
        data.NumRelegations = NumRelegations;
        return data;
    }

    public League(LeagueData data)
    {
        Id = data.Id;
        Name = data.Name;
        Season = data.Season;
        LeagueType = (TournamentType)data.LeagueType;
        Standings = data.Participants.ToDictionary(p => Database.GetPlayer(p.PlayerId), p => p.LeaguePoints);
        NumPromotions = data.NumPromotions;
        NumRelegations = data.NumRelegations;

        Tournaments = new List<Tournament>();
    }

    #endregion
}
