using System.Collections.Concurrent;

namespace BeamDeck.Desktop.Services;

/// <summary>
/// Serializes all COM interop calls onto a dedicated Single-Threaded Apartment (STA) thread.
/// </summary>
public sealed class StaDispatcher : IDisposable
{
    private readonly BlockingCollection<Action> _queue = new();
    private readonly Thread _thread;
    private volatile bool _disposed;

    public StaDispatcher(string threadName = "BeamDeck-COM-STA")
    {
        _thread = new Thread(RunLoop)
        {
            Name = threadName,
            IsBackground = true
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    public Task<T> InvokeAsync<T>(Func<T> func, CancellationToken ct = default)
    {
        if (_disposed)
            return Task.FromException<T>(new ObjectDisposedException(nameof(StaDispatcher)));

        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            _queue.Add(() =>
            {
                if (ct.IsCancellationRequested)
                {
                    tcs.TrySetCanceled(ct);
                    return;
                }
                try
                {
                    tcs.TrySetResult(func());
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            }, ct);
        }
        catch (Exception ex) when (ex is InvalidOperationException or OperationCanceledException)
        {
            tcs.TrySetCanceled();
        }
        return tcs.Task;
    }

    private void RunLoop()
    {
        foreach (var work in _queue.GetConsumingEnumerable())
        {
            work();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _queue.CompleteAdding();
        if (Thread.CurrentThread != _thread)
            _thread.Join(1500);
        _queue.Dispose();
    }
}
