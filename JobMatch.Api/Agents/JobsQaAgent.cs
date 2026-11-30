using JobMatch.Api.Models;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace JobMatch.Api.Agents;

// RAG: עונה על שאלה רק מתוך המשרות שהחיפוש מצא
public class JobsQaAgent(IChatClient chatClient)
{
    private readonly AIAgent agent = chatClient.AsAIAgent(
        name: "jobs-qa",
        instructions: """
            You answer questions about saved job postings, in Hebrew.
            Use ONLY the job postings in the message. Each posting starts with [#id].
            After every fact, cite its posting like this: [#12].
            If the postings do not contain the answer, say so in Hebrew. Never guess.
            Never invent requirements, salaries, locations or benefits.
            """);

    public async Task<string> AnswerAsync(string question, IEnumerable<JobPosting> jobs)
    {
        var context = string.Join("\n\n", jobs.Select(j =>
            $"[#{j.Id}] {j.Title} | {j.Company} | {j.Location}\n{Shorten(j.Description)}"));

        var response = await agent.RunAsync($"""
            Job postings:
            {context}

            Question: {question}
            """);

        return response.Text;
    }

    private static string Shorten(string text) => text.Length > 3000 ? text[..3000] : text;
}