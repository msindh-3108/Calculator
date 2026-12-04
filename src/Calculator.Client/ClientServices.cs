using Microsoft.Extensions.DependencyInjection;

namespace Calculator.Client;

public static class ClientServices
{
    public static IServiceCollection AddCalculatorClient(this IServiceCollection services, Uri baseAddress)
    {
        services.AddScoped(_ => new HttpClient { BaseAddress = baseAddress });
        services.AddScoped<CalculatorApi>();
        return services;
    }
}
