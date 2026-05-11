using System;
using System.Threading;
using System.Threading.Tasks;

namespace Project;

public abstract class NetworkWorkerBase
{
    protected readonly Parameters Parameters;
    protected CancellationTokenSource? Cts;
    protected readonly Random Rnd;

    // Событие для передачи текстовых логов наверх (в UI или консоль)
    public event Action<string>? OnLogMessage;

    public NetworkWorkerBase(Parameters parameters)
    {
        Parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));
        Rnd = new Random();
    }

    public void Start()
    {
        Cts = new CancellationTokenSource();
        Task.Run(() => WorkLoopAsync(Cts.Token), Cts.Token);
    }

    public void Stop()
    {
        Cts?.Cancel();
    }

    protected abstract Task WorkLoopAsync(CancellationToken token);

    protected int GetRandomValue(int min, int max) =>
        min == max ? min : Rnd.Next(min, max + 1);

    protected void Log(string message) => OnLogMessage?.Invoke(message);
}