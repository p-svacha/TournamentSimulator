using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Every match takes place in a country. Players playing at or near home get a bonus on the score of every skill.
/// </summary>
public static class MatchLocation
{
    public const int COUNTRY_BONUS = 5; // Player is from the country the match takes place in
    public const int REGION_BONUS = 3; // Player is from the same region
    public const int CONTINENT_BONUS = 1; // Player is from the same continent

    private static readonly string BonusColor = "#7FD17F";

    /// <summary>
    /// Returns the score bonus a player gets on every skill in a match at the given location. Only the highest applicable bonus counts.
    /// </summary>
    public static int GetBonus(Country location, Player player)
    {
        if (location == null || player.Country == null) return 0;
        if (player.Country == location) return COUNTRY_BONUS;
        if (!string.IsNullOrEmpty(location.Region) && player.Country.Region == location.Region) return REGION_BONUS;
        if (!string.IsNullOrEmpty(location.Continent) && player.Country.Continent == location.Continent) return CONTINENT_BONUS;
        return 0;
    }

    /// <summary>
    /// Returns a random country, weighted by population the same way player nationalities are.
    /// <br/>If candidates are given, only those can be picked (all countries otherwise). Excluded countries are only skipped as long as other candidates are left.
    /// </summary>
    public static Country GetRandomLocation(IEnumerable<Country> excluded = null, IEnumerable<Country> candidateCountries = null)
    {
        List<Country> candidates = candidateCountries == null ? Database.AllCountries : candidateCountries.Where(c => c != null).Distinct().ToList();
        if (candidates.Count == 0) candidates = Database.AllCountries;
        if (excluded != null)
        {
            HashSet<Country> excludedSet = new HashSet<Country>(excluded.Where(c => c != null));
            List<Country> remaining = candidates.Where(c => !excludedSet.Contains(c)).ToList();
            if (remaining.Count > 0) candidates = remaining;
        }
        return PlayerGenerator.GetRandomCountry(candidates);
    }

    /// <summary>
    /// Returns a rich text label like "in Germany" for displaying the location of a match, or an empty string if it has none.
    /// </summary>
    public static string GetLabel(Match match) => match.Location == null ? "" : "in " + match.Location.Name;

    /// <summary>
    /// Returns a small rich text suffix like " +5" for displaying the location bonus of a player next to their name, or an empty string if they have none.
    /// </summary>
    public static string GetBonusSuffix(Match match, Player player)
    {
        int bonus = match.GetLocationBonus(player);
        return bonus == 0 ? "" : $" <size=65%><color={BonusColor}>+{bonus}</color></size>";
    }
}
