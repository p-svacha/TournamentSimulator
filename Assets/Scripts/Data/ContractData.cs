using System;

[Serializable]
public class ContractData
{
    public int PlayerId { get; set; }
    public int ClubId { get; set; }
    public int StartSeason { get; set; }
    public int EndSeason { get; set; }
}
