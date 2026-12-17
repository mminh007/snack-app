using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SnackQuest.Services;

namespace SnackQuest.Functions;

internal static class Program
{
    public static void Main()
    {
        var host = new HostBuilder()
            .ConfigureFunctionsWebApplication()
            .ConfigureServices(services =>
            {
                services.AddSingleton<ISnackService, SnackService>();
            })
            .Build();

        host.Run();
    }
}
