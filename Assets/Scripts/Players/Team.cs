using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A team of players that competes in team tournaments. A team is either a national team (all players of a country) or a club (a few contracted players).
/// </summary>
public class Team
{
    public int Id { get; private set; }
    public string Name { get; protected set; }
    public List<Player> Players { get; protected set; }
    public Sprite FlagBig { get; protected set; } // For clubs this is the logo
    public Sprite FlagSmall { get; protected set; } // For clubs this is the logo
    public Color Color1 { get; protected set; }
    public Color Color2 { get; protected set; }
    public Country Country { get; protected set; } // null if not a country team
    public bool IsCountryTeam => Country != null;

    // Club
    public bool IsClub { get; private set; }
    public string Acronym { get; private set; }
    public ClubBaseType ClubBaseType { get; private set; }
    /// <summary>
    /// Name of the country, region or continent the club is based in. Empty for world-wide clubs.
    /// </summary>
    public string ClubBaseLocation { get; private set; }
    /// <summary>
    /// How strongly (0-1) the club prefers players from its base location.
    /// </summary>
    public float ClubLocationBias { get; private set; }
    public Sprite Logo => FlagBig;
    /// <summary>
    /// Name of the logo file. Usually the club name, but a renamed club keeps its logo until there is one for the new name.
    /// </summary>
    private string LogoName;

    public int Elo { get; private set; }
    private List<TeamMatch> Matches = new List<TeamMatch>();

    // New country team
    public Team(Country c)
    {
        Id = Database.GetNewTeamId();

        Name = c.Name;
        Players = Database.AllPlayers.Where(x => x.Country == c).ToList();
        FlagBig = c.FlagBig;
        FlagSmall = c.FlagSmall;
        Country = c;

        Color[] mostCommonFlagColors = HelperFunctions.GetMostCommonColors(c.FlagBig);
        Color1 = mostCommonFlagColors[0];
        Color2 = mostCommonFlagColors[1];

        Elo = TournamentSimulator.DEFAULT_RATING;
    }

    // New club
    public Team(string name, string acronym, ClubBaseType baseType, string baseLocation, float locationBias)
    {
        Id = Database.GetNewTeamId();

        IsClub = true;
        Name = name;
        Acronym = acronym;
        ClubBaseType = baseType;
        ClubBaseLocation = baseLocation;
        ClubLocationBias = locationBias;
        Players = new List<Player>();

        Color1 = Random.ColorHSV(0f, 1f, 0.5f, 1f, 0.4f, 0.9f);
        Color2 = Random.ColorHSV(0f, 1f, 0.5f, 1f, 0.4f, 0.9f);
        InitClubLogo();

        Elo = TournamentSimulator.DEFAULT_RATING;
    }

    private void InitClubLogo()
    {
        if (LogoName == null || ClubManager.HasOwnLogo(Name)) LogoName = Name;
        FlagBig = ClubManager.GetClubLogo(LogoName);
        FlagSmall = FlagBig;
    }

    public void AddMatch(TeamMatch m) => Matches.Add(m);
    public List<TeamMatch> GetMatches() => Matches;
    /// <summary>
    /// All matches this team has completed, in chronological order. Battle royale matches are represented by their engagements.
    /// </summary>
    public List<TeamMatch> GetCompletedMatches() => Matches.Where(m => m.IsDone && !m.IsWrapper).OrderBy(m => m.AbsoluteDay).ThenBy(m => m.Id).ToList();

    /// <summary>
    /// Changes the name of this club everywhere, including past seasons.
    /// </summary>
    public void RenameClub(string name, string acronym)
    {
        if (!IsClub) throw new System.Exception($"Can't rename {Name} because it is not a club.");

        Name = name;
        Acronym = acronym;
        InitClubLogo();
    }

    /// <summary>
    /// Players of this team that have not retired yet.
    /// </summary>
    public List<Player> ActivePlayers => Players.Where(x => !x.IsRetired).ToList();

    public void AddPlayer(Player p)
    {
        Players.Add(p);
    }

    /// <summary>
    /// Signs the given player for this club until (including) the given season.
    /// </summary>
    public void SignPlayer(Player p, int contractEndSeason)
    {
        if (!IsClub) throw new System.Exception($"Can't sign players for {Name} because it is not a club.");
        if (p.Club != null) throw new System.Exception($"{p} can't join {Name} because they are already part of {p.Club.Name}.");

        Contract contract = new Contract(p, this, Database.Season, contractEndSeason);
        Database.AddContract(contract);
        Players.Add(p);
        p.SetCurrentContract(contract);
        Debug.Log($"{p} joins {Name} until the end of season {contractEndSeason}.");
    }

    /// <summary>
    /// Removes the given player from this club. Happens at the season transition (Database.Season is already the new season), so the contract ends with the previous season at the latest.
    /// <br/>The contract itself stays in the database as part of the club history.
    /// </summary>
    public void ReleasePlayer(Player p)
    {
        if (p.Club != this) throw new System.Exception($"{p} can't be released from {Name} because they are not part of it.");

        Contract contract = p.CurrentContract;
        contract.EndAfter(Database.Season - 1);
        if (contract.EndSeason < contract.StartSeason) Database.RemoveContract(contract); // Released before playing a single season for the club

        Players.Remove(p);
        p.SetCurrentContract(null);
        Debug.Log($"{p} leaves {Name}.");
    }

    /// <summary>
    /// Returns a list of players that will play for this team for the given match when the match is starting.
    /// </summary>
    public List<Player> GetPlayersForMatch(TeamMatch m)
    {
        // Sort players by their elo and take top x for match
        return ActivePlayers.OrderByDescending(x => x.Elo).Take(m.NumPlayersPerTeam).ToList();
    }

    public int GetAveragePlayerElo(int onlyCountNBestPlayers = 0)
    {
        if (ActivePlayers.Count == 0) return 0;
        if(onlyCountNBestPlayers == 0) return (int)ActivePlayers.Average(x => x.Elo);
        else return (int)ActivePlayers.OrderByDescending(x => x.Elo).Take(onlyCountNBestPlayers).Average(x => x.Elo);
    }

    public void SetElo(int value)
    {
        Elo = value;
    }

    /// <summary>
    /// Returns if the given player is from the country/region/continent this club is based in. Always false for world-wide clubs.
    /// </summary>
    public bool IsFromClubBaseLocation(Player p)
    {
        switch (ClubBaseType)
        {
            case ClubBaseType.Country: return p.Country.Name == ClubBaseLocation;
            case ClubBaseType.Region: return p.Country.Region == ClubBaseLocation;
            case ClubBaseType.Continent: return p.Country.Continent == ClubBaseLocation;
            default: return false;
        }
    }

    /// <summary>
    /// Returns how close a player is to this club's base location, from 1 (from the base location itself) to 0 (unrelated).
    /// <br/>Country based clubs: same country 1, same region 0.5, same continent 0.25.
    /// <br/>Region based clubs: same region 1, same continent 0.5.
    /// <br/>Continent based clubs: same continent 1.
    /// <br/>World-wide clubs: always 0.
    /// </summary>
    public float GetClubLocationProximity(Player p)
    {
        switch (ClubBaseType)
        {
            case ClubBaseType.Country:
                Country baseCountry = Database.GetCountry(ClubBaseLocation);
                if (p.Country == baseCountry) return 1f;
                if (p.Country.Region == baseCountry.Region) return 0.5f;
                if (p.Country.Continent == baseCountry.Continent) return 0.25f;
                return 0f;

            case ClubBaseType.Region:
                if (p.Country.Region == ClubBaseLocation) return 1f;
                string baseContinent = Database.AllCountries.First(c => c.Region == ClubBaseLocation).Continent;
                if (p.Country.Continent == baseContinent) return 0.5f;
                return 0f;

            case ClubBaseType.Continent:
                return p.Country.Continent == ClubBaseLocation ? 1f : 0f;

            default:
                return 0f;
        }
    }

    public string ClubBaseLocationLabel => ClubBaseType == ClubBaseType.World ? "World" : ClubBaseLocation;

    public override string ToString() => Name + " (" + Id + ")";

    #region Stats

    /// <summary>
    /// Returns the rank of this team by elo among all national teams (if national team) or all clubs (if club), or 0 if not ranked.
    /// </summary>
    public int GetWorldRank() => (IsClub ? Database.GetClubEloRanking() : Database.GetNationalTeamEloRanking()).IndexOf(this) + 1;

    #endregion

    #region Save / Load

    public TeamData ToData()
    {
        TeamData data = new TeamData();
        data.Id = Id;
        data.Name = Name;
        data.Players = IsClub ? null : Players.Select(x => x.Id).ToList(); // Club players are derived from the contracts
        data.Color1 = HelperFunctions.Color2Data(Color1);
        data.Color2 = HelperFunctions.Color2Data(Color2);
        data.CountryId = Country == null ? -1 : Country.Id;
        data.Elo = Elo;
        data.IsClub = IsClub;
        data.Acronym = Acronym;
        data.LogoName = LogoName;
        data.ClubBaseType = (int)ClubBaseType;
        data.ClubBaseLocation = ClubBaseLocation;
        data.ClubLocationBias = ClubLocationBias;
        return data;
    }

    public Team(TeamData data)
    {
        Id = data.Id;
        Name = data.Name;
        Players = data.IsClub ? new List<Player>() : data.Players.Select(id => Database.GetPlayer(id)).ToList(); // Club players get added when loading the contracts
        Color1 = HelperFunctions.Data2Color(data.Color1);
        Color2 = HelperFunctions.Data2Color(data.Color2);
        Country = data.CountryId == -1 ? null : Database.GetCountry(data.CountryId);

        if (IsCountryTeam)
        {
            FlagBig = Country.FlagBig;
            FlagSmall = Country.FlagSmall;
        }
        Elo = data.Elo;

        IsClub = data.IsClub;
        if (IsClub)
        {
            Acronym = data.Acronym;
            LogoName = data.LogoName; // Null in old saves
            ClubBaseType = (ClubBaseType)data.ClubBaseType;
            ClubBaseLocation = data.ClubBaseLocation;
            ClubLocationBias = data.ClubLocationBias;
            InitClubLogo();
        }
    }

    #endregion

}
