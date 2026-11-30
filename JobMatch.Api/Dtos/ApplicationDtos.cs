using JobMatch.Api.Agents;

namespace JobMatch.Api.Dtos;

public record StartApplicationDto(int JobPostingId, int ResumeId);

public record DecisionDto(bool Approve, string? EditedResume);

public record ApplicationRunDto(
    int Id, int JobPostingId, string JobTitle, int ResumeId,
    string Status, string CurrentStep,
    int? MatchScore, string? MatchSummary,
    string? ProposedResume, List<ResumeChange> Changes,
    int? TailoredResumeId, InterviewPrep? InterviewPrep,
    string? Error, DateTime CreatedAt);