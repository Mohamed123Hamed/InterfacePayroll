using System.Reflection;
using Application.Abstractions.Messaging;
using Domain.Employees;
using SharedKernel;

namespace UnitTests.Architecture;

/// <summary>
/// Enforces Clean Architecture dependency boundaries so inner layers
/// never couple to outer infrastructure or presentation frameworks.
/// </summary>
public sealed class CleanArchitectureTests
{
    private static readonly Assembly SharedKernelAssembly = typeof(Result).Assembly;
    private static readonly Assembly DomainAssembly = typeof(Employee).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(ICommand).Assembly;

    [Fact]
    public void SharedKernel_ShouldNotDependOnAnyInnerOrOuterLayer()
    {
        var referenced = SharedKernelAssembly.GetReferencedAssemblies().Select(a => a.Name).ToHashSet();

        Assert.DoesNotContain("Domain", referenced);
        Assert.DoesNotContain("Application", referenced);
        Assert.DoesNotContain("Infrastructure", referenced);
        Assert.DoesNotContain("Web.Api", referenced);
    }

    [Fact]
    public void Domain_ShouldNotDependOnApplicationInfrastructureOrWebApi()
    {
        var referenced = DomainAssembly.GetReferencedAssemblies().Select(a => a.Name).ToHashSet();

        Assert.DoesNotContain("Application", referenced);
        Assert.DoesNotContain("Infrastructure", referenced);
        Assert.DoesNotContain("Web.Api", referenced);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", referenced);
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructureOrWebApi()
    {
        var referenced = ApplicationAssembly.GetReferencedAssemblies().Select(a => a.Name).ToHashSet();

        Assert.DoesNotContain("Infrastructure", referenced);
        Assert.DoesNotContain("Web.Api", referenced);
        Assert.DoesNotContain("Microsoft.EntityFrameworkCore", referenced);
    }
}
