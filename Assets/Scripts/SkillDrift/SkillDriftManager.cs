using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Handles all changes of player skills over time (skill drift).
/// <br/>Skills drift a little after every match and a lot at the end of every season. On top of the random drift, the age of a player adds a bias to their base values (young players tend to improve, old players tend to decline).
/// </summary>
public static class SkillDriftManager
{
    // Random drift after every match (uniform in [-range, range])
    private const float EOM_SKILL_ADJUSTMENT_RANGE = 0.5f;
    private const float EOM_INCONSISTENCY_ADJUSTMENT_RANGE = 0.2f;
    private const float EOM_MISTAKE_CHANCE_ADJUSTMENT_RANGE = 0.002f;

    // Random drift at the end of every season (uniform in [-range, range])
    private const float EOS_SKILL_ADJUSTMENT_RANGE = 5;
    private const float EOS_INCONSISTENCY_ADJUSTMENT_RANGE = 2f;
    private const float EOS_MISTAKE_CHANCE_ADJUSTMENT_RANGE = 0.02f;

    // Big drifts: on every drift, each skill has a small chance that its change is multiplied
    private const float BIG_DRIFT_CHANCE = 0.01f;
    private const float BIG_DRIFT_MULTIPLIER = 10f;

    // Age bias: the biases in the age profile are full-season means. This share of it is applied at the end of the season, the rest is spread over the matches of a season.
    private const float AGE_BIAS_END_OF_SEASON_SHARE = 0.5f;
    private const int EXPECTED_MATCHES_PER_SEASON = 13; // Median amount of matches an active player played per season in seasons 5 and 6

    // Age profile generation. All per-player variation is gaussian, so most players are close to the defaults but extreme outliers are possible.
    private static readonly int[] DEFAULT_PHASE_END_AGES = { 26, 29, 32 }; // Age bias phases: 20-26, 26-29, 29-32, 32+
    private const float PHASE_END_AGE_SD = 1.5f; // Standard deviation in years of each phase end age (~5% of players are off by 3+ years)
    private const int MIN_FIRST_PHASE_END_AGE = 21; // Every player has at least one season in their first phase
    private static readonly float[] DEFAULT_PHASE_BIASES = { 1f, 0.3f, -0.3f, -1f }; // Seasonal mean change of the base value of every skill per phase
    private const float PHASE_BIAS_RELATIVE_SD = 0.5f; // Each phase bias is scaled by a factor with mean 1 and this standard deviation (~2% of phases flip their direction)
    private const int MIN_RETIREMENT_AGE = 36; // Players never retire before this age, most retire a few years after it
    private const int MAX_RETIREMENT_AGE = 46; // ~99.7% of players retire until this age, only extreme outliers play longer

    #region Drift

    /// <summary>
    /// Adjusts all skills of a player by a tiny value. Gets called after every match the player played.
    /// </summary>
    public static void ApplyEndOfMatchDrift(Player player)
    {
        float ageBias = player.AgeProfile.GetSeasonalSkillBias(player.Age) * (1f - AGE_BIAS_END_OF_SEASON_SHARE) / EXPECTED_MATCHES_PER_SEASON;
        ApplyDrift(player, EOM_SKILL_ADJUSTMENT_RANGE, EOM_INCONSISTENCY_ADJUSTMENT_RANGE, EOM_MISTAKE_CHANCE_ADJUSTMENT_RANGE, ageBias);
    }

    /// <summary>
    /// Adjusts all skills of a player by a significant value. Gets called at the end of every season.
    /// </summary>
    public static void ApplyEndOfSeasonDrift(Player player)
    {
        float ageBias = player.AgeProfile.GetSeasonalSkillBias(player.Age) * AGE_BIAS_END_OF_SEASON_SHARE;
        ApplyDrift(player, EOS_SKILL_ADJUSTMENT_RANGE, EOS_INCONSISTENCY_ADJUSTMENT_RANGE, EOS_MISTAKE_CHANCE_ADJUSTMENT_RANGE, ageBias);
    }

    private static void ApplyDrift(Player player, float skillRange, float inconsistencyRange, float mistakeChanceRange, float skillBias)
    {
        foreach (Skill skill in player.Skills.Values)
        {
            float skillChange = Random.Range(-skillRange, skillRange) + skillBias;
            float inconsistencyChange = Random.Range(-inconsistencyRange, inconsistencyRange);
            float mistakeChanceChange = Random.Range(-mistakeChanceRange, mistakeChanceRange);

            if (Random.value < BIG_DRIFT_CHANCE)
            {
                skillChange *= BIG_DRIFT_MULTIPLIER;
                inconsistencyChange *= BIG_DRIFT_MULTIPLIER;
                mistakeChanceChange *= BIG_DRIFT_MULTIPLIER;
                Debug.Log($"Big skill drift for {player}: {skill.Def.Label} {(skillChange >= 0 ? "+" : "")}{skillChange:0.0}");
            }

            skill.AdjustBaseValue(skillChange);
            skill.AdjustInconsistency(inconsistencyChange);
            skill.AdjustMistakeChance(mistakeChanceChange);
        }
    }

    #endregion

    #region Age Profile

    /// <summary>
    /// Creates a new age profile with gaussian randomized phase ages, biases and retirement age.
    /// </summary>
    public static PlayerAgeProfile GenerateAgeProfile()
    {
        // Phase end ages, kept in order with every phase lasting at least one season
        List<int> phaseEndAges = new List<int>();
        int minAge = MIN_FIRST_PHASE_END_AGE;
        foreach (int age in DEFAULT_PHASE_END_AGES)
        {
            int phaseEndAge = Mathf.Max(minAge, Mathf.RoundToInt(HelperFunctions.NextGaussian(age, PHASE_END_AGE_SD)));
            phaseEndAges.Add(phaseEndAge);
            minAge = phaseEndAge + 1;
        }

        List<float> phaseBiases = new List<float>();
        foreach (float bias in DEFAULT_PHASE_BIASES) phaseBiases.Add(bias * HelperFunctions.NextGaussian(1f, PHASE_BIAS_RELATIVE_SD));

        // Half-normal distribution: most likely right at the minimum age, rarer the older
        float retirementAgeSd = (MAX_RETIREMENT_AGE - MIN_RETIREMENT_AGE) / 3f;
        int retirementAge = MIN_RETIREMENT_AGE + Mathf.FloorToInt(Mathf.Abs(HelperFunctions.NextGaussian(0f, retirementAgeSd)));

        return new PlayerAgeProfile(phaseEndAges, phaseBiases, retirementAge);
    }

    #endregion
}
