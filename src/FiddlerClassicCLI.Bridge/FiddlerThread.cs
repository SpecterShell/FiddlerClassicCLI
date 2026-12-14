// Provides one synchronous gateway to Fiddler Classic's UI-owned APIs.
using System.Runtime.ExceptionServices;
using FiddlerClassicCLI.Localization;
using Fiddler;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal static class FiddlerThread
{
    /// <summary>
    /// Executes an operation synchronously on Fiddler's UI thread.
    /// </summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="action">The Fiddler API operation to execute.</param>
    public static T Invoke<T>(Func<T> action)
    {
        var ui = FiddlerApplication.UI;
        if (ui == null || ui.IsDisposed || ui.Disposing || !ui.IsHandleCreated)
        {
            throw UiUnavailable();
        }

        if (!ui.InvokeRequired)
        {
            return action();
        }

        ExceptionDispatchInfo? operationFailure = null;
        T result = default!;
        try
        {
            ui.Invoke(new Action(() =>
            {
                try
                {
                    result = action();
                }
                catch (Exception exception)
                {
                    operationFailure = ExceptionDispatchInfo.Capture(exception);
                }
            }));
        }
        catch (ObjectDisposedException)
        {
            throw UiUnavailable();
        }
        catch (InvalidOperationException)
        {
            throw UiUnavailable();
        }

        if (operationFailure != null)
        {
            operationFailure.Throw();
        }

        return result;
    }

    /// <summary>
    /// Executes an operation synchronously on Fiddler's UI thread.
    /// </summary>
    /// <param name="action">The Fiddler API operation to execute.</param>
    public static void Invoke(Action action)
    {
        Invoke(() =>
        {
            action();
            return true;
        });
    }

    private static BridgeOperationException UiUnavailable()
    {
        return ResourceErrors.Attach(
            new BridgeOperationException(
                ErrorCodes.Unavailable,
                ResourceText.English("BridgeErrors.FiddlerThread.Invoke.FiddlerSUserInterfaceIsNot")),
            "BridgeErrors.FiddlerThread.Invoke.FiddlerSUserInterfaceIsNot");
    }
}
