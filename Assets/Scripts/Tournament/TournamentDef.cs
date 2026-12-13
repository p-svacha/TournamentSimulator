using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TournamentDef : Def
{
    /// <summary>
    /// The number of players/teams participating.
    /// </summary>
    public int NumParticipants { get; init; }

    /// <summary>
    /// The format that this tournament is played in.
    /// </summary>
    public TournamentFormatDef Format { get; init; }

    /// <summary>
    /// The breakdown of how participants qualify for this tournament.
    /// </summary>
    public List<TournamentQualificationBatch> Qualification { get; init; }
}
