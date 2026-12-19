using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Each match can have a set of match modifiers, that add additional skills to the game.
/// </summary>
public class MatchModifierDef : Def
{
    /// <summary>
    /// The set of skills that are added for this modifier.
    /// </summary>
    public List<SkillDef> Skills { get; init; } = new();
}
