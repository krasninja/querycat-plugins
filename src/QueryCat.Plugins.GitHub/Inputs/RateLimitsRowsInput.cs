using System.ComponentModel;
using System.Text.Json.Nodes;
using QueryCat.Backend.Core.Data;
using QueryCat.Backend.Core.Execution;
using QueryCat.Backend.Core.Fetch;
using QueryCat.Backend.Core.Functions;
using QueryCat.Backend.Core.Types;

namespace QueryCat.Plugins.Github.Inputs;

/// <summary>
/// GitHub rate limits input.
/// </summary>
/// <remarks>
/// https://docs.github.com/en/rest/rate-limit.
/// </remarks>
internal sealed class RateLimitsRowsInput : BaseRowsInput
{
    [SafeFunction]
    [Description("Return GitHub current account rate limit information.")]
    [FunctionSignature("github_rate_limits(): object<IRowsInput>")]
    public static async ValueTask<VariantValue> GitHubRateLimitsFunction(IExecutionThread thread, CancellationToken cancellationToken)
    {
        var token = await General.GetTokenAsync(thread, cancellationToken);
        return VariantValue.CreateFromObject(new RateLimitsRowsInput(token));
    }

    public RateLimitsRowsInput(string token) : base(token)
    {
    }

    /// <inheritdoc />
    protected override void Initialize(ClassRowsFrameBuilder<JsonNode> builder)
    {
        builder
            .AddDataPropertyAsJson(p => p)
            .AddProperty("limit", p => p.GetInteger("rate.limit"), "The maximum number of requests that the consumer is permitted to make per hour.")
            .AddProperty("remaining", p => p.GetInteger("rate.remaining"), "The number of requests remaining in the current rate limit window.")
            .AddProperty("reset", p => DateTimeOffset.FromUnixTimeSeconds(p.GetInteger("rate.reset") ?? 0).UtcDateTime, "The date and time at which the current rate limit window resets.")
            .AddProperty("reset_at_utc_epoch", p => p.GetInteger("rate.reset"),
                "The date and time at which the current rate limit window resets - in UTC epoch seconds.");
    }

    /// <inheritdoc />
    protected override IAsyncEnumerable<JsonNode> GetDataAsync(Fetcher<JsonNode> fetcher,
        CancellationToken cancellationToken = default)
    {
        return FetchOneAsync(fetcher, "rate_limit", cancellationToken);
    }
}
