namespace JobMatch.Api.Models;

public enum RunStatus { Running, WaitingForApproval, Approved, Rejected, Completed, Failed }

public class ApplicationRun
{
    public int Id { get; set; }
    public int JobPostingId { get; set; }
    public JobPosting JobPosting { get; set; } = null!;
    public int ResumeId { get; set; }
    public Resume Resume { get; set; } = null!;

    public RunStatus Status { get; set; } = RunStatus.Running;
    public string CurrentStep { get; set; } = "analyze";

    public int? MatchScore { get; set; }
    public string? MatchSummary { get; set; }
    public string? MissingSkills { get; set; }
    public string? ProposedResume { get; set; }
    public string? ChangesJson { get; set; }        // השינויים שהכותב הציע, כ-JSON
    public int? TailoredResumeId { get; set; }      // קורות החיים שנוצרו אחרי האישור
    public string? InterviewPrepJson { get; set; }
    public string? Error { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}