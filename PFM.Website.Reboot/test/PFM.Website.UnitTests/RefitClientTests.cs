using System.Net;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using PFM.Services.Configurations;
using PFM.Services.ExternalServices;
using PFM.Services.ExternalServices.TaxAndPensionApi;
using Xunit;

namespace PFM.Website.UnitTests;

public class RefitClientTests
{
    [Fact]
    public async Task Live_clients_resolve_and_send_requests()
    {
        using var handler = new RecordingHandler();
        var services = new ServiceCollection();
        services.AddExternalServices(new ExternalServiceSettings
        {
            PfmApiOptions = new PfmApiOptions { Enabled = true, EndpointUrl = "https://pfm.example/" }
        }, false);
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = handler));

        using var provider = services.BuildServiceProvider();
        Type[] clientTypes =
        [
            typeof(IExpenseTypeApi), typeof(ICountryApi), typeof(IBankApi), typeof(ICurrencyApi),
            typeof(IBankAccountApi), typeof(IIncomeApi), typeof(ISavingApi), typeof(IAtmWithdrawApi),
            typeof(IExpenseApi), typeof(IPaymentMethodApi), typeof(IMovementSummaryApi), typeof(IBudgetPlanApi),
            typeof(IPensionApi), typeof(IIncomeTaxReportApi)
        ];
        foreach (var clientType in clientTypes)
            Assert.NotNull(provider.GetRequiredService(clientType));

        await provider.GetRequiredService<IExpenseTypeApi>().Get("user-1");

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal("/api/ExpenseType/GetList/user-1", handler.Path);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public string? Path { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method;
            Path = request.RequestUri!.AbsolutePath;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"data\":[]}", Encoding.UTF8, "application/json")
            });
        }
    }
}
