using System.Runtime.CompilerServices;
using global::Avalonia.Controls;
using global::Avalonia.Threading;

namespace AwA.FluentUI.Avalonia;

internal static class PickerOwnerGate
{
    // A native modal may pump its owner; guard across open, save and folder choices.
    private static readonly ConditionalWeakTable<TopLevel, State> Owners = new();

    public static IDisposable Enter(TopLevel owner)
    {
        Dispatcher.UIThread.VerifyAccess();
        var state = Owners.GetValue(owner, static _ => new State());
        if (state.Busy)
            throw new InvalidOperationException("A native picker is already open for this Avalonia window.");
        state.Busy = true;
        return new Lease(state);
    }

    private sealed class State { public bool Busy; }
    private sealed class Lease(State state) : IDisposable
    {
        private bool _disposed;
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            state.Busy = false;
        }
    }
}
