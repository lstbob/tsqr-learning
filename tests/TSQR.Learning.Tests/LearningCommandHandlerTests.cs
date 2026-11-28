using TSQR.Common.DomainKernel;
using TSQR.Common.Errors;
using TSQR.Learning.Application.Cards;
using TSQR.Learning.Application.Decks;
using TSQR.Learning.Domain;
using TSQR.Learning.Domain.Aggregates.CardAggregate;
using TSQR.Learning.Domain.Aggregates.DeckAggregate;

namespace TSQR.Learning.Tests;

public class LearningCommandHandlerTests
{
    private static readonly DateTime Now = new(2027, 3, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly Guid Stranger = Guid.NewGuid();

    [Fact]
    public async Task CreateDeck_PersistsDeckAndSavesOnce()
    {
        var uow = new FakeUnitOfWork();
        var decks = new FakeRepository<Deck, DeckId>(uow);
        var handler = new CreateDeckCommandHandler(decks, new RecordingDomainEventDispatcher(), new FixedTimeProvider(Now));

        var result = await handler.ExecuteAsync(new CreateDeckCommand(Owner, 4, "Spanish"));

        Assert.True(result.IsSuccess);
        var created = Assert.Single(decks.Items);
        Assert.Equal("Spanish", created.Name);
        Assert.Equal(Now, created.CreatedAt);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task CreateDeck_BlankName_ReturnsValidationErrorWithoutSaving()
    {
        var uow = new FakeUnitOfWork();
        var decks = new FakeRepository<Deck, DeckId>(uow);
        var handler = new CreateDeckCommandHandler(decks, new RecordingDomainEventDispatcher(), new FixedTimeProvider(Now));

        var result = await handler.ExecuteAsync(new CreateDeckCommand(Owner, 4, " "));

        Assert.IsType<ValidationError>(result.Error);
        Assert.Empty(decks.Items);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task CreateCard_OwnDeck_PersistsCardAndSavesOnce()
    {
        var uow = new FakeUnitOfWork();
        var decks = new FakeRepository<Deck, DeckId>(uow);
        decks.Items.Add(Deck.Rehydrate(new DeckId(3), 4, Owner, "Spanish", Now, 1));
        var cards = new FakeRepository<Card, CardId>(uow);
        var handler = new CreateCardCommandHandler(decks, cards, new RecordingDomainEventDispatcher(), new FixedTimeProvider(Now));

        var result = await handler.ExecuteAsync(new CreateCardCommand(Owner, 4, 3, "Hola", "Hello"));

        Assert.True(result.IsSuccess);
        var created = Assert.Single(cards.Items);
        Assert.Equal(3, created.DeckId.Value);
        Assert.Equal(Now, created.DueAt);
        Assert.Equal(1, uow.SaveCount);
    }

    [Fact]
    public async Task CreateCard_OtherOwnersDeck_ReturnsNotFoundWithoutSaving()
    {
        var uow = new FakeUnitOfWork();
        var decks = new FakeRepository<Deck, DeckId>(uow);
        decks.Items.Add(Deck.Rehydrate(new DeckId(3), 4, Stranger, "Spanish", Now, 1));
        var cards = new FakeRepository<Card, CardId>(uow);
        var handler = new CreateCardCommandHandler(decks, cards, new RecordingDomainEventDispatcher(), new FixedTimeProvider(Now));

        var result = await handler.ExecuteAsync(new CreateCardCommand(Owner, 4, 3, "Hola", "Hello"));

        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("DeckNotFound", error.Code);
        Assert.Empty(cards.Items);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task CreateCard_MissingDeck_ReturnsNotFound()
    {
        var uow = new FakeUnitOfWork();
        var handler = new CreateCardCommandHandler(
            new FakeRepository<Deck, DeckId>(uow),
            new FakeRepository<Card, CardId>(uow),
            new RecordingDomainEventDispatcher(),
            new FixedTimeProvider(Now));

        var result = await handler.ExecuteAsync(new CreateCardCommand(Owner, 4, 99, "Hola", "Hello"));

        Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task RecordReview_OtherOwnersCard_ReturnsNotFoundWithoutSaving()
    {
        var uow = new FakeUnitOfWork();
        var cards = new FakeRepository<Card, CardId>(uow);
        cards.Items.Add(DueCard(Stranger));
        var handler = new RecordReviewCommandHandler(cards, new RecordingDomainEventDispatcher(), new FixedTimeProvider(Now));

        var result = await handler.ExecuteAsync(new RecordReviewCommand(Owner, 4, 1, "Hello", 3, true));

        var error = Assert.IsType<NotFoundError>(result.Error);
        Assert.Equal("CardNotFound", error.Code);
        Assert.Empty(cards.Updated);
        Assert.Equal(0, uow.SaveCount);
    }

    [Fact]
    public async Task RecordReview_Success_UpdatesSavesOnceAndReturnsOutcome()
    {
        var uow = new FakeUnitOfWork();
        var cards = new FakeRepository<Card, CardId>(uow);
        cards.Items.Add(DueCard(Owner));
        var dispatcher = new RecordingDomainEventDispatcher();
        var handler = new RecordReviewCommandHandler(cards, dispatcher, new FixedTimeProvider(Now));

        var result = await handler.ExecuteAsync(new RecordReviewCommand(Owner, 4, 1, "Hello", 3, true));

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Box);
        Assert.Equal(Now.AddDays(2), result.Value.DueAt);
        Assert.Single(cards.Updated);
        Assert.Equal(1, uow.SaveCount);
        Assert.IsType<CardReviewedDomainEvent>(Assert.Single(dispatcher.PostCommitDispatched));
    }

    [Fact]
    public async Task RecordReview_BlankAnswer_ReturnsValidationErrorWithoutSaving()
    {
        var uow = new FakeUnitOfWork();
        var cards = new FakeRepository<Card, CardId>(uow);
        cards.Items.Add(DueCard(Owner));
        var handler = new RecordReviewCommandHandler(cards, new RecordingDomainEventDispatcher(), new FixedTimeProvider(Now));

        var result = await handler.ExecuteAsync(new RecordReviewCommand(Owner, 4, 1, " ", 3, true));

        Assert.IsType<ValidationError>(result.Error);
        Assert.Empty(cards.Updated);
        Assert.Equal(0, uow.SaveCount);
    }

    private static Card DueCard(Guid owner) =>
        Card.Rehydrate(new CardId(1), new DeckId(3), 4, owner, "Hola", "Hello", 1, Now, 0, 0, null, Now, 1);

    private sealed class FakeRepository<TAggregateRoot, TId>(FakeUnitOfWork uow)
        : IRepository<TAggregateRoot, TId>
        where TAggregateRoot : Entity<TId>, IAggregateRoot
        where TId : notnull, ValueObject
    {
        public List<TAggregateRoot> Items { get; } = [];
        public List<TAggregateRoot> Updated { get; } = [];
        public IUnitOfWork UnitOfWork { get; } = uow;

        public Task<TAggregateRoot?> GetByIdAsync(
            TId id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.FirstOrDefault(item => item.Id.Equals(id)));

        public Task AddAsync(
            TAggregateRoot entity, CancellationToken cancellationToken = default)
        {
            Items.Add(entity);
            return Task.CompletedTask;
        }

        public void Update(TAggregateRoot entity) => Updated.Add(entity);

        public void Delete(TAggregateRoot entity) => Items.Remove(entity);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.CompletedTask;
        }
    }
}
