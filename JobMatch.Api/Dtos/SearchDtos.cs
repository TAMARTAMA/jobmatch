using System.ComponentModel.DataAnnotations;

namespace JobMatch.Api.Dtos;

public record SearchHit(int Id, string Title, string? Company, float Score);

public record AskQuestionDto([Required, MaxLength(500)] string Question);

public record AskAnswerDto(string Answer, List<SearchHit> Sources);