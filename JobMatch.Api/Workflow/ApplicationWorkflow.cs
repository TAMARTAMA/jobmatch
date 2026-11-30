using System.Text.Json;
using JobMatch.Api.Agents;
using JobMatch.Api.AI;
using JobMatch.Api.Data;
using JobMatch.Api.Models;
using JobMatch.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace JobMatch.Api.Workflow;

// ה-orchestrator: מפעיל את הסוכנים לפי הסדר, שומר את המצב אחרי כל צעד,
// ועוצר לפני שינוי קורות החיים עד שתחליטי.
public class ApplicationWorkflow(
    JobMatchDbContext db,
    JobAnalysisService jobAnalysis,
    MatcherAgent matcher,
    ResumeWriterAgent writer,
    InterviewPrepAgent interviewCoach,
    EmbeddingIndexer indexer,
    ILogger<ApplicationWorkflow> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // צעדים 1 עד 3, ואז עצירה לאישור
    public async Task<ApplicationRun> StartAsync(int jobPostingId, int resumeId)
    {
        var job = await db.JobPostings.Include(j => j.Skills).FirstAsync(j => j.Id == jobPostingId);
        var resume = await db.Resumes.FirstAsync(r => r.Id == resumeId);

        var run = new ApplicationRun { JobPostingId = job.Id, ResumeId = resume.Id };
        db.ApplicationRuns.Add(run);
        await db.SaveChangesAsync();

        try
        {
            if (job.Skills.Count == 0)
            {
                await SetStepAsync(run, "analyze");
                await jobAnalysis.AnalyzeAndSaveAsync(job);
            }

            await SetStepAsync(run, "match");
            var match = await matcher.MatchAsync(job.Id, resume.Id);
            run.MatchScore = match.Score;
            run.MatchSummary = match.Summary;
            run.MissingSkills = string.Join(", ", match.MissingSkills);

            await SetStepAsync(run, "write");
            var proposal = await writer.ProposeAsync(job, resume.Content, match);
            run.ProposedResume = proposal.ProposedResume;
            run.ChangesJson = JsonSerializer.Serialize(proposal.Changes, Json);

            // עוצרים כאן. ממשיכים רק ב-DecideAsync
            run.Status = RunStatus.WaitingForApproval;
            await SetStepAsync(run, "approval");
        }
        catch (Exception ex)
        {
            await FailAsync(run, ex);
        }

        return run;
    }

    // צעדים 4 ו-5, אחרי ההחלטה שלך
    public async Task<ApplicationRun> DecideAsync(int runId, bool approve, string? editedResume)
    {
        var run = await db.ApplicationRuns
            .Include(r => r.JobPosting)
            .Include(r => r.Resume)
            .FirstAsync(r => r.Id == runId);

        if (run.Status != RunStatus.WaitingForApproval)
            throw new InvalidOperationException($"This run is {run.Status}, not waiting for approval.");

        if (!approve)
        {
            run.Status = RunStatus.Rejected;
            await SetStepAsync(run, "done");
            return run;
        }

        try
        {
            // קורות חיים חדשים. המקור לא משתנה.
            var content = string.IsNullOrWhiteSpace(editedResume) ? run.ProposedResume ?? "" : editedResume;
            var title = $"{run.Resume.Title} – {run.JobPosting.Title}";
            var tailored = new Resume { Title = title.Length > 200 ? title[..200] : title, Content = content };
            db.Resumes.Add(tailored);
            await db.SaveChangesAsync();

            run.TailoredResumeId = tailored.Id;
            run.Status = RunStatus.Approved;
            await SetStepAsync(run, "interview");
            await indexer.TryIndexResumeAsync(tailored);

            var missing = (run.MissingSkills ?? "")
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var prep = await interviewCoach.PrepareAsync(run.JobPosting, content, missing);
            run.InterviewPrepJson = JsonSerializer.Serialize(prep, Json);
            run.Status = RunStatus.Completed;
            await SetStepAsync(run, "done");
        }
        catch (Exception ex)
        {
            await FailAsync(run, ex);
        }

        return run;
    }

    private async Task SetStepAsync(ApplicationRun run, string step)
    {
        run.CurrentStep = step;
        run.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        logger.LogInformation("Application {RunId}: step {Step}, status {Status}", run.Id, step, run.Status);
    }

    // כותבים את הכישלון ישירות למסד, גם אם ב-DbContext נשארו שינויים שנכשלו
    private async Task FailAsync(ApplicationRun run, Exception ex)
    {
        logger.LogError(ex, "Application {RunId} failed at step {Step}", run.Id, run.CurrentStep);
        run.Status = RunStatus.Failed;
        run.Error = ex.Message;

        await db.ApplicationRuns
            .Where(r => r.Id == run.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, RunStatus.Failed)
                .SetProperty(r => r.Error, ex.Message)
                .SetProperty(r => r.UpdatedAt, DateTime.UtcNow));
    }
}