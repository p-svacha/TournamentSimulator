using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TeamData
{
    public int Id { get; set; }
    public string Name { get; set; }
    public List<int> Players { get; set; }
    public int CountryId { get; set; }
    public ColorData Color1 { get; set; }
    public ColorData Color2 { get; set; }
    public int Elo { get; set; }

    // Club
    public bool IsClub { get; set; }
    public string Acronym { get; set; }
    public string LogoName { get; set; }
    public int ClubBaseType { get; set; }
    public string ClubBaseLocation { get; set; }
    public float ClubLocationBias { get; set; }
}
