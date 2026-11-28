using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace TSQR.Learning.IntegrationTests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private const string SchemaFile = "30-learning.sql";
    private const string InfraDirVariable = "TSQR_DEPLOY_INFRA_DIR";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16")
        .WithDatabase("tsqr_learning")
        .Build();

    public LearningApiFactory Factory { get; private set; } = null!;

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await _container.ExecScriptAsync(await File.ReadAllTextAsync(ResolveSchemaPath()));
        Factory = new LearningApiFactory(ConnectionString);
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
            await Factory.DisposeAsync();
        await _container.DisposeAsync();
    }

    public HttpClient CreateClient(string? token = null) => CreateClient(Factory, token);

    public static HttpClient CreateClient(WebApplicationFactory<WebApi.Controllers.DecksController> factory, string? token = null)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        if (token is not null)
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public HttpClient CreateClient(Learner learner) => CreateClient(TestTokens.For(learner));

    public async Task<NpgsqlConnection> OpenConnectionAsync()
    {
        var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    private static string ResolveSchemaPath()
    {
        var infraDir = Environment.GetEnvironmentVariable(InfraDirVariable);
        return string.IsNullOrWhiteSpace(infraDir)
            ? Path.Combine(AppContext.BaseDirectory, "Schema", SchemaFile)
            : Path.Combine(infraDir, SchemaFile);
    }
}
