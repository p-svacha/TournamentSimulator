using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Generates club names and acronyms using a markov chain trained on names of real teams.
/// <br/>The input data is normalized to lowercase letters, spaces and '#' (placeholder for any number). After generation, the '#' get replaced by real numbers and the name is recapitalized.
/// </summary>
public static class ClubNameGenerator
{
    private const string INPUT_PATH = "Assets/Resources/Names/Teams/teams.txt";
    private const int NGRAM_LENGTH = 4;

    private const int MIN_NAME_LENGTH = 4;
    private const int MAX_NAME_LENGTH = 28;
    private const int MAX_WORDS = 4;
    private const int MAX_ATTEMPTS = 1000;

    private const int MAX_ACRONYM_LENGTH = 4;
    private const int FULL_CAPS_MAX_WORD_LENGTH = 2; // Words with up to this many letters are fully capitalized (FC, AC, ...)

    private const char NUMBER_PLACEHOLDER = '#';

    private static MarkovChainWordGenerator Generator;
    private static HashSet<string> InputNames;
    private static List<string> InputNumbers;

    private static readonly Dictionary<char, string> SpecialLetterReplacements = new Dictionary<char, string>()
    {
        { 'ø', "o" }, { 'æ', "ae" }, { 'œ', "oe" }, { 'ß', "ss" }, { 'ł', "l" }, { 'đ', "d" }, { 'ð', "d" }, { 'þ', "th" }, { 'ı', "i" },
    };

    #region Init

    private static void Init()
    {
        InputNames = new HashSet<string>();
        InputNumbers = new List<string>();
        int numSkipped = 0;

        foreach (string line in File.ReadAllLines(INPUT_PATH, Encoding.UTF8))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            string name = Normalize(line, InputNumbers);
            if (name == null) { numSkipped++; continue; }
            InputNames.Add(name); // HashSet ignores duplicates
        }

        if (InputNumbers.Count == 0) InputNumbers.Add("1");

        Generator = new MarkovChainWordGenerator(InputNames, NGRAM_LENGTH);
        Debug.Log($"Club name generator initialized with {InputNames.Count} distinct names ({numSkipped} lines skipped because of unsupported characters).");
    }

    /// <summary>
    /// Converts a line of the input data to lowercase letters, spaces, and '#' for numbers (optionally followed by a '.', like in "1. FC").
    /// <br/>Returns null if the line contains letters that can't be converted to a-z (like non-latin scripts).
    /// <br/>All numbers that are found get added to the given list.
    /// </summary>
    private static string Normalize(string line, List<string> foundNumbers)
    {
        string s = line.Replace("&amp;", "&");
        s = Regex.Replace(s, @"\(.*?\)", " "); // Remove additions in brackets, like "(formerly X)"

        // Replace letters that don't decompose into a base letter + accent
        StringBuilder sb = new StringBuilder();
        foreach (char c in s.ToLowerInvariant())
        {
            if (SpecialLetterReplacements.TryGetValue(c, out string replacement)) sb.Append(replacement);
            else sb.Append(c);
        }

        // Remove accents (é -> e)
        string decomposed = sb.ToString().Normalize(NormalizationForm.FormD);
        sb.Clear();
        foreach (char c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        }
        s = sb.ToString().Normalize(NormalizationForm.FormC);

        // Numbers become placeholders
        foreach (System.Text.RegularExpressions.Match m in Regex.Matches(s, @"\d+")) foundNumbers.Add(m.Value);
        s = Regex.Replace(s, @"\d+", NUMBER_PLACEHOLDER.ToString());

        // Keep only supported characters
        sb.Clear();
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c >= 'a' && c <= 'z') sb.Append(c);
            else if (c == NUMBER_PLACEHOLDER) sb.Append(c);
            else if (c == '.' && i > 0 && s[i - 1] == NUMBER_PLACEHOLDER) sb.Append(c); // "1. FC"
            else if (c == ' ' || c == '-' || c == '_' || c == '/' || c == '+') sb.Append(' ');
            else if (char.IsLetter(c)) return null; // Unsupported letter
            // Other characters (&, ', !, ...) are dropped
        }

        s = Regex.Replace(sb.ToString(), @" +", " ").Trim();
        return s.Length == 0 ? null : s;
    }

    #endregion

    #region Generation

    /// <summary>
    /// Generates a new club name that does not exist in the input data and is not in the given list of taken names.
    /// </summary>
    public static string GenerateName(IEnumerable<string> takenNames)
    {
        if (Generator == null) Init();

        HashSet<string> taken = new HashSet<string>(takenNames.Select(x => x.ToLowerInvariant()));
        for (int i = 0; i < MAX_ATTEMPTS; i++)
        {
            string raw = Generator.GenerateWord(MAX_NAME_LENGTH);
            if (raw == null) continue;
            if (raw.Length < MIN_NAME_LENGTH) continue;
            if (raw.Split(' ').Length > MAX_WORDS) continue;
            if (raw.Count(c => c >= 'a' && c <= 'z') < 3) continue;
            if (InputNames.Contains(raw)) continue; // Don't use names of existing teams

            string name = Finalize(raw);
            if (taken.Contains(name.ToLowerInvariant())) continue;
            return name;
        }
        throw new System.Exception($"Failed to generate a new club name after {MAX_ATTEMPTS} attempts.");
    }

    /// <summary>
    /// Replaces number placeholders with numbers from the input data and recapitalizes all words.
    /// </summary>
    private static string Finalize(string raw)
    {
        List<string> words = new List<string>();
        foreach (string word in raw.Split(' '))
        {
            StringBuilder w = new StringBuilder();
            foreach (char c in word)
            {
                if (c == NUMBER_PLACEHOLDER) w.Append(InputNumbers[Random.Range(0, InputNumbers.Count)]);
                else w.Append(c);
            }

            string s = w.ToString();
            int numLetters = s.Count(char.IsLetter);
            if (numLetters > 0 && numLetters <= FULL_CAPS_MAX_WORD_LENGTH) s = s.ToUpperInvariant();
            else if (s.Length > 0) s = char.ToUpperInvariant(s[0]) + s.Substring(1);
            words.Add(s);
        }
        return string.Join(" ", words);
    }

    /// <summary>
    /// Generates an acronym for the given club name that is not in the given list of taken acronyms.
    /// <br/>Uses the initials of all words (or full short words like "FC"), or the first letters of the name if it only has one word.
    /// </summary>
    public static string GenerateAcronym(string name, IEnumerable<string> takenAcronyms)
    {
        HashSet<string> taken = new HashSet<string>(takenAcronyms);
        List<string> words = name.Split(' ').Where(w => w.Any(char.IsLetter)).ToList();
        string lettersOnly = new string(name.Where(char.IsLetter).ToArray()).ToUpperInvariant();

        List<string> candidates = new List<string>();

        // Initials
        StringBuilder initials = new StringBuilder();
        foreach (string word in words)
        {
            string letters = new string(word.Where(char.IsLetter).ToArray());
            if (letters.Length <= FULL_CAPS_MAX_WORD_LENGTH) initials.Append(letters.ToUpperInvariant());
            else initials.Append(char.ToUpperInvariant(letters[0]));
        }
        string initialsString = initials.ToString();
        if (initialsString.Length > MAX_ACRONYM_LENGTH) initialsString = initialsString.Substring(0, MAX_ACRONYM_LENGTH);
        if (initialsString.Length >= 2) candidates.Add(initialsString);

        // First letters of the name
        if (lettersOnly.Length >= 3) candidates.Add(lettersOnly.Substring(0, 3));
        if (lettersOnly.Length >= 4) candidates.Add(lettersOnly.Substring(0, 4));

        // Initials extended with letters of the last word
        if (words.Count > 0)
        {
            string lastWord = new string(words.Last().Where(char.IsLetter).ToArray()).ToUpperInvariant();
            for (int i = 1; i < lastWord.Length && initialsString.Length + i <= MAX_ACRONYM_LENGTH; i++)
                candidates.Add(initialsString + lastWord.Substring(1, i));
        }

        foreach (string candidate in candidates)
            if (!taken.Contains(candidate)) return candidate;

        // Fallback: Add a number
        string baseAcronym = candidates.Count > 0 ? candidates[0] : "CLB";
        for (int i = 2; ; i++)
        {
            string candidate = baseAcronym + i;
            if (!taken.Contains(candidate)) return candidate;
        }
    }

    #endregion
}
