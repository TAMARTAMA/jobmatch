using System.Security.Cryptography;
using System.Text;
using JobMatch.Api.Data;
using JobMatch.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace JobMatch.Api.AI;

// מחשב embedding לכל משרה ולכל קורות חיים, ושומר אותו
public class EmbeddingIndexer(
    JobMatchDbContext db,
    IEmbeddingGenerator<string, Embedding<float>> generator,
    IConfiguration config,
    ILogger<EmbeddingIndexer> logger)
{
    public const string JobSource = "Job";
    public const string ResumeSource = "Resume";
    private const int MaxChars = 8000;

    private string ModelName => config["AI:EmbeddingModel"] ?? "";

    public static string JobText(JobPosting job) =>
        $"{job.Title}\n{job.Company}\n{job.Location}\n{job.Description}";

    public static string ResumeText(Resume resume) =>
        $"{resume.Title}\n{resume.Content}";

    // מחזיר true אם חושב embedding חדש, ו-false אם הטקסט לא השתנה
    public async Task<bool> IndexAsync(string sourceType, int sourceId, string text)
    {
        if (text.Length > MaxChars) text = text[..MaxChars];
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

        var row = await db.DocumentEmbeddings
            .FirstOrDefaultAsync(d => d.SourceType == sourceType && d.SourceId == sourceId);

        if (row is not null && row.ContentHash == hash && row.Model == ModelName)
            return false;

        var vector = await generator.GenerateVectorAsync(text);

        if (row is null)
        {
            row = new DocumentEmbedding { SourceType = sourceType, SourceId = sourceId };
            db.DocumentEmbeddings.Add(row);
        }

        row.Model = ModelName;
        row.ContentHash = hash;
        row.Vector = VectorMath.ToBytes(vector.ToArray());
        row.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        logger.LogInformation("Indexed {Type} {Id} ({Dimensions} numbers)", sourceType, sourceId, vector.Length);
        return true;
    }

    public async Task<int> IndexAllAsync()
    {
        var count = 0;
        foreach (var job in await db.JobPostings.AsNoTracking().ToListAsync())
            if (await IndexAsync(JobSource, job.Id, JobText(job))) count++;

        foreach (var resume in await db.Resumes.AsNoTracking().ToListAsync())
            if (await IndexAsync(ResumeSource, resume.Id, ResumeText(resume))) count++;

        return count;
    }

    // לשימוש בשמירה: אם ה-embedding נכשל, השמירה עצמה לא נכשלת
    public Task TryIndexJobAsync(JobPosting job) => TryIndexAsync(JobSource, job.Id, JobText(job));

    public Task TryIndexResumeAsync(Resume resume) => TryIndexAsync(ResumeSource, resume.Id, ResumeText(resume));

    public Task RemoveAsync(string sourceType, int sourceId) =>
        db.DocumentEmbeddings
            .Where(d => d.SourceType == sourceType && d.SourceId == sourceId)
            .ExecuteDeleteAsync();

    private async Task TryIndexAsync(string sourceType, int sourceId, string text)
    {
        try
        {
            await IndexAsync(sourceType, sourceId, text);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not index {Type} {Id}. Run POST api/Search/reindex later.", sourceType, sourceId);
        }
    }
}