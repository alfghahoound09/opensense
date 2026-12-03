using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace OpenSense.Core.Updates;

/// <summary>
/// Lightweight background release monitor that detects newly deployed GitHub Releases using conditional
/// <c>If-None-Match</c> ETag requests (<c>304 Not Modified</c> = 0 bytes, zero GitHub API rate-limit cost).
/// Replaces the old daily timer while still supporting on-demand manual checks from Settings.
/// </summary>
public sealed partial class UpdateMonitor : IDisposable
{
    public static readonly TimeSpan DefaultInitialDelay = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMinutes(15);

    private readonly GitHubUpdater _updater;
    private readonly InstallKind _kind;
    private readonly Func<string?> _getDeclinedTag;
    private readonly TimeProvider _time;
    private readonly TimeSpan _initialDelay;
    private readonly TimeSpan _pollInterval;
    private readonly ILogger<UpdateMonitor> _log;
    private readonly SemaphoreSlim _checkGate = new(1, 1);

    private string? _etag;
    private AvailableUpdate? _latest;
    private bool _disposed;

    public UpdateMonitor(
        GitHubUpdater updater,
        InstallKind kind,
        Func<string?> getDeclinedTag,
        ILogger<UpdateMonitor> log,
        TimeProvider? timeProvider = null,
        TimeSpan? initialDelay = null,
        TimeSpan? pollInterval = null)
    {
        _updater = updater;
        _kind = kind;
        _getDeclinedTag = getDeclinedTag;
        _log = log;
        _time = timeProvider ?? TimeProvider.System;
        _initialDelay = initialDelay ?? DefaultInitialDelay;
        _pollInterval = pollInterval ?? DefaultPollInterval;
    }

    public string? ETag => _etag;

    public AvailableUpdate? Latest => _latest;

    /// <summary>Raised when a newer, non-declined release is detected from CI/CD.</summary>
    public event Action<AvailableUpdate>? UpdateAvailable;

    /// <summary>Clears the active notification (e.g. when the user declines this version) while preserving the cached ETag.</summary>
    public void ClearLatest() => _latest = null;

    /// <summary>
    /// Runs an on-demand uncached check against GitHub Releases (triggered by the user from Settings).
    /// Bypasses ETag caching and previously declined tags, and surfaces network/parse failures to the caller.
    /// </summary>
    public async Task<AvailableUpdate?> ForceCheckAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
            return null;
        await _checkGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_disposed)
                return null;
            var result = await _updater.CheckWithETagAsync(_kind, etag: null, cancellationToken).ConfigureAwait(false);
            _etag = result.ETag;
            _latest = result.Update;
            return _latest;
        }
        finally
        {
            _checkGate.Release();
        }
    }

    /// <summary>Runs one conditional ETag check against GitHub Releases.</summary>
    public async Task<AvailableUpdate?> CheckOnceAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
            return null;
        if (!await _checkGate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
            return _latest;
        try
        {
            var result = await _updater.CheckWithETagAsync(_kind, _etag, cancellationToken).ConfigureAwait(false);
            if (result.NotModified)
            {
                if (_latest is { } current && string.Equals(current.Tag, _getDeclinedTag(), StringComparison.OrdinalIgnoreCase))
                    _latest = null;
                return _latest;
            }

            _etag = result.ETag;
            var update = result.Update;
            if (update is null || string.Equals(update.Tag, _getDeclinedTag(), StringComparison.OrdinalIgnoreCase))
            {
                _latest = null;
                return null;
            }

            var isNew = _latest is null || !string.Equals(_latest.Tag, update.Tag, StringComparison.OrdinalIgnoreCase);
            _latest = update;
            if (isNew)
            {
                LogUpdateDetected(update.Tag);
                UpdateAvailable?.Invoke(update);
            }
            return update;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (!cancellationToken.IsCancellationRequested)
                LogCheckFailed(ex);
            return _latest;
        }
        finally
        {
            _checkGate.Release();
        }
    }

    /// <summary>Background loop: checks shortly after startup, then polls conditionally every <see cref="_pollInterval"/>.</summary>
    public async Task RunAsync(CancellationToken stoppingToken)
    {
        try
        {
            if (_initialDelay > TimeSpan.Zero)
                await Task.Delay(_initialDelay, _time, stoppingToken).ConfigureAwait(false);

            await CheckOnceAsync(stoppingToken).ConfigureAwait(false);

            using var timer = new PeriodicTimer(_pollInterval, _time);
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
                await CheckOnceAsync(stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _checkGate.Dispose();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "New release detected: {Tag}")]
    private partial void LogUpdateDetected(string tag);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Conditional release check failed")]
    private partial void LogCheckFailed(Exception ex);
}
