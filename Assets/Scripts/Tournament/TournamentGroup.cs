using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Represents a group stage group in a tournament that is played in 1v1 round robin mode. (like world cup or euro)
/// <br/>Participants can either be players or teams. Draws are always allowed in groups.
/// <br/>Any group size is supported (round robin, with byes for odd sizes). By default one round is played per day.
/// </summary>
public class TournamentGroup
{
    public Tournament Tournament { get; private set; }
    public string Name { get; private set; }
    public int GroupSize { get; private set; }
    public List<int> Participants { get; private set; } // Id's of participants, which can either be players or teams
    public List<Team> ParticipantTeams => Participants.Select(id => Database.GetTeam(id)).ToList();
    public List<Player> ParticipantPlayers => Participants.Select(id => Database.GetPlayer(id)).ToList();
    public List<Match> Matches { get; private set; }
    public bool IsDone => Matches.All(x => x.IsDone);

    /// <summary>
    /// List indices of matches within tournament that participants in this group are advancing to (index in list = group rank). Can be empty if the advancements are handled by the tournament itself.
    /// </summary>
    public List<int> TargetMatchIndices { get; private set; }

    /// <summary>
    /// How many participants advance from this group (the top n of the leaderboard).
    /// </summary>
    public int NumAdvancements { get; private set; }

    // Settings
    public int PointsForWin { get; private set; }
    public int PointsForDraw { get; private set; }
    public int PointsForLoss { get; private set; }
    private List<int> PointDistribution = new List<int>() { 1, 0 };

    /// <summary>
    /// Creates a new tournament group where one round is played per day, starting on the given day. Advancing participants go to the given target matches.
    /// </summary>
    public TournamentGroup(Tournament t, string name, int groupSize, int pointsForWin, int pointsForDraw, int pointsForLoss, int startDayAbsolute, List<int> targetMatchIndices)
        : this(t, name, groupSize, pointsForWin, pointsForDraw, pointsForLoss, Enumerable.Range(startDayAbsolute, GetNumRounds(groupSize)).ToList(), targetMatchIndices, targetMatchIndices.Count) { }

    /// <summary>
    /// Creates a new tournament group of any size where each round is played on the given (absolute) day. Several rounds can be on the same day.
    /// </summary>
    public TournamentGroup(Tournament t, string name, int groupSize, int pointsForWin, int pointsForDraw, int pointsForLoss, List<int> roundDaysAbsolute, List<int> targetMatchIndices, int numAdvancements)
    {
        if (groupSize < 2) throw new System.Exception($"A group needs at least 2 participants (got {groupSize}).");
        if (roundDaysAbsolute.Count != GetNumRounds(groupSize)) throw new System.Exception($"A group of {groupSize} needs {GetNumRounds(groupSize)} round days, {roundDaysAbsolute.Count} were given.");
        if (numAdvancements < targetMatchIndices.Count || numAdvancements > groupSize) throw new System.Exception($"Invalid number of advancements ({numAdvancements}) for a group of {groupSize} with {targetMatchIndices.Count} target matches.");

        Tournament = t;
        Name = name;
        GroupSize = groupSize;
        Participants = new List<int>();
        PointsForWin = pointsForWin;
        PointsForDraw = pointsForDraw;
        PointsForLoss = pointsForLoss;
        TargetMatchIndices = targetMatchIndices;
        NumAdvancements = numAdvancements;

        // Create matches (same order as GetPairings)
        Matches = new List<Match>();
        List<List<(int, int)>> rounds = GetRoundRobinRounds(groupSize);
        for (int r = 0; r < rounds.Count; r++)
        {
            for (int m = 0; m < rounds[r].Count; m++)
            {
                if (Tournament.IsTeamTournament) CreateGroupTeamMatch(round: r + 1, matchIndex: m + 1, roundDaysAbsolute[r]);
                else CreateGroupMatch(round: r + 1, matchIndex: m + 1, roundDaysAbsolute[r]);
            }
        }
    }

    #region Round Robin

    /// <summary>
    /// Returns how many rounds a round robin with the given amount of participants has. With an odd amount, one participant has a bye each round.
    /// </summary>
    public static int GetNumRounds(int groupSize) => groupSize % 2 == 0 ? groupSize - 1 : groupSize;

    /// <summary>
    /// Returns the pairings (as seed indices) of all rounds of a round robin using the circle method. Every participant plays every other one exactly once.
    /// </summary>
    public static List<List<(int, int)>> GetRoundRobinRounds(int groupSize)
    {
        List<int> circle = Enumerable.Range(0, groupSize).ToList();
        if (groupSize % 2 == 1) circle.Add(-1); // Bye
        int n = circle.Count;

        List<List<(int, int)>> rounds = new List<List<(int, int)>>();
        for (int r = 0; r < n - 1; r++)
        {
            List<(int, int)> pairings = new List<(int, int)>();
            for (int i = 0; i < n / 2; i++)
            {
                int a = circle[i];
                int b = circle[n - 1 - i];
                if (a != -1 && b != -1) pairings.Add((a, b));
            }
            rounds.Add(pairings);

            // Rotate everything except the first element
            int last = circle[n - 1];
            circle.RemoveAt(n - 1);
            circle.Insert(1, last);
        }
        return rounds;
    }

    private List<(int, int)> GetPairings() => GetRoundRobinRounds(GroupSize).SelectMany(r => r).ToList();

    #endregion

    /// <summary>
    /// Sets the teams in this group according to the seeding in the given list and adds them to the according matches.
    /// </summary>
    public void SetParticipants(List<Team> teams)
    {
        if (!Tournament.IsTeamTournament) throw new System.Exception("Can't add teams to a group of a solo tournament.");
        if (teams.Count != GroupSize) throw new System.Exception($"Number of teams must match group size. (expected: {GroupSize}, received {teams.Count})");

        Participants = teams.Select(t => t.Id).ToList();

        List<(int, int)> pairings = GetPairings();
        for (int i = 0; i < pairings.Count; i++)
        {
            ((TeamMatch)Matches[i]).AddTeamToMatch(teams[pairings[i].Item1]);
            ((TeamMatch)Matches[i]).AddTeamToMatch(teams[pairings[i].Item2]);
        }
    }

    /// <summary>
    /// Sets the players in this group according to the seeding in the given list and adds them to the according matches.
    /// </summary>
    public void SetParticipants(List<Player> players)
    {
        if (Tournament.IsTeamTournament) throw new System.Exception("Can't add players to a group of a team tournament.");
        if (players.Count != GroupSize) throw new System.Exception($"Number of players must match group size. (expected: {GroupSize}, received {players.Count})");

        Participants = players.Select(t => t.Id).ToList();

        List<(int, int)> pairings = GetPairings();
        for (int i = 0; i < pairings.Count; i++)
        {
            Matches[i].AddPlayerToMatch(players[pairings[i].Item1]);
            Matches[i].AddPlayerToMatch(players[pairings[i].Item2]);
        }
    }

    private void CreateGroupTeamMatch(int round, int matchIndex, int dayAbsolute)
    {
        int quarter = Database.ToRelativeQuarter(dayAbsolute);
        int day = Database.ToRelativeDay(dayAbsolute);
        
        TeamMatch match = new TeamMatch("Round " + round + " - Match " + matchIndex, Tournament, quarter, day, new MatchMode_Classic(Tournament.GetBasicPointDistribution(Tournament.NumPlayersPerTeam * 2), PointDistribution), numTeams: 2, Tournament.NumPlayersPerTeam, group: this);

        Matches.Add(match);
        Tournament.Matches.Add(match);
    }

    private void CreateGroupMatch(int round, int matchIndex, int dayAbsolute)
    {
        int quarter = Database.ToRelativeQuarter(dayAbsolute);
        int day = Database.ToRelativeDay(dayAbsolute);

        Match match = new SoloMatch("Round " + round + " - Match " + matchIndex, Tournament, quarter, day, new MatchMode_Classic(PointDistribution), maxPlayers: 2, group: this);

        Matches.Add(match);
        Tournament.Matches.Add(match);
    }

    public List<TournamentGroupParticipant> GetGroupLeaderboard()
    {
        if(Tournament.IsTeamTournament)
        {
            Dictionary<Team, TournamentGroupParticipant> leaderboard = new Dictionary<Team, TournamentGroupParticipant>();
            foreach (Team team in ParticipantTeams)
            {
                leaderboard.Add(team, new TournamentGroupParticipant(this, team));
                foreach (TeamMatch m in GetMatchesOf(team))
                {
                    if (!m.IsDone) continue;

                    MatchParticipant_Team teamParticipant = m.GetParticipant(team);
                    MatchParticipant_Team opponentParticipant = m.GetOpponent(team);

                    int teamMatchScore = m.GetTeamMatchScore(teamParticipant);
                    int oppMatchScore = m.GetTeamMatchScore(opponentParticipant);

                    leaderboard[team].NumMatches++;
                    leaderboard[team].TotalMatchPointsGained += teamMatchScore;
                    leaderboard[team].TotalMatchPointsLost += oppMatchScore;

                    if (teamMatchScore > oppMatchScore) leaderboard[team].GroupPoints += PointsForWin;
                    else if(teamMatchScore == oppMatchScore) leaderboard[team].GroupPoints += PointsForDraw;
                    else leaderboard[team].GroupPoints += PointsForLoss;
                }
            }

            List<TournamentGroupParticipant> lbList = leaderboard.Values.OrderByDescending(x => x.GroupPoints).ThenByDescending(x => x.TotalMatchPointRatio).ThenByDescending(x => x.TotalMatchPointsGained).ToList();
            for (int i = 0; i < lbList.Count; i++) lbList[i].Rank = i + 1;
            return lbList;
        }
        else throw new System.Exception("Group leaderboard not yet implemented for individual players, should basically be the same as team.");
    }

    /// <summary>
    /// Gets executed once all matches in a group are done. Advancing teams will be added to the next matches.
    /// </summary>
    public void Conclude()
    {
        // Advancements
        if (Tournament.IsTeamTournament)
        {
            Debug.Log($"Concluding tournament group with {TargetMatchIndices.Count} advancements to target matches.");
            for (int i = 0; i < TargetMatchIndices.Count; i++)
            {
                int rank = i;
                Team advancingTeam = GetGroupLeaderboard()[rank].Team;
                TeamMatch targetMatch = (TeamMatch)Tournament.Matches[TargetMatchIndices[rank]];
                int seed = rank;
                Debug.Log($"{advancingTeam.Name} is advancing to {targetMatch} as seed {seed}.");
                targetMatch.AddTeamToMatch(advancingTeam, seed: rank);
            }
        }
        else throw new System.Exception("Advancements not yet implemented for individual players, should basically be the same as team.");
    }

    private List<TeamMatch> GetMatchesOf(Team t)
    {
        return Matches.Select(x => (TeamMatch)x).Where(x => x.IncludesTeam(t)).ToList();
    }

    #region Save / Load

    public TournamentGroupData ToData()
    {
        TournamentGroupData data = new TournamentGroupData();
        data.Name = Name;
        data.Size = GroupSize;
        data.Participants = Participants;
        data.TargetMatchIndices = TargetMatchIndices;
        data.NumAdvancements = NumAdvancements;
        data.PointsForWin = PointsForWin;
        data.PointsForDraw = PointsForDraw;
        data.PointsForLoss = PointsForLoss;
        return data;
    }

    public TournamentGroup(Tournament t, TournamentGroupData data)
    {
        Tournament = t;
        Name = data.Name;
        GroupSize = data.Size;
        Participants = data.Participants;
        TargetMatchIndices = data.TargetMatchIndices;
        NumAdvancements = data.NumAdvancements ?? TargetMatchIndices.Count;
        PointsForWin = data.PointsForWin;
        PointsForDraw = data.PointsForDraw;
        PointsForLoss = data.PointsForLoss;

        Matches = new List<Match>();
    }

    #endregion
}
