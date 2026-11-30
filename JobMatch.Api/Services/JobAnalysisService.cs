using JobMatch.Api.Agents;
using JobMatch.Api.Data;
using JobMatch.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace JobMatch.Api.Services;

// מנתח משרה ושומר את הכישורים שלה. משמש את ה-controller ואת התהליך.
public class JobAnalysisService(JobMatchDbContext db, JobAnalyzerAgent analyzer)
{
    public async Task<JobAnalysis> AnalyzeAndSaveAsync(JobPosting job)
    {
        var analysis = await analyzer.AnalyzeAsync(job.Title, job.Description);

        // מוחקים את הכישורים מניתוח קודם
        await db.JobPostingSkills.Where(js => js.JobPostingId == job.Id).ExecuteDeleteAsync();

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var allSkills = analysis.RequiredSkills.Select(name => (name, isRequired: true))
            .Concat(analysis.NiceToHaveSkills.Select(name => (name, isRequired: false)));

        foreach (var (name, isRequired) in allSkills)
        {
            var clean = name.Trim();
            if (clean.Length is 0 or > 100 || !seen.Add(clean)) continue;

            var skill = await db.Skills.FirstOrDefaultAsync(s => s.Name == clean)
                ?? new Skill { Name = clean };

            db.JobPostingSkills.Add(new JobPostingSkill
            {
                JobPostingId = job.Id,
                Skill = skill,
                IsRequired = isRequired
            });
        }

        await db.SaveChangesAsync();
        return analysis;
    }
}