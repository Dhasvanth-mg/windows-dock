using System.Net.Http;
using System.IO;
using System.Threading;

namespace WindowsDock;

internal sealed record ModelResponseLimits(TimeSpan Headers, TimeSpan Inactivity, TimeSpan Total)
{
    internal static readonly ModelResponseLimits Interactive = new(TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(20));
    internal static readonly ModelResponseLimits Summary = new(TimeSpan.FromSeconds(45), TimeSpan.FromSeconds(45), TimeSpan.FromSeconds(45));
}

internal sealed class ModelResponseTimeoutException(string provider, string stage, TimeSpan duration)
    : IOException($"{provider} stopped responding {stage} after {Describe(duration)}.")
{
    private static string Describe(TimeSpan duration) => duration.TotalMinutes >= 1 ?
        $"{duration.TotalMinutes:0.#} minutes" : $"{duration.TotalSeconds:0.#} seconds";
}

internal sealed class ModelResponseDeadline : IDisposable
{
    private readonly ModelResponseLimits limits;
    private readonly CancellationTokenSource total;
    private readonly CancellationTokenSource phase;
    private readonly CancellationTokenSource linked;
    private bool headers;
    internal CancellationToken Token => linked.Token;
    internal ModelResponseDeadline(CancellationToken cancellation, ModelResponseLimits? limits = null, TimeProvider? clock = null)
    {
        this.limits = limits ?? ModelResponseLimits.Interactive;
        clock ??= TimeProvider.System;
        total = new(this.limits.Total, clock);
        phase = new(this.limits.Headers, clock);
        linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation, total.Token, phase.Token);
    }
    internal void HeadersReceived() { headers = true; phase.CancelAfter(limits.Inactivity); }
    internal void Activity() { if (headers) phase.CancelAfter(limits.Inactivity); }
    internal ModelResponseTimeoutException Error(string provider) => total.IsCancellationRequested ?
        new(provider, "before the reply finished", limits.Total) : headers ?
            new(provider, "while waiting for more response data", limits.Inactivity) :
            new(provider, "while sending the request or waiting for response headers", limits.Headers);
    internal static HttpClient CreateClient(HttpMessageHandler? handler = null) =>
        new(handler ?? new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };
    public void Dispose() { linked.Dispose(); phase.Dispose(); total.Dispose(); }
}
