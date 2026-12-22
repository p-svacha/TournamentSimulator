using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class TournamentGroupData
{
    public string Name { get; set; }
    public int Size { get; set; }
    public int PointsForWin { get; set; }
    public int PointsForDraw { get; set; }
    public int PointsForLoss { get; set; }
    public List<int> Participants { get; set; }
    public List<int> TargetMatchIndices { get; set; }
    public int? NumAdvancements { get; set; } // Null in old saves: same as the number of target matches
}
