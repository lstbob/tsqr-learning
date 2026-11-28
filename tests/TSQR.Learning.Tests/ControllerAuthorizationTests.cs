using Microsoft.AspNetCore.Authorization;
using TSQR.Learning.WebApi.Controllers;

namespace TSQR.Learning.Tests;

public sealed class ControllerAuthorizationTests
{
    [Theory]
    [InlineData(typeof(DecksController))]
    [InlineData(typeof(CardsController))]
    [InlineData(typeof(PracticeController))]
    [InlineData(typeof(StatsController))]
    public void Controllers_RequireAuthenticationAndLearnerContext(Type controllerType)
    {
        var attributes = controllerType.GetCustomAttributes(inherit: true);

        Assert.Contains(attributes, attribute => attribute is AuthorizeAttribute);
        Assert.DoesNotContain(attributes, attribute => attribute is AllowAnonymousAttribute);
        Assert.True(typeof(LearnerControllerBase).IsAssignableFrom(controllerType));
    }

    [Fact]
    public void AllControllersInAssembly_AreCovered()
    {
        var controllers = typeof(LearnerControllerBase).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(LearnerControllerBase).IsAssignableFrom(type))
            .ToList();

        Assert.Equal(4, controllers.Count);
    }
}
