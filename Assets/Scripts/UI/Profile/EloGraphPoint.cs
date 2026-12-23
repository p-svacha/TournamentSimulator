/// <summary>
/// A single point in an elo graph.
/// </summary>
public class EloGraphPoint
{
    public int Elo { get; private set; }
    public int Season { get; private set; }
    /// <summary>
    /// Describes the point when hovering it, like the match that was played with this elo.
    /// </summary>
    public string Label { get; private set; }

    public EloGraphPoint(int elo, int season, string label)
    {
        Elo = elo;
        Season = season;
        Label = label;
    }
}
