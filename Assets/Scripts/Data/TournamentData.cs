using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TournamentData
{
    public int Id { get; set; }
    public string Name { get; set; }
    public List<string> Skills { get; set; }
    public int Format { get; set; }
    public int LeagueId { get; set; }
    public int Season { get; set; }
    public int? LocationCountryId { get; set; }
    public bool IsDone { get; set; }
    public List<int> Players { get; set; }
    public List<TournamentGroupData> Groups { get; set; }
    public List<int> Teams { get; set; }
    public int NumPlayersPerTeam { get; set; }
    public List<string> ModifierDefs { get; set; }
    public Dictionary<int, string> QualificationLabels { get; set; } // How each participant (player or team id) qualified. Only for tournaments where this can not be derived. Null in old saves.
}
