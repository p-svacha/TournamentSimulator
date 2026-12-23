using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static class PlayerGenerator
{
    private static string NamePath = "Assets/Resources/Names/";

    private static Dictionary<string, List<string>> FemaleForenames;
    private static Dictionary<string, List<string>> MaleForenames;
    private static Dictionary<string, List<string>> Surnames;

    // Initial values
    private static float MIN_INITIAL_SKILL_BASE_VALUE = 2f;
    private static float MAX_INITIAL_SKILL_BASE_VALUE = 95f;

    private static float MIN_INITIAL_INCONSISTENCY = 0f;
    private static float MAX_INITIAL_INCONSISTENCY = 18f;

    private static float MIN_INITIAL_MISTAKE_CHANCE = 0f;
    private static float MAX_INITIAL_MISTAKE_CHANCE = 0.15f;

    #region Init

    public static void InitGenerator(List<Country> countries)
    {
        FemaleForenames = new Dictionary<string, List<string>>();
        MaleForenames = new Dictionary<string, List<string>>();
        Surnames = new Dictionary<string, List<string>>();

        // Limit that decides when a warning is logged for too few names for a country. Scales with country population. Decrease for more warnings.
        int minForenames = 16;
        float nameNumberWarningLimit = 3000000 / minForenames;
        int absoluteWarningLimit = (int)(3000000 / nameNumberWarningLimit);

        string line;
        foreach (Country c in countries)
        {
            string region = GetNameRegion(c);

            if (File.Exists(NamePath + "forenames/" + region + "_forenames_male.txt"))
            {
                // male forenames
                MaleForenames.Add(region, new List<string>());
                System.IO.StreamReader mForenamesFile = new System.IO.StreamReader(NamePath + "forenames/" + region + "_forenames_male.txt");
                while ((line = mForenamesFile.ReadLine()) != null) MaleForenames[region].Add(line);

                int warningLimit = (int)(Mathf.Max(GetScaledPopulation(c.Population) / nameNumberWarningLimit, absoluteWarningLimit));
                if (MaleForenames[region].Count < warningLimit) Debug.LogWarning("Only " + MaleForenames[region].Count + " male fornames in dataset for " + region + ". (Warning limit = " + warningLimit + ")");
            }
            else Debug.LogError("No male forenames found for " + region);

            if (File.Exists(NamePath + "forenames/" + region + "_forenames_female.txt"))
            {
                // female forenames
                FemaleForenames.Add(region, new List<string>());
                System.IO.StreamReader fForenamesFile = new System.IO.StreamReader(NamePath + "forenames/" + region + "_forenames_female.txt");
                while ((line = fForenamesFile.ReadLine()) != null) FemaleForenames[region].Add(line);

                int warningLimit = (int)(Mathf.Max(GetScaledPopulation(c.Population) / nameNumberWarningLimit, absoluteWarningLimit));
                if (FemaleForenames[region].Count < warningLimit) Debug.LogWarning("Only " + FemaleForenames[region].Count + " female fornames in dataset for " + region + ". (Warning limit = " + warningLimit + ")");
            }
            else Debug.LogError("No female forenames found for " + region);

            if (File.Exists(NamePath + "surnames/" + region + "_surnames.txt"))
            {
                // surnames
                Surnames.Add(region, new List<string>());
                System.IO.StreamReader surnamesFile = new System.IO.StreamReader(NamePath + "surnames/" + region + "_surnames.txt");
                while ((line = surnamesFile.ReadLine()) != null) Surnames[region].Add(line);

                int warningLimit = (int)(Mathf.Max(GetScaledPopulation(c.Population) * 2 / nameNumberWarningLimit, absoluteWarningLimit * 3));
                if (Surnames[region].Count < warningLimit) Debug.LogWarning("Only " + Surnames[region].Count + " surnames in dataset for " + region + ". (Warning limit = " + warningLimit + ")");
            }
            else Debug.LogError("No surnames found for " + region);
        }
    }

    /// <summary>
    /// Returns the identifier of a country as used in the names of its name files.
    /// </summary>
    private static string GetNameRegion(Country country) => country.Name.ToLower().Replace(" ", "-").Replace(",", "").Replace("\u00e9", "e"); // \u00e9 = e with acute accent, written as code so it survives file encoding changes

    #endregion

    public static Player GenerateRandomPlayer(string region, string continent)
    {
        Country country;
        if (region != "") country = GetRandomCountryFromRegion(Database.AllCountries.ToList(), region);
        else if (continent != "") country = GetRandomCountryFromContinent(Database.AllCountries.ToList(), continent);
        else country = GetRandomCountry(Database.AllCountries.ToList());

        string sex = GetRandomSex();
        string firstname = GetRandomFirstname(country, sex);
        string lastname = GetRandomLastname(country);

        Dictionary<SkillDef, Skill> skills = new Dictionary<SkillDef, Skill>();
        foreach (SkillDef skillDef in DefDatabase<SkillDef>.AllDefs)
        {
            Skill skill = GenerateNewRandomizedSkill(skillDef);
            skills.Add(skillDef, skill);
        }
        Player player = new Player(firstname, lastname, country, sex, skills);
        return player;
    }

    #region Initial Random Values

    public static string GetRandomFirstname(Country country, string sex)
    {
        string region = GetNameRegion(country);
        List<string> forenameCandidates;
        if (!MaleForenames.ContainsKey(region) || !FemaleForenames.ContainsKey(region)) Debug.LogError("No name found for " + region);
        if (sex == "m") forenameCandidates = MaleForenames[region];
        else forenameCandidates = FemaleForenames[region];
        string forename = forenameCandidates[Random.Range(0, forenameCandidates.Count)];
        return forename;
    }
    public static string GetRandomLastname(Country country)
    {
        string region = GetNameRegion(country);
        List<string> surnameCandidates = Surnames[region];
        string surname = surnameCandidates[Random.Range(0, surnameCandidates.Count)];
        return surname;
    }
    public static string GetRandomSex()
    {
        if (Random.value < 0.5f) return "m";
        else return "w";
    }

    public static Country GetRandomCountry(List<Country> countries)
    {
        return GetRandomCountryFrom(countries);
    }
    public static Country GetRandomCountryFromRegion(List<Country> countries, string region)
    {
        return GetRandomCountryFrom(countries.Where(x => x.Region == region).ToList());
    }
    public static Country GetRandomCountryFromContinent(List<Country> countries, string continent)
    {
        return GetRandomCountryFrom(countries.Where(x => x.Continent == continent).ToList());
    }
    private static Country GetRandomCountryFrom(List<Country> countries)
    {
        int sum = 0;
        foreach(Country c in countries)
        {
            int scaledPopulation = GetScaledPopulation(c.Population);
            sum += scaledPopulation;
        }
        int rng = Random.Range(0, sum);
        int tmp = 0;
        foreach (Country c in countries)
        {
            tmp += GetScaledPopulation(c.Population);
            if (rng < tmp) return c;
        }
        throw new System.Exception();
    }

    // Used so countries with low populations still have some chance to get picked
    // Some example resulting values:
    // Country            Population            Scaled Value
    // --------------------------------------------------------
    // Iceland            375'000               173
    // Finland            5'500'000             300
    // Germany            83'000'000            500
    // China              1'410'000'000         766
    private static int GetScaledPopulation(int population)
    {
        return (int)(Mathf.Pow(Mathf.Log10(population), 3));
    }

    public static Skill GenerateNewRandomizedSkill(SkillDef def)
    {
        float baseValue = GetRandomSkillBaseValue();
        float inconsistency = GetRandomInconsistency();
        float mistakeChance = GetRandomMistakeChance();
        return new Skill(def, baseValue, inconsistency, mistakeChance);
    }

    private static float GetRandomSkillBaseValue()
    {
        return Random.Range(MIN_INITIAL_SKILL_BASE_VALUE, MAX_INITIAL_SKILL_BASE_VALUE);
    }
    private static float GetRandomInconsistency()
    {
        return Random.Range(MIN_INITIAL_INCONSISTENCY, MAX_INITIAL_INCONSISTENCY);
    }
    private static float GetRandomMistakeChance()
    {
        return Random.Range(MIN_INITIAL_MISTAKE_CHANCE, MAX_INITIAL_MISTAKE_CHANCE);
    }


    #endregion
}
