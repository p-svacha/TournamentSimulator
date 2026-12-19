using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class MatchModifierDefs
{
    public static List<MatchModifierDef> Defs => new List<MatchModifierDef>()
    {
        new MatchModifierDef()
        {
            DefName = "BIGCup",
            Skills = new List<SkillDef>() { SkillDefOf.Obstacle },
        }
    };
}
