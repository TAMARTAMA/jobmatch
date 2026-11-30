using JobMatch.Api.Agents;
using JobMatch.Api.AI;
using JobMatch.Api.Data;
using JobMatch.Api.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMatch.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SearchController(
    JobMatchDbContext db,
    SemanticSearch search,
    EmbeddingIndexer indexer,
    ILogger<SearchController> logger) : ControllerBase
{
    // GET api/Search/jobs?q=...&top=5
    [HttpGet("jobs")]
    public async Task<ActionResult<List<SearchHit>>> Jobs([FromQuery] string q, [FromQuery] int top = 5)
    {
        if (string.IsNullOrWhiteSpace(q)) return BadRequest("q is required");
        try
        {
            return await search.SearchJobsAsync(q, Math.Clamp(top, 1, 20));
        }
        catch (Exception ex)
        {
            return AiFailed(ex, "Search failed");
        }
    }

    // GET api/Search/resumes/1/jobs
    [HttpGet("resumes/{resumeId:int}/jobs")]
    public async Task<List<SearchHit>> JobsForResume(int resumeId, [FromQuery] int top = 5) =>
        await search.JobsForResumeAsync(resumeId, Math.Clamp(top, 1, 20));

    // POST api/Search/ask   { "question": "..." }
    [HttpPost("ask")]
    public async Task<ActionResult<AskAnswerDto>> Ask(AskQuestionDto dto, [FromServices] JobsQaAgent qa)
    {
        try
        {
            // Retrieval: שלוש המשרות הכי קרובות לשאלה
            var hits = await search.SearchJobsAsync(dto.Question, 3);
            var ids = hits.Select(h => h.Id).ToList();
            var jobs = (await db.JobPostings.AsNoTracking()
                    .Where(j => ids.Contains(j.Id))
                    .ToListAsync())
                .OrderBy(j => ids.IndexOf(j.Id));

            // Augmentation + Generation: הסוכן עונה רק מתוכן
            var answer = await qa.AnswerAsync(dto.Question, jobs);
            return new AskAnswerDto(answer, hits);
        }
        catch (Exception ex)
        {
            return AiFailed(ex, "Answering failed");
        }
    }

    // POST api/Search/reindex
    [HttpPost("reindex")]
    public async Task<IActionResult> Reindex()
    {
        try
        {
            return Ok(new { indexed = await indexer.IndexAllAsync() });
        }
        catch (Exception ex)
        {
            return AiFailed(ex, "Reindex failed");
        }
    }

    private ObjectResult AiFailed(Exception ex, string title)
    {
        logger.LogError(ex, "{Title}", title);
        return Problem(title: title, detail: ex.Message, statusCode: 502);
    }
}