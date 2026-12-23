using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Handles everything about clubs that happens at the season transition: creating new clubs, releasing players with expiring contracts and the transfer window.
/// </summary>
public static class ClubManager
{
    // Clubs
    public const int NUM_CLUBS = 16;
    public const int PLAYERS_PER_CLUB = 4;

    // Contracts
    private const int MAX_CONTRACT_LENGTH = 10; // Contract length n (1-10 seasons) is chosen with weight 1/n

    // Transfer window
    /// <summary>
    /// Chance that a transfer step is initiated by a clubless player (picking a club) rather than by a club (picking a player).
    /// </summary>
    private const float PLAYER_INITIATIVE_CHANCE = 0.5f;
    /// <summary>
    /// When a player initiates a transfer, players are prioritized by their rank among clubless players with weight exp(-rank / (numClubless * this)).
    /// </summary>
    private const float PLAYER_PRIORITY_SCALE = 0.25f;
    /// <summary>
    /// When a club initiates a transfer, better players are slightly preferred with weight exp((elo - median elo of clubless players) / this).
    /// </summary>
    private const float CLUB_QUALITY_BIAS_SCALE = 300f;
    /// <summary>
    /// Standard deviation of the difference between a player's elo and the club's elo for the fit between them.
    /// </summary>
    private const float ELO_FIT_SD = 200f;
    /// <summary>
    /// Minimum elo fit between a club and a player, so every transfer stays possible.
    /// </summary>
    private const float MIN_ELO_FIT = 0.05f;
    /// <summary>
    /// Location term of the fit: (1 + proximity * this) / (1 + this), so a player from the base location is (1 + this) times as attractive as an unrelated one, where proximity is how close a player is to the club's base location (1 = from the base location itself, see Team.GetClubLocationProximity).
    /// </summary>
    private const float LOCATION_BIAS_STRENGTH = 19f;

    private const string LOGO_PATH = "ClubLogos/";
    private const string FALLBACK_LOGO = "fallback";

    #region Season transition

    /// <summary>
    /// Gets called at the season transition after the new season has been set and all new players have been generated.
    /// </summary>
    public static void OnSeasonTransition()
    {
        CreateMissingClubs();
        ReleaseExpiredContracts();
        RunTransferWindow();
    }

    private static void CreateMissingClubs()
    {
        int numClubs = Database.GetClubs().Count;
        for (int i = numClubs; i < NUM_CLUBS; i++)
        {
            Team club = GenerateClub();
            Database.AddTeam(club);
            Debug.Log($"New club {club.Name} [{club.Acronym}] has been founded (based in {club.ClubBaseLocationLabel}, location bias {club.ClubLocationBias:0.00}).");
        }
    }

    private static void ReleaseExpiredContracts()
    {
        foreach (Team club in Database.GetClubs())
        {
            foreach (Player p in club.Players.Where(p => p.ClubContractEndSeason < Database.Season).ToList())
            {
                club.ReleasePlayer(p);
            }
        }
    }

    /// <summary>
    /// Fills all open spots in clubs with clubless players, either by a player picking a club or by a club picking a player, until all clubs are full.
    /// </summary>
    private static void RunTransferWindow()
    {
        Debug.Log("Transfer window opens.");

        List<Player> clublessPlayers = Database.ActivePlayers.Where(p => p.Club == null).ToList();
        List<Team> clubsWithOpenSpots = Database.GetClubs().Where(c => c.Players.Count < PLAYERS_PER_CLUB).ToList();

        while (clubsWithOpenSpots.Count > 0)
        {
            if (clublessPlayers.Count == 0)
            {
                Debug.LogWarning("Transfer window closes with open spots because there are no clubless players left.");
                break;
            }

            List<Player> rankedClublessPlayers = clublessPlayers.OrderByDescending(p => p.Elo).ToList();
            int medianElo = rankedClublessPlayers[rankedClublessPlayers.Count / 2].Elo;

            Player player;
            Team club;
            if (Random.value < PLAYER_INITIATIVE_CHANCE)
            {
                // A clubless player looks for a club, better players first
                float priorityScale = Mathf.Max(1f, rankedClublessPlayers.Count * PLAYER_PRIORITY_SCALE);
                Dictionary<Player, float> playerWeights = new Dictionary<Player, float>();
                for (int i = 0; i < rankedClublessPlayers.Count; i++) playerWeights.Add(rankedClublessPlayers[i], Mathf.Exp(-i / priorityScale));
                player = GetWeightedRandom(playerWeights);

                club = GetWeightedRandom(clubsWithOpenSpots.ToDictionary(c => c, c => GetFit(c, player)));
            }
            else
            {
                // A club looks for a player, slightly preferring good players
                club = clubsWithOpenSpots[Random.Range(0, clubsWithOpenSpots.Count)];
                player = GetWeightedRandom(clublessPlayers.ToDictionary(p => p, p => GetFit(club, p, qualityFactor: Mathf.Exp((p.Elo - medianElo) / CLUB_QUALITY_BIAS_SCALE))));
            }

            club.SignPlayer(player, Database.Season + GetRandomContractLength() - 1);
            clublessPlayers.Remove(player);
            if (club.Players.Count >= PLAYERS_PER_CLUB) clubsWithOpenSpots.Remove(club);
        }

        Debug.Log("Transfer window closes.");
    }

    /// <summary>
    /// Returns how well a player fits into a club: locationTerm^bias * eloTerm^(1 - bias), where bias is the club's location bias.
    /// <br/>The location term rewards players close to the club's base location (from 0.05 for unrelated players to 1 for players from the base location). The elo term is how close the player's elo is to the club's elo (also from 0.05 to 1), multiplied by the given quality factor (the good player bias when the club is picking).
    /// <br/>So clubs with a high bias prefer local players over a good elo fit, clubs with a low bias the other way around (0.5 = both count equally, world-wide clubs only care about elo).
    /// <br/>Clubs look for players around their own elo, so successful clubs attract better players over time. In the first transfer window all clubs have the default elo.
    /// </summary>
    private static float GetFit(Team club, Player player, float qualityFactor = 1f)
    {
        float eloDiff = (player.Elo - club.Elo) / ELO_FIT_SD;
        float eloTerm = Mathf.Max(MIN_ELO_FIT, Mathf.Exp(-0.5f * eloDiff * eloDiff)) * qualityFactor;
        // Both terms range from 0.05 to 1 (before the quality factor), so they are comparable between clubs: when a player picks a club, a club with a high bias is unattractive for players from elsewhere, a club with a low bias for players with a very different elo.
        float locationTerm = (1f + club.GetClubLocationProximity(player) * LOCATION_BIAS_STRENGTH) / (1f + LOCATION_BIAS_STRENGTH);

        float bias = club.ClubLocationBias;
        return Mathf.Pow(locationTerm, bias) * Mathf.Pow(eloTerm, 1f - bias);
    }

    private static int GetRandomContractLength()
    {
        Dictionary<int, float> weights = new Dictionary<int, float>();
        for (int i = 1; i <= MAX_CONTRACT_LENGTH; i++) weights.Add(i, 1f / i);
        return GetWeightedRandom(weights);
    }

    private static T GetWeightedRandom<T>(Dictionary<T, float> weights)
    {
        float sum = weights.Values.Sum();
        float rng = Random.Range(0f, sum);
        float tmp = 0f;
        foreach (var kvp in weights)
        {
            tmp += kvp.Value;
            if (rng < tmp) return kvp.Key;
        }
        return weights.Keys.Last(); // rng == sum
    }

    #endregion

    #region Club generation

    private static Team GenerateClub()
    {
        List<Team> existingClubs = Database.GetClubs();
        string name = ClubNameGenerator.GenerateName(existingClubs.Select(c => c.Name));
        string acronym = ClubNameGenerator.GenerateAcronym(name, existingClubs.Select(c => c.Acronym));

        ClubBaseType baseType = (ClubBaseType)Random.Range(0, 4);
        Country baseCountry = PlayerGenerator.GetRandomCountry(Database.AllCountries);
        string baseLocation = "";
        if (baseType == ClubBaseType.Country) baseLocation = baseCountry.Name;
        if (baseType == ClubBaseType.Region) baseLocation = baseCountry.Region;
        if (baseType == ClubBaseType.Continent) baseLocation = baseCountry.Continent;

        float locationBias = baseType == ClubBaseType.World ? 0f : Random.value;

        return new Team(name, acronym, baseType, baseLocation, locationBias);
    }

    private static Dictionary<string, Sprite> CachedLogos = new Dictionary<string, Sprite>();

    /// <summary>
    /// Clears the logo cache when entering play mode. Domain reload is disabled in this project, so without this, logos added while the editor is open would keep showing the fallback.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearLogoCache() => CachedLogos.Clear();

    /// <summary>
    /// Returns the logo of the club with the given name from Resources/ClubLogos/{name}.png, or the fallback logo if there is none.
    /// </summary>
    public static Sprite GetClubLogo(string clubName)
    {
        if (CachedLogos.TryGetValue(clubName, out Sprite cached)) return cached;

        Texture2D tex = Resources.Load<Texture2D>(LOGO_PATH + clubName);
        if (tex == null) tex = Resources.Load<Texture2D>(LOGO_PATH + FALLBACK_LOGO);
        Sprite logo = tex == null ? null : HelperFunctions.Texture2DToSprite(tex);
        if (logo == null) Debug.LogWarning($"No logo (and no fallback logo) found for club {clubName}.");

        CachedLogos.Add(clubName, logo);
        return logo;
    }

    /// <summary>
    /// Returns if the club with the given name has its own logo (and doesn't use the fallback logo).
    /// </summary>
    public static bool HasOwnLogo(string clubName) => Resources.Load<Texture2D>(LOGO_PATH + clubName) != null;

    #endregion
}
