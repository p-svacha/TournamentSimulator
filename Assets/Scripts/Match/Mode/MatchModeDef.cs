using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A match mode defines the rules of a match: who takes part in each round, how points are distributed, when the match is over and how participants are ranked.
/// <br/>The rules themselves are implemented in the worker class, which is a subclass of MatchMode. Each match has its own instance of it holding the settings of that match.
/// </summary>
public class MatchModeDef : Def
{
    /// <summary>
    /// The MatchMode subclass implementing the rules of this mode.
    /// </summary>
    public Type WorkerClass { get; init; } = null;

    /// <summary>
    /// Flag if this mode can be used in team matches.
    /// </summary>
    public bool SupportsTeamMatches { get; init; } = false;

    /// <summary>
    /// Time in seconds between simulation steps when simulating a match of this mode at normal speed.
    /// </summary>
    public float SimulationStepTime { get; init; } = 1.5f;

    /// <summary>
    /// Time in seconds between simulation steps when simulating a match of this mode at fast speed.
    /// </summary>
    public float FastSimulationStepTime { get; init; } = 0.1f;

    public override bool Validate()
    {
        if (WorkerClass == null) ThrowValidationError("WorkerClass must be set.");
        if (!typeof(MatchMode).IsAssignableFrom(WorkerClass)) ThrowValidationError("WorkerClass must be a subclass of MatchMode.");
        return base.Validate();
    }
}
