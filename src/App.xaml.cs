using Microsoft.UI.Xaml;
using WinUI3Starter.Infrastructure.Diagnostics;
using WinUI3Starter.Views;

namespace WinUI3Starter
{
    public partial class App : Application
    {
        private static MainWindow? s_mainWindow;

        public App()
        {
            InitializeComponent();
            CrashAndLifecycleGuard.Install(this);
        }

        internal static void BringMainWindowToForeground()
        {
            s_mainWindow?.BringToForeground();
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            if (s_mainWindow is null)
            {
                s_mainWindow = new MainWindow();
                s_mainWindow.Closed += (_, _) => s_mainWindow = null;
            }

            s_mainWindow.Activate();
        }
    }
}
