using JobMatch.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace JobMatch.Api.Data;

public class JobMatchDbContext(DbContextOptions<JobMatchDbContext> options) : DbContext(options)
{
    public DbSet<JobPosting> JobPostings => Set<JobPosting>();
    public DbSet<Resume> Resumes => Set<Resume>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<JobPostingSkill> JobPostingSkills => Set<JobPostingSkill>();
    public DbSet<MatchResult> MatchResults => Set<MatchResult>();
    public DbSet<DocumentEmbedding> DocumentEmbeddings => Set<DocumentEmbedding>();
    public DbSet<ApplicationRun> ApplicationRuns => Set<ApplicationRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<JobPosting>(e =>
        {
            e.Property(j => j.Title).HasMaxLength(200);
            e.Property(j => j.Company).HasMaxLength(200);
            e.Property(j => j.Location).HasMaxLength(100);
            e.Property(j => j.Url).HasMaxLength(500);
            e.Property(j => j.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(j => j.Status);
        });

        modelBuilder.Entity<Resume>(e => e.Property(r => r.Title).HasMaxLength(200));

        modelBuilder.Entity<Skill>(e =>
        {
            e.Property(s => s.Name).HasMaxLength(100);
            e.HasIndex(s => s.Name).IsUnique();
        });

        modelBuilder.Entity<JobPostingSkill>(e =>
            e.HasKey(js => new { js.JobPostingId, js.SkillId }));

        modelBuilder.Entity<MatchResult>(e =>
            e.Property(m => m.Score).HasPrecision(5, 2));
            
        modelBuilder.Entity<DocumentEmbedding>(e =>
        {
            e.Property(d => d.SourceType).HasMaxLength(20);
            e.Property(d => d.Model).HasMaxLength(100);
            e.Property(d => d.ContentHash).HasMaxLength(64);
            e.HasIndex(d => new { d.SourceType, d.SourceId }).IsUnique();
        });

        modelBuilder.Entity<ApplicationRun>(e =>
        {
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(a => a.CurrentStep).HasMaxLength(30);
            e.HasIndex(a => a.JobPostingId);
        });
    }
}