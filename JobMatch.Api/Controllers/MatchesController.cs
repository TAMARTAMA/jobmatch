using JobMatch.Api.Agents;
using JobMatch.Api.Data;
using JobMatch.Api.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMatch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MatchesController(JobMatchDbContext db, ILogger<MatchesController> logger) : ControllerBase
{
    // GET api/Matches?jobPostingId=3
    [HttpGet]
    public async Task<List<MatchResultDto>> GetForJob([FromQuery] int jobPostingId) =>
        await db.MatchResults
            .Where(m => m.JobPostingId == jobPostingId)
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new MatchResultDto(
                m.Id, m.ResumeId, m.Resume.Title, m.Score,
                m.MissingSkills, m.Summary, m.CreatedAt))
            .ToListAsync();

    // POST api/Matches   { "jobPostingId": 3, "resumeId": 1 }
    [HttpPost]
    public async Task<ActionResult<MatchReport>> Run(RunMatchDto dto, [FromServices] MatcherAgent matcher)
    {
        if (!await db.JobPostings.AnyAsync(j => j.Id == dto.JobPostingId))
            return NotFound("Job posting not found");
        if (!await db.Resumes.AnyAsync(r => r.Id == dto.ResumeId))
            return NotFound("Resume not found");

        try
        {
            return await matcher.MatchAsync(dto.JobPostingId, dto.ResumeId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Matching failed for job {JobId} and resume {ResumeId}",
                dto.JobPostingId, dto.ResumeId);
            return Problem(title: "The AI matching failed", detail: ex.Message, statusCode: 502);
        }
    }
}