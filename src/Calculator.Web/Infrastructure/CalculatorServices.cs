using Calculator.Core;
using Calculator.Web.Data;
using Microsoft.Extensions.Caching.Memory;

namespace Calculator.Web.Infrastructure;

public static class CalculatorServices
{
    public static IServiceCollection AddCalculator(this IServiceCollection services)
    {
        services.AddSingleton<IOperation, Addition>();
        services.AddSingleton<IOperation, Subtraction>();
        services.AddSingleton<IOperation, Multiplication>();
        services.AddSingleton<IOperation, Division>();
        services.AddSingleton<IOperation, Power>();

        services.AddSingleton<IUnaryOperation, Sine>();
        services.AddSingleton<IUnaryOperation, Cosine>();
        services.AddSingleton<IUnaryOperation, Tangent>();
        services.AddSingleton<IUnaryOperation, ArcSine>();
        services.AddSingleton<IUnaryOperation, ArcCosine>();
        services.AddSingleton<IUnaryOperation, ArcTangent>();
        services.AddSingleton<IUnaryOperation, NaturalLog>();
        services.AddSingleton<IUnaryOperation, CommonLog>();
        services.AddSingleton<IUnaryOperation, SquareRoot>();
        services.AddSingleton<IUnaryOperation, Factorial>();
        services.AddSingleton<IUnaryOperation, Percent>();

        services.AddSingleton<IOperationFactory, OperationFactory>();
        services.AddSingleton<ExpressionEvaluator>();
        services.AddSingleton<IExpressionEvaluator>(provider => new CachingExpressionEvaluator(
            provider.GetRequiredService<ExpressionEvaluator>(),
            // A private, size-limited cache, so that it cannot grow without bound.
            new MemoryCache(new MemoryCacheOptions { SizeLimit = CachingExpressionEvaluator.Capacity })));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IHistoryRepository, HistoryRepository>();
        services.AddScoped<CalculatorService>();
        return services;
    }
}
