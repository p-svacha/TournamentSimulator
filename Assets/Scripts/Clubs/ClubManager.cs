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
    /// Standard deviation of the elo difference between a player and a club's target elo for the fit between them.
    /// </summary>
    private const float ELO_FIT_SD = 100f;
    /// <summary>
    /// Minimum fit between a club and a player, so every transfer stays possible.
    /// </summary>
    private const float MIN_ELO_FIT = 0.02f;
    /// <summary>
    /// A player from a club's base location is (1 + bias * this) times as likely to be picked.
    /// </summary>
    private const float LOCATION_BIAS_STRENGTH = 9f;
    /// <summary>
    /// How much a club's target elo is pulled from its current players' elo towards the player elo matching its rank among clubs.
    /// </summary>
    private const float CLUB_RANK_INFLUENCE = 0.5f;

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

        // Reference elos for the club rank influence: elos of the best players, as many as fit into all clubs
        List<int> referenceElos = Database.GetPlayerEloRanking().Take(NUM_CLUBS * PLAYERS_PER_CLUB).Select(p => p.Elo).ToList();
        List<Team> rankedClubs = Database.GetClubs().Where(c => c.GetMatches().Any(m => m.IsDone)).OrderByDescending(c => c.Elo).ToList();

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

                club = GetWeightedRandom(clubsWithOpenSpots.ToDictionary(c => c, c => GetFit(c, player, GetTargetElo(c, medianElo, rankedClubs, referenceElos))));
            }
            else
            {
                // A club looks for a player, slightly preferring good players
                club = clubsWithOpenSpots[Random.Range(0, clubsWithOpenSpots.Count)];
                float targetElo = GetTargetElo(club, medianElo, rankedClubs, referenceElos);
                player = GetWeightedRandom(clublessPlayers.ToDictionary(p => p, p => GetFit(club, p, targetElo) * Mathf.Exp((p.Elo - medianElo) / CLUB_QUALITY_BIAS_SCALE)));
            }

            club.SignPlayer(player, Database.Season + GetRandomContractLength() - 1);
            clublessPlayers.Remove(player);
            if (club.Players.Count >= PLAYERS_PER_CLUB) clubsWithOpenSpots.Remove(club);
        }

        Debug.Log("Transfer window closes.");
    }

    /// <summary>
    /// Returns the elo a club is looking for in new players.
    /// <br/>This is the average elo of its current players, pulled towards the player elo that matches the club's rank among all clubs (if it has played matches).
    /// <br/>Clubs without players or matches look for players around the median elo of clubless players.
    /// </summary>
    private static float GetTargetElo(Team club, int medianClublessElo, List<Team> rankedClubs, List<int> referenceElos)
    {
        bool hasPlayers = club.Players.Count > 0;
        int clubRank = rankedClubs.IndexOf(club);
        bool hasRank = clubRank >= 0 && referenceElos.Count > 0;

        float rankElo = 0f;
        if (hasRank)
        {
            float percentile = rankedClubs.Count <= 1 ? 0.5f : (float)clubRank / (rankedClubs.Count - 1);
            rankElo = referenceElos[Mathf.RoundToInt(percentile * (referenceElos.Count - 1))];
        }

        if (hasPlayers && hasRank) return Mathf.Lerp((float)club.Players.Average(p => p.Elo), rankElo, CLUB_RANK_INFLUENCE);
        if (hasPlayers) return (float)club.Players.Average(p => p.Elo);
        if (hasRank) return rankElo;
        return medianClublessElo;
    }

    /// <summary>
    /// Returns how well a player fits into a club, based on elo and location.
    /// </summary>
    private static float GetFit(Team club, Player player, float targetElo)
    {
        float eloDiff = (player.Elo - targetElo) / ELO_FIT_SD;
        float eloFit = Mathf.Max(MIN_ELO_FIT, Mathf.Exp(-0.5f * eloDiff * eloDiff));
        float locationFactor = club.IsFromClubBaseLocation(player) ? 1f + club.ClubLocationBias * LOCATION_BIAS_STRENGTH : 1f;
        return eloFit * locationFactor;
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
