namespace TSQR.Learning.WebApi.Controllers.Dtos;

public record CreateDeckRequest(string Name);

public record CreateCardRequest(int DeckId, string Cue, string ExpectedAnswer);

public record RevealRequest(string GivenAnswer);

public record RecordReviewRequest(string GivenAnswer, int Confidence, bool WasCorrect);
