namespace JobMatch.Api.Dtos;

public record RunMatchDto(int JobPostingId, int ResumeId);

public record MatchResultDto(
    int Id, int ResumeId, string ResumeTitle, decimal Score,
    string? MissingSkills, string? Summary, DateTime CreatedAt);