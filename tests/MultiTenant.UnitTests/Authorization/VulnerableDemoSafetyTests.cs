using FluentAssertions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MultiTenant.Demo.VulnerableExamples;

namespace MultiTenant.UnitTests.Authorization;

public sealed class VulnerableDemoSafetyTests
{
    [Fact]
    public void Vulnerable_demo_refuses_production_when_enabled()
    {
        var environment = new FakeEnv { EnvironmentName = Environments.Production };
        var options = Options.Create(new VulnerableDemoOptions { Enabled = true });

        var act = () => VulnerableOrderEndpoints.EnsureVulnerableDemoIsSafe(
            environment, options, NullLogger.Instance);

        act.Should().Throw<InvalidOperationException>().WithMessage("*Production*");
    }

    [Fact]
    public void Vulnerable_demo_allows_development_when_enabled()
    {
        var environment = new FakeEnv { EnvironmentName = Environments.Development };
        var options = Options.Create(new VulnerableDemoOptions { Enabled = true });

        var act = () => VulnerableOrderEndpoints.EnsureVulnerableDemoIsSafe(
            environment, options, NullLogger.Instance);

        act.Should().NotThrow();
    }

    private sealed class FakeEnv : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "test";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
