using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A 1v1v1v1v1v1......v1 match
/// </summary>
public class SoloMatch : Match
{
    public SoloMatch(string name, Tournament tournament, int quarter, int day, MatchMode mode, int maxPlayers, int minPlayers = -1, TournamentGroup group = null)
        : base(name, tournament, quarter, day, mode, maxPlayers, minPlayers, group) { }

    public override bool IsTeamMatch => false;

    public override int NumParticipants => PlayerParticipants.Count;

    protected override void SetDone()
    {
        MarkMatchAsDone();
        AdjustPlayerElos();
        SetPlayerAdvancements();
        TryConcludeParents();
    }

    private void SetPlayerAdvancements()
    {
        for (int i = 0; i < AdvancementsTargets.Count; i++)
        {
            MatchAdvancementTarget advancement = AdvancementsTargets[i];
            if (advancement.SourceRank >= PlayerRanking.Count) continue;

            Player advancingPlayer = PlayerRanking[advancement.SourceRank];
            Debug.Log(advancingPlayer.ToString() + " is advancing to " + advancement.TargetMatch.ToString());
            int targetSeed = advancement.TargetSeed;
            Debug.Log($"{advancingPlayer.Name} is advancing to {advancement.TargetMatch} as seed {targetSeed}.");
            advancement.TargetMatch.AddPlayerToMatch(advancingPlayer, targetSeed);
        }
    }

    #region Save / Load

    public SoloMatch(MatchData data) : base(data)
    {
        LoadMatchMode(data);
    }

    #endregion
}
