using BBDevPulse.Abstractions;
using BBDevPulse.Configuration;
using BBDevPulse.Hosting;
using BBDevPulse.Logic;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace BBDevPulse.Tests.Configuration;

public sealed class HostOptionsValidationTests
{
    [Fact]
    public async Task RejectsInvalidLiveOptionsAtStartupBeforeResolvingReportServices()
    {
        using var host = new HostBuilder()
            .ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Bitbucket:DemoMode"] = "false",
                    ["Bitbucket:Days"] = "30",
                    ["Bitbucket:Workspace"] = "workspace",
                    ["Bitbucket:Username"] = "user",
                    ["Bitbucket:AppPassword"] = "test-token",
                    ["Bitbucket:PageLength"] = "0"
                }))
            .ConfigureServices((context, services) =>
                services.AddReportServices(context.Configuration))
            .Build();

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() =>
            host.StartAsync());
        Assert.Contains("Bitbucket:PageLength", exception.Message);
    }

    [Fact]
    public async Task StartsDemoHostAndResolvesTheCompleteReportPipeline()
    {
        using var host = new HostBuilder()
            .ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Bitbucket:DemoMode"] = "true" }))
            .ConfigureServices((context, services) =>
                services.AddReportServices(context.Configuration))
            .Build();

        await host.StartAsync();
        Assert.IsType<DemoReportRunner>(host.Services.GetRequiredService<IReportRunner>());
        Assert.NotNull(host.Services.GetRequiredService<IHtmlReportRenderer>());
        Assert.NotNull(host.Services.GetRequiredService<IPdfReportRenderer>());
        Assert.Equal(BitbucketOptions.SECTION_NAME, "Bitbucket");
        await host.StopAsync();
    }
}
