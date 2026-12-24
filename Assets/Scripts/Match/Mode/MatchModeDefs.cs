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
            Description = "As long as 2 or more teams are alive, random ones face each other in engagements, which are full classic matches. All participating players are eliminated except the ones of the winning team. Each elimination is worth a point, and additional points are awarded for placement.",
            WorkerClass = typeof(MatchMode_BattleRoyale),
            SupportsTeamMatches = true,
        },
    };
}
