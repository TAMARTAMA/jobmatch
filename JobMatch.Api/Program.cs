using Microsoft.EntityFrameworkCore;
using JobMatch.Api.Data;
using JobMatch.Api.AI;
using JobMatch.Api.Agents;
using Microsoft.Extensions.AI;
using JobMatch.Api.Services;
using JobMatch.Api.Workflow;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<JobMatchDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("JobMatch")
    )
);
builder.Services.AddCors(options =>
    options.AddPolicy("Angular", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()));

builder.Services.AddSingleton<IChatClient>(sp => ChatClientFactory.Create(sp.GetRequiredService<IConfiguration>()));
builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(sp =>
    ChatClientFactory.CreateEmbeddingGenerator(sp.GetRequiredService<IConfiguration>()));

builder.Services.AddSingleton<JobAnalyzerAgent>();
builder.Services.AddScoped<MatchTools>();
builder.Services.AddScoped<MatcherAgent>();
builder.Services.AddScoped<EmbeddingIndexer>();
builder.Services.AddScoped<SemanticSearch>();
builder.Services.AddSingleton<JobsQaAgent>();
builder.Services.AddScoped<JobAnalysisService>();
builder.Services.AddSingleton<ResumeWriterAgent>();
builder.Services.AddSingleton<InterviewPrepAgent>();
builder.Services.AddScoped<ApplicationWorkflow>();

var app = builder.Build();

app.Logger.LogInformation("AI provider {Provider}, model {Model}, embeddings {EmbeddingModel}",
    app.Configuration["AI:Provider"], app.Configuration["AI:Model"], app.Configuration["AI:EmbeddingModel"]);
app.UseCors("Angular");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
