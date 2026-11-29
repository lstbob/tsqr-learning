using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TSQR.Common.Events;
using TSQR.Common.WebApi;
using TSQR.Learning.Application;
using TSQR.Learning.Infrastructure.Dapper;
using TSQR.Learning.Infrastructure.Dapper.Repositories;
using TSQR.Learning.WebApi;
using TSQR.Learning.WebApi.Controllers.Dtos;
using TSQR.Learning.WebApi.Queries;

var builder = WebApplication.CreateBuilder(args);

builder.AddTsqrApiDefaults(options =>
{
    options.ServiceName = "tsqr-learning";
    options.ConfigureAuthorization = authorization =>
    {
        // A token without a valid community_id and sub never reaches a controller.
        var learnerPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context =>
            {
                var community = context.User.FindFirst("community_id")?.Value
                    ?? context.User.FindFirst("communityId")?.Value;
                var sub = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                    ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                return int.TryParse(community, out var communityId) && communityId > 0
                    && Guid.TryParse(sub, out _);
            })
            .Build();

        authorization.DefaultPolicy = learnerPolicy;
        authorization.FallbackPolicy = learnerPolicy;
    };
});

builder.Services.RemoveAll<IExceptionHandler>();
builder.Services.AddExceptionHandler<ProblemJsonExceptionHandler>();

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<ISqlUnitOfWork>(_ => new DapperUnitOfWork(connectionString));
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ISqlUnitOfWork>());
builder.Services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

builder.Services.AddScoped<IRepository<Deck, DeckId>, DeckRepository>();
builder.Services.AddScoped<IRepository<Card, CardId>, CardRepository>();

builder.Services.AddApplicationFeatures();

builder.Services.AddScoped<IInteractor<GetDecksQuery, PagedResult<DeckListItem>>, GetDecksHandler>();
builder.Services.AddScoped<IInteractor<GetDeckByIdQuery, DeckListItem?>, GetDeckByIdHandler>();
builder.Services.AddScoped<IInteractor<GetDeckCardsQuery, PagedResult<CardListItem>?>, GetDeckCardsHandler>();
builder.Services.AddScoped<IInteractor<RevealCardQuery, Result<RevealResponse>>, RevealCardHandler>();
builder.Services.AddScoped<IInteractor<GetPracticeQueueQuery, List<PracticeCard>>, GetPracticeQueueHandler>();
builder.Services.AddScoped<IInteractor<GetLearningStatsQuery, LearningStats>, GetLearningStatsHandler>();

var app = builder.Build();

app.UseTsqrApiDefaults();
app.Run();
