using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using PFM.Api.Extensions;
using PFM.Api.Settings;
using PFM.Services.ExternalServices.BankApi;
using PFM.Services.ExternalServices.TaxAndPensionApi;
using Xunit;

namespace PFM.UnitTests;

public class RefitClientTests
{
    [Fact]
    public async Task Upstream_clients_resolve_and_send_requests()
    {
        using var handler = new RecordingHandler();
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddSingleton<Serilog.ILogger>(Serilog.Log.Logger);
        services.AddTransient<AuthHeaderHandler>();
        var options = new ApiOptions { EndpointUrl = "https://upstream.example/" };
        services.AddBankApi(options, false);
        services.AddPensionApi(options, false);
        services.ConfigureAll<HttpClientFactoryOptions>(settings =>
            settings.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = handler));

        using var provider = services.BuildServiceProvider();
        Type[] clientTypes =
        [
            typeof(IBankAccountApi), typeof(IBankApi), typeof(ICurrencyApi),
            typeof(ICountryApi), typeof(IPensionApi), typeof(IIncomeTaxReportApi)
        ];
        foreach (var clientType in clientTypes)
            Assert.NotNull(provider.GetRequiredService(clientType));

        await provider.GetRequiredService<IBankApi>().GetList("user-1");

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal("/api/Bank/GetList/user-1", handler.Path);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public HttpMethod Method { get; private set; }
        public string Path { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method;
            Path = request.RequestUri.AbsolutePath;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"data\":[]}", Encoding.UTF8, "application/json")
            });
        }
    }
}
