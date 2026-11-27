using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

namespace WinUI3Starter
{
    public static class Program
    {
        private const string InstanceKey = "JesseInTheLab.AntigravityControlCenter";

        [STAThread]
        private static void Main(string[] args)
        {
            WinRT.ComWrappersSupport.InitializeComWrappers();

            if (DecideRedirection())
            {
                return;
            }

            Application.Start(p =>
            {
                var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
                SynchronizationContext.SetSynchronizationContext(context);
                new App();
            });
        }

        private static bool DecideRedirection()
        {
            try
            {
                AppActivationArguments args = AppInstance.GetCurrent().GetActivatedEventArgs();
                AppInstance mainInstance = AppInstance.FindOrRegisterForKey(InstanceKey);
                if (mainInstance.IsCurrent)
                {
                    mainInstance.Activated += OnAppInstanceActivated;
                    return false;
                }

                Task.Run(() => mainInstance.RedirectActivationToAsync(args).AsTask())
                    .GetAwaiter()
                    .GetResult();
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void OnAppInstanceActivated(object? sender, AppActivationArguments args)
        {
            App.BringMainWindowToForeground();
        }
    }
}
