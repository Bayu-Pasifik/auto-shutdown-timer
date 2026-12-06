namespace AutoShutdownTimer.App.Services;

/// <summary>Satu instance saja. Instance kedua memberi sinyal ke yang pertama lalu keluar (FR3).</summary>
public sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\AutoShutdownTimer.Single";
    private const string EventName = @"Local\AutoShutdownTimer.Show";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _signal;
    private readonly Thread _thread;
    private volatile bool _stop;

    private SingleInstance(Mutex mutex, Action onSignal)
    {
        _mutex = mutex;
        _signal = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
        _thread = new Thread(() =>
        {
            while (!_stop)
            {
                if (_signal.WaitOne(500) && !_stop) onSignal();
            }
        }) { IsBackground = true, Name = "SingleInstanceSignal" };
        _thread.Start();
    }

    /// <summary>Mengembalikan null bila sudah ada instance lain (dan sinyal sudah dikirim).</summary>
    public static SingleInstance? TryAcquire(Action onSignal)
    {
        var mutex = new Mutex(true, MutexName, out var created);
        if (!created)
        {
            mutex.Dispose();
            try { EventWaitHandle.OpenExisting(EventName).Set(); } catch (WaitHandleCannotBeOpenedException) { }
            return null;
        }
        return new SingleInstance(mutex, onSignal);
    }

    public void Dispose()
    {
        _stop = true;
        _thread.Join(1000);
        _signal.Dispose();
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
