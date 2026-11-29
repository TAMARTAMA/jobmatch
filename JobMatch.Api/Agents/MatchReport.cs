namespace JobMatch.Api.Agents;

public class MatchReport
{
    public int Score { get; set; }
    public List<string> MatchedSkills { get; set; } = [];
    public List<string> MissingSkills { get; set; } = [];
    public string Summary { get; set; } = "";
}