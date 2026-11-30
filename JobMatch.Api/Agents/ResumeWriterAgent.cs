using JobMatch.Api.Models;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace JobMatch.Api.Agents;

public record ResumeChange(string Section, string Before, string After, string Reason);

public class ResumeProposal
{
    public string ProposedResume { get; set; } = "";
    public List<ResumeChange> Changes { get; set; } = [];
}

public class ResumeWriterAgent(IChatClient chatClient)
{
    private readonly AIAgent agent = chatClient.AsAIAgent(
        name: "resume-writer",
        instructions: """
            You tailor a resume to a specific job posting.

            Hard rules:
            - Never invent experience, skills, employers, dates, degrees or numbers.
              You may only reorder, shorten, rephrase and emphasize what is already in the resume.
            - If the job asks for a skill the resume does not show, do not add it.
              Mention it only in a change's reason, as a gap.
            - Keep the resume in its original language.
            - Use the job's wording for skills the resume really has (for example "ASP.NET Core").

            Answer with ONLY one JSON object. No markdown, no text before or after it:
            {"proposedResume":"the full new resume text","changes":[{"section":"...","before":"...","after":"...","reason":"in Hebrew"}]}
            At most 8 changes. "before" and "after" are short quotes, not whole sections.
            """);

    public async Task<ResumeProposal> ProposeAsync(JobPosting job, string resume, MatchReport match)
    {
        var response = await agent.RunAsync($"""
            Job title: {job.Title}
            Company: {job.Company}

            Job posting:
            {job.Description}

            Skills the resume already shows: {string.Join(", ", match.MatchedSkills)}
            Skills missing from the resume: {string.Join(", ", match.MissingSkills)}

            Resume:
            {resume}
            """);

        return AgentJson.Parse<ResumeProposal>(response.Text);
    }
}