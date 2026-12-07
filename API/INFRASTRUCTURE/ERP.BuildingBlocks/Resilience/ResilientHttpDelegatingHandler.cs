using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace ERP.BuildingBlocks.Resilience;

/// <summary>
/// Trạng thái Circuit Breaker thuần túy (Unit-testable & thread-safe): mở mạch sau N lỗi liên tiếp và tự đóng lại sau thời gian cooldown.
/// </summary>
public sealed class CircuitBreakerState
{
    private readonly object _sync = new();
    private readonly int _failureThreshold;
    private readonly TimeSpan _openDuration;
    private int _consecutiveFailures;
    private DateTime? _openedUntilUtc;

    public CircuitBreakerState(int failureThreshold = 5, TimeSpan? openDuration = null)
    {
        _failureThreshold = Math.Max(1, failureThreshold);
        _openDuration = openDuration ?? TimeSpan.FromSeconds(20);
    }

    public bool IsOpen(DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        lock (_sync)
        {
            if (!_openedUntilUtc.HasValue) return false;
            if (now >= _openedUntilUtc.Value)
            {
                _openedUntilUtc = null;
                _consecutiveFailures = 0;
                return false;
            }
            return true;
        }
    }

    public void RecordSuccess()
    {
        lock (_sync)
        {
            _consecutiveFailures = 0;
            _openedUntilUtc = null;
        }
    }

    public void RecordFailure(DateTime? nowUtc = null)
    {
        lock (_sync)
        {
            _consecutiveFailures++;
            if (_consecutiveFailures >= _failureThreshold)
                _openedUntilUtc = (nowUtc ?? DateTime.UtcNow).Add(_openDuration);
        }
    }
}

/// <summary>
/// V4.3/V4.4 HTTP Resilience Handler: Retry Exponential Backoff cho lỗi tạm thời (5xx/network) + Circuit Breaker theo host.
/// </summary>
public sealed class ResilientHttpDelegatingHandler : DelegatingHandler
{
    private static readonly ConcurrentDictionary<string, CircuitBreakerState> Breakers = new(StringComparer.OrdinalIgnoreCase);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var hostKey = request.RequestUri?.Authority ?? "default";
        var breaker = Breakers.GetOrAdd(hostKey, _ => new CircuitBreakerState(5, TimeSpan.FromSeconds(15)));

        if (breaker.IsOpen())
        {
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            {
                Content = new StringContent(
                    $"{{\"success\":false,\"errorCode\":\"ERR_CIRCUIT_OPEN\",\"message\":\"Circuit breaker OPEN cho {hostKey}\"}}",
                    Encoding.UTF8,
                    "application/json")
            };
        }

        // Buffer content một lần để các lần retry clone request an toàn (tránh ObjectDisposedException)
        byte[]? bufferedBody = null;
        List<KeyValuePair<string, IEnumerable<string>>>? contentHeaders = null;
        if (request.Content != null)
        {
            bufferedBody = await request.Content.ReadAsByteArrayAsync(cancellationToken);
            contentHeaders = request.Content.Headers.ToList();
        }

        const int maxAttempts = 3;
        HttpResponseMessage? response = null;
        Exception? lastEx = null;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            response?.Dispose();
            response = null;

            using var attemptRequest = CloneRequest(request, bufferedBody, contentHeaders);
            try
            {
                response = await base.SendAsync(attemptRequest, cancellationToken);
                if ((int)response.StatusCode < 500)
                {
                    breaker.RecordSuccess();
                    return response;
                }
                lastEx = null;
                breaker.RecordFailure();
            }
            catch (HttpRequestException ex)
            {
                lastEx = ex;
                breaker.RecordFailure();
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                lastEx = ex;
                breaker.RecordFailure();
            }

            if (attempt < maxAttempts)
                await Task.Delay(TimeSpan.FromMilliseconds(150 * attempt * attempt), cancellationToken);
        }

        if (response != null) return response;
        throw lastEx ?? new HttpRequestException($"Upstream call to {hostKey} failed after {maxAttempts} attempts.");
    }

    private static HttpRequestMessage CloneRequest(
        HttpRequestMessage original,
        byte[]? bufferedBody,
        List<KeyValuePair<string, IEnumerable<string>>>? contentHeaders)
    {
        var clone = new HttpRequestMessage(original.Method, original.RequestUri)
        {
            Version = original.Version,
            VersionPolicy = original.VersionPolicy
        };

        foreach (var header in original.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

        foreach (var opt in original.Options)
            clone.Options.TryAdd(opt.Key, opt.Value);

        if (bufferedBody != null)
        {
            var content = new ByteArrayContent(bufferedBody);
            if (contentHeaders != null)
            {
                foreach (var h in contentHeaders)
                    content.Headers.TryAddWithoutValidation(h.Key, h.Value);
            }
            clone.Content = content;
        }

        return clone;
    }
}
