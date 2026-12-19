using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Defines how the age of a specific player affects their skill drift, and when they retire.
/// <br/>A player's career is split into phases by age. Each phase has a bias that is added to the skill drift, so players tend to improve while young and decline when old.
/// </summary>
public class PlayerAgeProfile
{
    /// <summary>
    /// The ages at which each phase ends (exclusive). There is always one phase more than end ages; the last phase lasts until retirement.
    /// </summary>
    public List<int> PhaseEndAges { get; private set; }

    /// <summary>
    /// The mean change of the base value of every skill per season, for each phase.
    /// </summary>
    public List<float> PhaseBiases { get; private set; }

    /// <summary>
    /// The age at which the player retires at the end of a season.
    /// </summary>
    public int RetirementAge { get; private set; }

    public PlayerAgeProfile(List<int> phaseEndAges, List<float> phaseBiases, int retirementAge)
    {
        if (phaseBiases.Count != phaseEndAges.Count + 1) throw new System.Exception("An age profile needs exactly one bias more than phase end ages.");

        PhaseEndAges = phaseEndAges;
        PhaseBiases = phaseBiases;
        RetirementAge = retirementAge;
    }

    /// <summary>
    /// Returns the mean change of the base value of every skill per season at the given age.
    /// </summary>
    public float GetSeasonalSkillBias(int age)
    {
        for (int i = 0; i < PhaseEndAges.Count; i++)
        {
            if (age < PhaseEndAges[i]) return PhaseBiases[i];
        }
        return PhaseBiases.Last();
    }

    #region Save / Load

    public PlayerAgeProfileData ToData()
    {
        PlayerAgeProfileData data = new PlayerAgeProfileData();
        data.PhaseEndAges = new List<int>(PhaseEndAges);
        data.PhaseBiases = new List<float>(PhaseBiases);
        data.RetirementAge = RetirementAge;
        return data;
    }

    public PlayerAgeProfile(PlayerAgeProfileData data) : this(new List<int>(data.PhaseEndAges), new List<float>(data.PhaseBiases), data.RetirementAge) { }

    #endregion
}
