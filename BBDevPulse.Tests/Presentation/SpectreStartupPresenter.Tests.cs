using System.Reflection;

using BBDevPulse.Presentation;
using BBDevPulse.Tests.TestInfrastructure;

using FluentAssertions;

namespace BBDevPulse.Tests.Presentation;

public sealed class SpectreStartupPresenterTests
{
    [Theory]
    [InlineData(60)]
    [InlineData(100)]
    public void RenderShowsApplicationVersionInBothLayouts(int width)
    {
        var assembly = typeof(SpectreStartupPresenter).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
            .InformationalVersion.Split('+')[0];

        var output = TestConsoleRunner.Run(console =>
        {
            console.Profile.Width = width;
            SpectreStartupPresenter.Render();
        });

        output.Split('\n', StringSplitOptions.TrimEntries)
            .Should().ContainSingle(line => line == $"Version {version}");
    }
}
