using Microsoft.Extensions.DependencyInjection;
using TSQR.Learning.Application.Cards;
using TSQR.Learning.Application.Decks;

namespace TSQR.Learning.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationFeatures(this IServiceCollection services)
    {
        services.AddScoped<IInteractor<CreateDeckCommand, Result<DeckId>>, CreateDeckCommandHandler>();
        services.AddScoped<IInteractor<CreateCardCommand, Result<CardId>>, CreateCardCommandHandler>();
        services.AddScoped<IInteractor<RecordReviewCommand, Result<ReviewOutcome>>, RecordReviewCommandHandler>();
        return services;
    }
}
