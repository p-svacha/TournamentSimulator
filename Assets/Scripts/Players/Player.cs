using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Player
{
    public int Id { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public Country Country { get; private set; }
    public string Sex { get; private set; }
    public int Elo { get; private set; }
    public TournamentType LeagueType { get; private set; }
    public Dictionary<SkillDef, Skill> Skills { get; private set; }

    public League League => Database.GetCurrentLeague(LeagueType);
    public int CurrentLeaguePoints => League.Standings[this];
    public int LeagueRank => League.GetRankOf(this);
    public Sprite LeagueIcon => League == null ? ColorManager.Singleton.NoLeagueIcon : League.Icon;
    public Color LeagueColor => League == null ? ColorManager.Singleton.NoLeagueColor : League.Color;
    public Sprite FlagBig => Country.FlagBig;
    public Sprite FlagSmall => Country.FlagSmall;
    public int Age { get; set; }

    // Career
    public PlayerAgeProfile AgeProfile { get; private set; }
    public bool IsRetired { get; private set; }

    // Club
    /// <summary>
    /// The contract this player currently has with a club, or null if clubless. All contracts (including past ones) are stored in the database.
    /// </summary>
    public Contract CurrentContract { get; private set; }
    /// <summary>
    /// The club this player is currently contracted to, or null if clubless.
    /// </summary>
    public Team Club => CurrentContract?.Club;
    /// <summary>
    /// The last season of this player's contract with their club (0 if clubless).
    /// </summary>
    public int ClubContractEndSeason => CurrentContract == null ? 0 : CurrentContract.EndSeason;
    /// <summary>
    /// All contracts this player has ever had, oldest first.
    /// </summary>
    public List<Contract> GetContracts() => Database.GetContracts(this);

    public static string MISTAKE_MODIFIER = "Mistake";

    // Stats
    private List<Match> Matches = new List<Match>();
    public int NumCompletedMatches => Matches.Count(m => m.IsDone && !m.IsWrapper);
    /// <summary>
    /// Returns the rank of this player among all active players by elo, or 0 if retired.
    /// </summary>
    public int GetWorldRank() => Database.GetPlayerEloRanking().IndexOf(this) + 1;

    // New player
    public Player(string firstName, string lastName, Country country, string sex, Dictionary<SkillDef, Skill> skills)
    {
        Id = Database.GetNewPlayerId();

        FirstName = firstName;
        LastName = lastName;
        Sex = sex;
        Country = country;
        Age = 20;
        Skills = new Dictionary<SkillDef, Skill>(skills);

        Elo = TournamentSimulator.DEFAULT_RATING;

        LeagueType = TournamentType.None;
        AgeProfile = SkillDriftManager.GenerateAgeProfile();
    }

    public void AddMatch(Match m) => Matches.Add(m);
    public List<Match> GetMatches() => Matches;
    /// <summary>
    /// All matches this player has completed, in chronological order. Battle royale matches are represented by their engagements.
    /// </summary>
    public List<Match> GetCompletedMatches() => Matches.Where(m => m.IsDone && !m.IsWrapper).OrderBy(m => m.AbsoluteDay).ThenBy(m => m.Id).ToList();

    public float GetSkillBaseValue(SkillDef skillDef) => Skills[skillDef].BaseValue;

    /// <summary>
    /// Returns a match round result value for a specific skill, given the match state.
    /// <br/>The bonus (like a location bonus) is added to the score, unless the player makes a mistake.
    /// </summary>
    public PlayerMatchRound GetMatchRoundResult(SkillDef skillDef, int bonus = 0)
    {
        Skill skill = Skills[skillDef];
        return skill.GetMatchRoundResult(this, bonus);
    }
    


    /// <summary>
    /// Changes the name of this player everywhere, including past seasons.
    /// </summary>
    public void Rename(string firstName, string lastName)
    {
        FirstName = firstName;
        LastName = lastName;
    }

    public void SetElo(int value)
    {
        Elo = value;
    }
    public void SetLeague(TournamentType league)
    {
        LeagueType = league;
        Debug.Log("League of " + Name + " has been changed to " + league.ToString());
    }

    /// <summary>
    /// Ends the career of this player. Retired players are removed from their league and are not part of any competition or ranking anymore.
    /// </summary>
    public void Retire()
    {
        IsRetired = true;
        SetLeague(TournamentType.None);
        if (Club != null) Club.ReleasePlayer(this);
        Debug.Log($"{this} has retired at age {Age}.");
    }

    /// <summary>
    /// Only to be called from Team.SignPlayer / Team.ReleasePlayer (and when loading) so both sides of the connection stay in sync.
    /// </summary>
    public void SetCurrentContract(Contract contract)
    {
        CurrentContract = contract;
    }

    public override string ToString() => Name + " (" + Id + ")";
    public string Name => FirstName + " " + LastName;

    #region Save / Load

    public PlayerData ToData()
    {
        PlayerData data = new PlayerData();
        data.Id = Id;
        data.FirstName = FirstName;
        data.LastName = LastName;
        data.CountryId = Country.Id;
        data.Sex = Sex;
        data.Age = Age;
        data.Elo = Elo;
        data.LeagueType = (int)LeagueType;
        data.Skills = Skills.Select(x => x.Value.ToData()).ToList();
        data.AgeProfile = AgeProfile.ToData();
        data.IsRetired = IsRetired;
        return data;
    }

    public Player(PlayerData data)
    {
        Id = data.Id;
        FirstName = data.FirstName;
        LastName = data.LastName;
        Country = Database.GetCountry(data.CountryId);
        Sex = data.Sex;
        Age = data.Age;
        LeagueType = (TournamentType)data.LeagueType;
        Skills = data.Skills.Where(x => !SkillDefs.RemovedSkills.Contains(x.Skill)).ToDictionary(x => DefDatabase<SkillDef>.GetNamed(x.Skill), x => new Skill(x));
        Elo = data.Elo;
        AgeProfile = data.AgeProfile == null ? SkillDriftManager.GenerateAgeProfile() : new PlayerAgeProfile(data.AgeProfile); // Saves from before the skill drift update have no age profile yet
        IsRetired = data.IsRetired;
    }

    #endregion

}
