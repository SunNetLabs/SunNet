using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SunNet.Native;

namespace SunNet.Hosting;

/// <summary>A handler the game calls. No exception of a handler gets to the game: it would close it.</summary>
internal abstract unsafe class Subscription : IDisposable
{
    private const int LoggedFailures = 5;

    // The game is given a place in this list, never used again once its handler is removed: it may still hold it.
    private static readonly List<Subscription?> All = [];

    private int _index;
    private int _handle;
    private int _failures;

    public static Subscription Add(Subscription subscription, EventId id, EventPriority priority)
    {
        SmsApi* api = NativeApi.Table;
        subscription._index = All.Count;
        All.Add(subscription);
        subscription._handle = api->Core->Subscribe(NativeApi.Mod, (uint)id, &Dispatch, (void*)subscription._index, (int)priority);
        if (subscription._handle > 0)
        {
            return subscription;
        }

        All[subscription._index] = null;
        throw new InvalidOperationException($"The game refused a handler of {id}.");
    }

    public static void RemoveAll()
    {
        for (int i = 0; i < All.Count; i++)
        {
            All[i]?.Dispose();
        }
    }

    public void Dispose()
    {
        if (_handle > 0)
        {
            NativeApi.Table->Core->Unsubscribe(NativeApi.Mod, _handle);
            _handle = 0;
            All[_index] = null;
        }
    }

    protected abstract void Invoke(EventContext* context);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int Dispatch(SmsMod* mod, SmsEvent* data, void* user)
    {
        Subscription? subscription = All[(int)user];
        if (subscription is null)
        {
            return SmsConstants.Continue;
        }

        var context = new EventContext { Event = data };
        try
        {
            GameThread.Enter();
            subscription.Invoke(&context);
        }
        catch (Exception e)
        {
            subscription.Failed((EventId)data->Type, e);
        }

        return context.Answer;
    }

    private void Failed(EventId id, Exception exception)
    {
        if (_failures++ < LoggedFailures)
        {
            Log.Error($"A handler of {id} failed", exception);
        }
        else if (_failures == LoggedFailures + 1)
        {
            Log.Error($"A handler of {id} keeps failing: its next failures are not logged.");
        }
    }
}
