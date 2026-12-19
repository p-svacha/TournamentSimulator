using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class MatchModeDefs
{
    public static List<MatchModeDef> Defs => new List<MatchModeDef>()
    {
        new MatchModeDef()
        {
            DefName = "Classic",
            Label = "classic",
            Description = "All participants compete in every skill once. Points are awarded based on the ranking within each skill.",
            WorkerClass = typeof(MatchMode_Classic),
            SupportsTeamMatches = true,
        },

        new MatchModeDef()
        {
            DefName = "Knockout",
            Label = "knockout",
            Description = "All participants start with a number of lives. Each round, the worst participants lose a life and the best ones may gain one. The last one standing wins.",
            WorkerClass = typeof(MatchMode_Knockout),
            SupportsTeamMatches = false,
        },

        new MatchModeDef()
        {
            DefName = "BattleRoyale",
            Label = "battle royale",
            Description = "As long as participants from 2 or more sides are alive, two random ones play a full 1v1 against each other. The loser is eliminated. Each elimination is worth a point, and additional points are awarded for placement.",
            WorkerClass = typeof(MatchMode_BattleRoyale),
            SupportsTeamMatches = true,
            SimulationStepTime = 0.75f,
            FastSimulationStepTime = 0.05f,
        },
    };
}
