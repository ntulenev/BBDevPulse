using System.Text;

using BBDevPulse.Abstractions;
using BBDevPulse.Hosting;
using BBDevPulse.Logic;
using BBDevPulse.Presentation;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

Console.OutputEncoding = Encoding.UTF8;
SpectreStartupPresenter.Render();

using var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration(static (__, config) =>
    {
        _ = config.SetBasePath(AppContext.BaseDirectory);
    })
    .UseConsoleLifetime(options => options.SuppressStatusMessages = true)
    .ConfigureServices((context, services) =>
        services.AddReportServices(context.Configuration))
    .Build();

using var shutdown = new CancellationTokenSource();
ConsoleCancelEventHandler cancel = (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    shutdown.Cancel();
};
Console.CancelKeyPress += cancel;
var started = false;
try
{
    await host.StartAsync(shutdown.Token).ConfigureAwait(false);
    started = true;
    await host.Services.GetRequiredService<IReportRunner>()
        .RunAsync(shutdown.Token).ConfigureAwait(false);
}
catch (Exception exception) when (exception is OptionsValidationException or PeopleCsvFormatException)
{
    Console.Error.WriteLine(exception.Message);
    Environment.ExitCode = 1;
}
catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
{
    const int cancelledExitCode = 130;
    Environment.ExitCode = cancelledExitCode;
}
finally
{
    Console.CancelKeyPress -= cancel;
    if (started)
    {
        await host.StopAsync(CancellationToken.None).ConfigureAwait(false);
    }
}
