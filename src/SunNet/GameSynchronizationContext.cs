namespace SunNet;

/// <summary>Brings what follows an await back to the game's thread.</summary>
internal sealed class GameSynchronizationContext : SynchronizationContext
{
    public override void Post(SendOrPostCallback d, object? state) => GameThread.Post(() => d(state));

    public override void Send(SendOrPostCallback d, object? state)
    {
        if (GameThread.IsCurrent)
        {
            d(state);
            return;
        }

        using var done = new ManualResetEventSlim();
        Exception? failure = null;
        GameThread.Post(() =>
        {
            try
            {
                d(state);
            }
            catch (Exception e)
            {
                failure = e;
            }
            finally
            {
                done.Set();
            }
        });
        done.Wait();
        if (failure is not null)
        {
            throw new System.Reflection.TargetInvocationException(failure);
        }
    }
}
