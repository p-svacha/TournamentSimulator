using System;
using System.Collections.Generic;

[Serializable]
public class MatchData
{
    public int Id { get; set; }
    public string Name { get; set; }
    public bool IsTeamMatch { get; set; }
    public int TournamentId { get; set; }
    public int GroupIndex { get; set; } // index refers to position in group list of tournament
    public int Quarter { get; set; }
    public int Day { get; set; }
    public int? LocationCountryId { get; set; }
    public MatchModeData Mode { get; set; }
    public bool IsDone { get; set; }
    public int MinPlayers { get; set; }
    public int MaxPlayers { get; set; }
    public List<MatchAdvancementData> AdvancementTargets { get; set; }
    public List<int> AdvancementLimits { get; set; }

    public List<MatchParticipantData> Participants { get; set; }

    // Only set once the match has started
    public List<string> Skills { get; set; }
    public List<MatchModifierData> Modifiers { get; set; }
    public List<MatchRoundData> Rounds { get; set; }

    // Only used for team matches
    public int NumTeams { get; set; }
    public int NumPlayersPerTeam { get; set; }
    public List<TeamMatchParticipantData> TeamParticipants { get; set; }
}
