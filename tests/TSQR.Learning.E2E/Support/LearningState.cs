namespace TSQR.Learning.E2E.Support;

public sealed class LearningState
{
    public int DeckId { get; set; }

    public string DeckName { get; set; } = string.Empty;

    public int CardId { get; set; }

    public string CardCue { get; set; } = string.Empty;
}
