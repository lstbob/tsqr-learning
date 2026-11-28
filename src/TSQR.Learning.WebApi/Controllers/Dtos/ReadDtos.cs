namespace TSQR.Learning.WebApi.Controllers.Dtos;

public record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize);

public record DeckListItem(int Id, string Name, int CardCount, int DueCount, DateTime CreatedAt);

public record CardListItem(
    int Id,
    string Cue,
    string ExpectedAnswer,
    int Box,
    DateTime DueAt,
    int ReviewCount,
    int LapseCount);

public record PracticeCard(int CardId, int DeckId, string DeckName, string Cue, int Box);

public record RevealResponse(string ExpectedAnswer);

public record CalibrationRow(int Confidence, string ConfidenceName, int Reviews, int Correct);

public record LearningStats(
    int TotalDecks,
    int TotalCards,
    int DueNow,
    int TotalReviews,
    List<CalibrationRow> Calibration);
