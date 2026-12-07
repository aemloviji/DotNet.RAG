using DotNet.RAG.Application;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace DotNet.RAG.UnitTests.Application;

[TestFixture]
public sealed class DependencyInjectionTests
{
    [Test]
    public void AddApplication_RegistersMediatorServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        using var provider = services.BuildServiceProvider();

        Assert.That(provider.GetService<IMediator>(), Is.Not.Null);
    }
}
