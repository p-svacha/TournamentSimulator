using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// A match modifier adds a set of skills to be competed on in a match.
/// </summary>
public class MatchModifier
{
    public string Label { get; private set; }
    public List<SkillDef> Skills { get; private set; }

    public MatchModifier(MatchModifierDef def)
    {
        Label = def.Label;
        Skills = new List<SkillDef>(def.Skills);
    }

    #region Load / Save

    public MatchModifierData ToData()
    {
        MatchModifierData data = new MatchModifierData();

        data.Label = Label;
        data.SkillsAdded = Skills.Select(s => s.DefName).ToList();

        return data;
    }

    public MatchModifier(MatchModifierData data)
    {
        Label = data.Label;
        Skills = data.SkillsAdded.Select(s => DefDatabase<SkillDef>.GetNamed(s)).ToList();
    }

    #endregion
}
