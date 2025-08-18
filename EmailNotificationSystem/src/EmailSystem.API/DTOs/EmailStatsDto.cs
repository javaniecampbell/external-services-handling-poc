// (Add to existing DTOs file)
public class EmailStatsDto
{
    public int TotalEmails { get; set; }
    public int Completed { get; set; }
    public int Failed { get; set; }
    public int Processing { get; set; }
    public double SuccessRate { get; set; }
}
