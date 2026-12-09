using System.Runtime.InteropServices;
using Serilog;

namespace TaskTimerWidget.Interop
{
    /// <summary>
    /// Tells the window when the PC is locked, goes to sleep or shuts down (TTW-18). These are Windows' own
    /// notifications to the window (session change, power broadcast, end session); no input is hooked.
    /// </summary>
    internal sealed class SessionEvents : IDisposable
    {
        private const uint QueryEndSessionMessage = 0x0011;
        private const uint EndSessionMessage = 0x0016;
        private const uint PowerBroadcastMessage = 0x0218;
        private const uint SessionChangeMessage = 0x02B1;
        private const nint SuspendEvent = 0x0004;
        private const nint SessionLockEvent = 0x7;
        private const uint NotifyForThisSession = 0;
        private const uint NotifyByWindowHandle = 0;
        private const nuint SubclassId = 18;

        private readonly nint _window;
        private readonly SubclassProcedure _procedure;
        private readonly nint _procedurePointer;
        private readonly nint _suspendResumeRegistration;
        private readonly bool _sessionRegistered;

        /// <summary>Starts listening to <paramref name="window"/>'s messages.</summary>
        public SessionEvents(nint window)
        {
            _window = window;
            _procedure = WindowProcedure;
            _procedurePointer = Marshal.GetFunctionPointerForDelegate(_procedure);
            SetWindowSubclass(_window, _procedurePointer, SubclassId, 0);

            _sessionRegistered = WTSRegisterSessionNotification(_window, NotifyForThisSession);
            // Needed on modern standby PCs, which otherwise do not send the suspend notice to apps.
            _suspendResumeRegistration = RegisterSuspendResumeNotification(_window, NotifyByWindowHandle);
            Log.Information("Listening to lock, sleep and shutdown (session {Session}, suspend {Suspend})",
                _sessionRegistered, _suspendResumeRegistration != 0);
        }

        /// <summary>The PC was locked.</summary>
        public event EventHandler? Locked;

        /// <summary>The PC is going to sleep.</summary>
        public event EventHandler? Suspending;

        /// <summary>Windows is shutting down or the user is signing out.</summary>
        public event EventHandler? SessionEnding;

        /// <inheritdoc />
        public void Dispose()
        {
            RemoveWindowSubclass(_window, _procedurePointer, SubclassId);
            if (_sessionRegistered)
            {
                WTSUnRegisterSessionNotification(_window);
            }

            if (_suspendResumeRegistration != 0)
            {
                UnregisterSuspendResumeNotification(_suspendResumeRegistration);
            }
        }

        private nint WindowProcedure(nint window, uint message, nint wParam, nint lParam, nuint id, nuint data)
        {
            try
            {
                switch (message)
                {
                    case QueryEndSessionMessage:
                    case EndSessionMessage when wParam != 0:
                        SessionEnding?.Invoke(this, EventArgs.Empty);
                        break;
                    case PowerBroadcastMessage when wParam == SuspendEvent:
                        Suspending?.Invoke(this, EventArgs.Empty);
                        break;
                    case SessionChangeMessage when wParam == SessionLockEvent:
                        Locked?.Invoke(this, EventArgs.Empty);
                        break;
                }
            }
            catch (Exception ex)
            {
                // An exception must not escape into Windows' message loop.
                Log.Error(ex, "Error handling window message {Message}", message);
            }

            return DefSubclassProc(window, message, wParam, lParam);
        }

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate nint SubclassProcedure(nint window, uint message, nint wParam, nint lParam, nuint id, nuint data);

        [DllImport("comctl32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowSubclass(nint window, nint procedure, nuint id, nuint data);

        [DllImport("comctl32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RemoveWindowSubclass(nint window, nint procedure, nuint id);

        [DllImport("comctl32.dll")]
        private static extern nint DefSubclassProc(nint window, uint message, nint wParam, nint lParam);

        [DllImport("wtsapi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool WTSRegisterSessionNotification(nint window, uint flags);

        [DllImport("wtsapi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool WTSUnRegisterSessionNotification(nint window);

        [DllImport("user32.dll")]
        private static extern nint RegisterSuspendResumeNotification(nint recipient, uint flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterSuspendResumeNotification(nint registration);
    }
}
