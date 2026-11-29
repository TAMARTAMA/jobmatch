using System.ComponentModel;
using JobMatch.Api.Data;
using JobMatch.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace JobMatch.Api.Agents;

// כל מתודה ציבורית כאן תהפוך לכלי שהסוכן יכול לקרוא לו.
// המודל רואה רק את השם, את התיאורים ואת סוגי הפרמטרים.
public class MatchTools(JobMatchDbContext db, ILogger<MatchTools> logger)
{
    [Description("Gets a job posting: title, description and the skills found by the job analyzer.")]
    public async Task<string> GetJobPosting([Description("The job posting id")] int jobPostingId)
    {
        logger.LogInformation("Tool called: GetJobPosting({Id})", jobPostingId);

        var job = await db.JobPostings
            .Include(j => j.Skills).ThenInclude(js => js.Skill)
            .FirstOrDefaultAsync(j => j.Id == jobPostingId);
        if (job is null) return "Error: job posting not found.";

        var required = job.Skills.Where(s => s.IsRequired).Select(s => s.Skill.Name);
        var nice = job.Skills.Where(s => !s.IsRequired).Select(s => s.Skill.Name);

        return $"""
            Title: {job.Title}
            Required skills: {string.Join(", ", required)}
            Nice to have: {string.Join(", ", nice)}
            Description:
            {job.Description}
            """;
    }

    [Description("Gets a resume: its title and full text.")]
    public async Task<string> GetResume([Description("The resume id")] int resumeId)
    {
        logger.LogInformation("Tool called: GetResume({Id})", resumeId);

        var resume = await db.Resumes.FindAsync(resumeId);
        if (resume is null) return "Error: resume not found.";

        return $"""
            Title: {resume.Title}
            Content:
            {resume.Content}
            """;
    }

    [Description("Saves the final match result. Call it exactly once, after you decided the score.")]
    public async Task<string> SaveMatchResult(
        [Description("The job posting id")] int jobPostingId,
        [Description("The resume id")] int resumeId,
        [Description("Match score from 0 to 100")] int score,
        [Description("Missing skills, comma separated")] string missingSkills,
        [Description("Two or three short sentences in Hebrew")] string summary)
    {
        logger.LogInformation("Tool called: SaveMatchResult({JobId}, {ResumeId}, {Score})",
            jobPostingId, resumeId, score);

        // לא סומכים על המודל: בודקים שהמספרים קיימים
        if (!await db.JobPostings.AnyAsync(j => j.Id == jobPostingId) ||
            !await db.Resumes.AnyAsync(r => r.Id == resumeId))
            return "Error: unknown job posting or resume id.";

        db.MatchResults.Add(new MatchResult
        {
            JobPostingId = jobPostingId,
            ResumeId = resumeId,
            Score = Math.Clamp(score, 0, 100),
            MissingSkills = missingSkills,
            Summary = summary
        });
        await db.SaveChangesAsync();
        return "Saved.";
    }
}