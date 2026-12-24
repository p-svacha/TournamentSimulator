using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class SkillDefs
{
    /// <summary>
    /// The set of skills that every game of a tournament is competed on by default. More may be added per game with game modifiers.
    /// </summary>
    public static List<SkillDef> DefaultTournamentSkills => new List<SkillDef>()
    {
        SkillDefOf.Agility,
        SkillDefOf.BallControl,
        SkillDefOf.Dribbling,
        SkillDefOf.Jumping,
        SkillDefOf.MentalityGeneral,
        SkillDefOf.Passing,
        SkillDefOf.Positioning,
        SkillDefOf.Shooting,
        SkillDefOf.Sprint,
        SkillDefOf.Stamina,
        SkillDefOf.Strength,
    };

    /// <summary>
    /// DefNames of skills that existed in the past but were never used in a match. They are ignored when loading players from older saves.
    /// </summary>
    public static readonly HashSet<string> RemovedSkills = new HashSet<string>() { "Gaming" };

    /// <summary>
    /// IMPORTANT!
    /// Never remove or rename DefNames of existing SkillDefs, as that would ruin the history and break the game!
    /// </summary>
    public static List<SkillDef> Defs => new List<SkillDef>()
    {
        new SkillDef()
        {
            DefName = "Agility",
            Label = "agility",
            Triplet = "AGI",
        },

        new SkillDef()
        {
            DefName = "BallControl",
            Label = "Ball Control",
            Triplet = "BCT",
        },

        new SkillDef()
        {
            DefName = "Dribbling",
            Label = "Dribbling",
            Triplet = "DRB",
        },

        new SkillDef()
        {
            DefName = "Jumping",
            Label = "Jumping",
            Triplet = "JMP",
        },

        new SkillDef()
        {
            DefName = "MentalityGeneral",
            Label = "Mentality",
            Triplet = "MNT",
        },

        new SkillDef()
        {
            DefName = "Passing",
            Label = "Passing",
            Triplet = "PAS",
        },

        new SkillDef()
        {
            DefName = "Positioning",
            Label = "Positioning",
            Triplet = "POS",
        },

        new SkillDef()
        {
            DefName = "Shooting",
            Label = "Shooting",
            Triplet = "SHO",
        },

        new SkillDef()
        {
            DefName = "Sprint",
            Label = "Sprint",
            Triplet = "SPR",
        },

        new SkillDef()
        {
            DefName = "Stamina",
            Label = "Stamina",
            Triplet = "STM",
        },

        new SkillDef()
        {
            DefName = "Strength",
            Label = "Strength",
            Triplet = "STR",
        },

        new SkillDef()
        {
            DefName = "Obstacle",
            Label = "Obstacle",
            Triplet = "OBS"
        }
    };
}
