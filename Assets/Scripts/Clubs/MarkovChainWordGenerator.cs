using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

/// <summary>
/// Character-based markov chain that generates new words (or names) that resemble the words it was trained on.
/// <br/>Simplified version of the generator in https://github.com/p-svacha/ProceduralTextGeneration.
/// </summary>
public class MarkovChainWordGenerator
{
    private const char WordStartChar = '˨';
    private const char WordEndChar = '˩';

    /// <summary>
    /// Length of the n-grams. The next character is always chosen based on the previous NGramLength - 1 characters.
    /// </summary>
    public int NGramLength { get; private set; }

    /// <summary>
    /// For each context (the previous NGramLength - 1 characters), how often each character followed it in the input words.
    /// </summary>
    private Dictionary<string, Dictionary<char, int>> Transitions = new Dictionary<string, Dictionary<char, int>>();

    public MarkovChainWordGenerator(IEnumerable<string> inputWords, int nGramLength)
    {
        if (nGramLength < 2) throw new System.Exception("n-gram length must be at least 2.");
        NGramLength = nGramLength;

        foreach (string word in inputWords) AddWord(word);
    }

    private void AddWord(string word)
    {
        string padded = new string(WordStartChar, NGramLength - 1) + word + WordEndChar;
        for (int i = NGramLength - 1; i < padded.Length; i++)
        {
            string context = padded.Substring(i - (NGramLength - 1), NGramLength - 1);
            char next = padded[i];

            if (!Transitions.TryGetValue(context, out Dictionary<char, int> followers))
            {
                followers = new Dictionary<char, int>();
                Transitions.Add(context, followers);
            }
            followers.Increment(next);
        }
    }

    /// <summary>
    /// Generates a new word. Returns null if the word would get longer than maxLength.
    /// </summary>
    public string GenerateWord(int maxLength)
    {
        StringBuilder word = new StringBuilder(new string(WordStartChar, NGramLength - 1));
        while (true)
        {
            string context = word.ToString(word.Length - (NGramLength - 1), NGramLength - 1);
            char next = Transitions[context].GetWeightedRandomElement();
            if (next == WordEndChar) break;

            word.Append(next);
            if (word.Length - (NGramLength - 1) > maxLength) return null;
        }
        return word.ToString(NGramLength - 1, word.Length - (NGramLength - 1));
    }
}
