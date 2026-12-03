using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VoidCore.AspNet.Routing;

namespace VoidCore.Test.AspNet.Routing;

/// <summary>
/// A minimal host with the SPA exception handling and API controllers from this test assembly.
/// </summary>
internal static class ApiTestHost
{
    public static async Task<HttpClient> CreateClient(string environmentName = "Production", Action<IServiceCollection>? configureServices = null, bool configureBeforeControllers = false)
    {
        var host = await new HostBuilder()
            .ConfigureWebHost(webHost => webHost
                .UseTestServer()
                .UseEnvironment(environmentName)
                .ConfigureServices(services =>
                {
                    if (configureBeforeControllers)
                    {
                        configureServices?.Invoke(services);
                    }

                    services.AddControllers().AddApplicationPart(typeof(ApiTestHost).Assembly);
                    services.AddRouting();

                    if (configureBeforeControllers)
                    {
                        return;
                    }

                    if (configureServices is null)
                    {
                        services.AddProblemDetails();
                    }
                    else
                    {
                        configureServices(services);
                    }
                })
                .Configure(app =>
                {
                    app.UseSpaExceptionPage(app.ApplicationServices.GetRequiredService<IHostEnvironment>());
                    app.UseRouting();
                    app.UseSpaEndpoints();
                }))
            .StartAsync();

        return host.GetTestClient();
    }
}
