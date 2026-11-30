using JobMatch.Api.Models;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace JobMatch.Api.Agents;

public record InterviewQuestion(string Question, string Why, string Tip);

public class InterviewPrep
{
    public List<InterviewQuestion> Questions { get; set; } = [];
    public List<string> FocusTopics { get; set; } = [];
}

public class InterviewPrepAgent(IChatClient chatClient)
{
    private readonly AIAgent agent = chatClient.AsAIAgent(
        name: "interview-coach",
        instructions: """
            You prepare a candidate for a job interview for a software developer role in Israel.
            Based on the job posting, the candidate's resume and the missing skills:
            - Write 8 likely interview questions: technical questions on the job's main skills,
              questions about projects in the resume, and questions about the missing skills.
            - For each question: why the interviewer asks it, and a short tip for answering
              using only facts from the resume.
            - focusTopics: 3 to 5 topics to review before the interview, most important first.
            Everything in Hebrew, except technology names.

            Answer with ONLY one JSON object. No markdown, no text before or after it:
            {"questions":[{"question":"...","why":"...","tip":"..."}],"focusTopics":["..."]}
            """);

    public async Task<InterviewPrep> PrepareAsync(JobPosting job, string resume, IEnumerable<string> missingSkills)
    {
        var response = await agent.RunAsync($"""
            Job title: {job.Title}

            Job posting:
            {job.Description}

            Missing skills: {string.Join(", ", missingSkills)}

            Resume:
            {resume}
            """);

        return AgentJson.Parse<InterviewPrep>(response.Text);
    }
}