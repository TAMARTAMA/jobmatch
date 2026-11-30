using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace JobMatch.Api.Agents;

public class MatcherAgent
{
    private readonly AIAgent agent;

    public MatcherAgent(IChatClient chatClient, MatchTools tools)
    {
        agent = chatClient.AsAIAgent(
            name: "resume-matcher",
            instructions: """
                You compare a resume to a job posting for a software developer in Israel.

                Steps:
                1. Call GetJobPosting and GetResume. Never guess their content.
                2. For each required skill, decide if the resume shows it. Count a skill only if
                   the resume mentions it or a clear equivalent ("ASP.NET Core" counts as ".NET").
                3. Score from 0 to 100: mostly by required skills, less by nice-to-have skills
                   and years of experience.
                4. Call SaveMatchResult exactly once.
                5. After saving, answer with ONLY one JSON object. No markdown, no text before or after it:
                   {"score":70,"matchedSkills":["C#"],"missingSkills":["Angular"],"summary":"..."}
                   Skill names in English. Summary in Hebrew, two or three short sentences,
                   ending with the one skill worth learning first.
                """,
            tools:
            [
                AIFunctionFactory.Create(tools.GetJobPosting),
                AIFunctionFactory.Create(tools.GetResume),
                AIFunctionFactory.Create(tools.SaveMatchResult),
            ]);
    }

    public async Task<MatchReport> MatchAsync(int jobPostingId, int resumeId)
    {
        var response = await agent.RunAsync(
            $"Match job posting {jobPostingId} with resume {resumeId}.");

        return AgentJson.Parse<MatchReport>(response.Text);
    }
}