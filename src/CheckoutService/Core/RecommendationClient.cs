using Polly;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace CheckoutService.Core;

public record CheckoutPreview(string[] Recommendations, bool UsedFallback);

public class RecommendationClient
{
    private readonly IHttpClientFactory clients;
    private readonly IAsyncPolicy policy;
    private readonly bool useFallback;

    public RecommendationClient(IHttpClientFactory clients, IConfiguration config, ILogger<RecommendationClient> log)
    {
        this.clients = clients;
        useFallback = (config["Strategy"] ?? "protected") switch
        {
            "protected" => true,
            "retry" => false,
            var value => throw new ArgumentException($"Unknown strategy: {value}")
        };
        var failures = Policy.Handle<HttpRequestException>().Or<TimeoutRejectedException>();
        var timeout = Policy.TimeoutAsync(TimeSpan.FromMilliseconds(150), TimeoutStrategy.Optimistic);
        var retry = failures.RetryAsync(1);
        // Count failed attempts across checkouts. An open circuit is not retryable.
        var breaker = failures.CircuitBreakerAsync(2, TimeSpan.FromSeconds(2),
            onBreak: (_, _) => log.LogInformation("Circuit open"),
            onReset: () => log.LogInformation("Circuit closed"),
            onHalfOpen: () => log.LogInformation("Circuit half-open"));
        policy = useFallback ? Policy.WrapAsync(retry, breaker, timeout) : Policy.WrapAsync(retry, timeout);
    }

    public async Task<CheckoutPreview> GetAsync(CancellationToken cancellation)
    {
        using var client = clients.CreateClient("recommendations");
        try
        {
            var items = await policy.ExecuteAsync(ct =>
                client.GetFromJsonAsync<string[]>("recommendations", ct), cancellation);
            return new CheckoutPreview(items ?? [], false);
        }
        catch (Exception ex) when (useFallback && !cancellation.IsCancellationRequested &&
            ex is HttpRequestException or TimeoutRejectedException or BrokenCircuitException)
        {
            return new CheckoutPreview([], true);
        }
    }
}
