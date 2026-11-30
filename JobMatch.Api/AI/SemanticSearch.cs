using JobMatch.Api.Data;
using JobMatch.Api.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace JobMatch.Api.AI;

public class SemanticSearch(
    JobMatchDbContext db,
    IEmbeddingGenerator<string, Embedding<float>> generator,
    IConfiguration config)
{
    public async Task<List<SearchHit>> SearchJobsAsync(string query, int top)
    {
        var queryVector = await generator.GenerateVectorAsync(query);
        return await RankJobsAsync(queryVector.ToArray(), top);
    }

    public async Task<List<SearchHit>> JobsForResumeAsync(int resumeId, int top)
    {
        var resumeRow = await db.DocumentEmbeddings.AsNoTracking()
            .FirstOrDefaultAsync(d => d.SourceType == EmbeddingIndexer.ResumeSource && d.SourceId == resumeId);

        return resumeRow is null ? [] : await RankJobsAsync(VectorMath.ToFloats(resumeRow.Vector), top);
    }

    // משווים את הווקטור לכל המשרות, ומחזירים את הקרובות ביותר
    private async Task<List<SearchHit>> RankJobsAsync(float[] target, int top)
    {
        var model = config["AI:EmbeddingModel"];
        var rows = await db.DocumentEmbeddings.AsNoTracking()
            .Where(d => d.SourceType == EmbeddingIndexer.JobSource && d.Model == model)
            .ToListAsync();

        var best = rows
            .Select(r => new { r.SourceId, Score = VectorMath.CosineSimilarity(target, VectorMath.ToFloats(r.Vector)) })
            .OrderByDescending(x => x.Score)
            .Take(top)
            .ToList();

        var ids = best.Select(b => b.SourceId).ToList();
        var jobs = await db.JobPostings.AsNoTracking()
            .Where(j => ids.Contains(j.Id))
            .ToDictionaryAsync(j => j.Id);

        return best
            .Where(b => jobs.ContainsKey(b.SourceId))
            .Select(b => new SearchHit(b.SourceId, jobs[b.SourceId].Title, jobs[b.SourceId].Company, b.Score))
            .ToList();
    }
}