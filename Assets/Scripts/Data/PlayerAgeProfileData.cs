using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PlayerAgeProfileData
{
    public List<int> PhaseEndAges { get; set; }
    public List<float> PhaseBiases { get; set; }
    public int RetirementAge { get; set; }
}
