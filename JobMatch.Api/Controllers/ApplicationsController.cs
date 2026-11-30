using System.Text.Json;
using JobMatch.Api.Agents;
using JobMatch.Api.Data;
using JobMatch.Api.Dtos;
using JobMatch.Api.Models;
using JobMatch.Api.Workflow;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMatch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApplicationsController(JobMatchDbContext db, ApplicationWorkflow workflow) : ControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // POST api/Applications   { "jobPostingId": 3, "resumeId": 1 }
    [HttpPost]
    public async Task<ActionResult<ApplicationRunDto>> Start(StartApplicationDto dto)
    {
        if (!await db.JobPostings.AnyAsync(j => j.Id == dto.JobPostingId))
            return NotFound("Job posting not found");
        if (!await db.Resumes.AnyAsync(r => r.Id == dto.ResumeId))
            return NotFound("Resume not found");

        var run = await workflow.StartAsync(dto.JobPostingId, dto.ResumeId);
        return await LoadDtoAsync(run.Id);
    }

    // GET api/Applications/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApplicationRunDto>> GetById(int id)
    {
        if (!await db.ApplicationRuns.AnyAsync(r => r.Id == id)) return NotFound();
        return await LoadDtoAsync(id);
    }

    // GET api/Applications?jobPostingId=3
    [HttpGet]
    public async Task<List<ApplicationRunDto>> GetForJob([FromQuery] int jobPostingId)
    {
        var runs = await db.ApplicationRuns.AsNoTracking()
            .Include(r => r.JobPosting)
            .Where(r => r.JobPostingId == jobPostingId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
        return runs.Select(ToDto).ToList();
    }

    // POST api/Applications/5/decision   { "approve": true, "editedResume": "..." }
    [HttpPost("{id:int}/decision")]
    public async Task<ActionResult<ApplicationRunDto>> Decide(int id, DecisionDto dto)
    {
        if (!await db.ApplicationRuns.AnyAsync(r => r.Id == id)) return NotFound();

        try
        {
            await workflow.DecideAsync(id, dto.Approve, dto.EditedResume);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);   // 409: כבר הוחלט על התהליך הזה
        }

        return await LoadDtoAsync(id);
    }

    // קוראים מהמסד מחדש, כדי להחזיר בדיוק מה שנשמר
    private async Task<ApplicationRunDto> LoadDtoAsync(int id) =>
        ToDto(await db.ApplicationRuns.AsNoTracking()
            .Include(r => r.JobPosting)
            .FirstAsync(r => r.Id == id));

    private static ApplicationRunDto ToDto(ApplicationRun r) => new(
        r.Id, r.JobPostingId, r.JobPosting.Title, r.ResumeId,
        r.Status.ToString(), r.CurrentStep, r.MatchScore, r.MatchSummary,
        r.ProposedResume, ReadChanges(r.ChangesJson), r.TailoredResumeId,
        r.InterviewPrepJson is null ? null : JsonSerializer.Deserialize<InterviewPrep>(r.InterviewPrepJson, Json),
        r.Error, r.CreatedAt);

    private static List<ResumeChange> ReadChanges(string? json) =>
        json is null ? [] : JsonSerializer.Deserialize<List<ResumeChange>>(json, Json) ?? [];
}