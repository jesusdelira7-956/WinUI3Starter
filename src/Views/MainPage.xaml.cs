using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using WinUI3Starter.Models;
using WinUI3Starter.Services;
using WinUI3Starter.ViewModels;

namespace WinUI3Starter.Views
{
    public sealed partial class MainPage : Page
    {
        private readonly DispatcherQueueTimer _pollTimer;
        private bool _isPollingPaused;
        private bool _isDialogOpen;

        public ControlCenterViewModel ViewModel { get; } = new();

        internal FrameworkElement DragRegionElement => TitleBarDragRegion;
        internal FrameworkElement ThemeRootElement => RootLayout;
        internal UIElement InitialFocusElement => CommandSearchBox;

        public MainPage()
        {
            InitializeComponent();

            _pollTimer = DispatcherQueue.CreateTimer();
            _pollTimer.Interval = TimeSpan.FromSeconds(15);
            _pollTimer.Tick += OnPollTimerTick;

            Loaded += OnPageLoaded;
        }

        internal void SetPollingPaused(bool paused)
        {
            if (_isPollingPaused == paused)
            {
                return;
            }

            _isPollingPaused = paused;
            ViewModel.UpdatePollingState(paused);

            if (paused)
            {
                _pollTimer.Stop();
                ViewModel.CancelActiveProbe();
            }
            else if (IsLoaded)
            {
                _pollTimer.Start();
                if (ViewModel.RefreshAllCommand.CanExecute(null))
                {
                    _ = ViewModel.RefreshAllCommand.ExecuteAsync(null);
                }
            }
        }

        internal void StopPolling()
        {
            _isPollingPaused = true;
            ViewModel.UpdatePollingState(true);
            _pollTimer.Stop();
            _pollTimer.Tick -= OnPollTimerTick;
            ViewModel.CancelActiveProbe();
        }

        private async void OnPageLoaded(object sender, RoutedEventArgs e)
        {
            Loaded -= OnPageLoaded;
            await ViewModel.RefreshAllCommand.ExecuteAsync(null);
            if (!_isPollingPaused)
            {
                _pollTimer.Start();
            }
        }

        private void OnPollTimerTick(DispatcherQueueTimer sender, object args)
        {
            if (!_isPollingPaused && ViewModel.RefreshAllCommand.CanExecute(null))
            {
                _ = ViewModel.RefreshAllCommand.ExecuteAsync(null);
            }
        }

        private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (args.SelectedItemContainer?.Tag is string section)
            {
                ViewModel.ApplyFilter(CommandSearchBox?.Text, section);
                WorkspaceContentGrid.Visibility = ViewModel.IsHelpVisible
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
        }

        private void OnHelpButtonClick(object sender, RoutedEventArgs e)
        {
            WorkspaceNavigation.SelectedItem = ViewModel.IsHelpVisible ? NavOverviewItem : NavHelpItem;
        }

        private void OnBackToOverviewClick(object sender, RoutedEventArgs e)
        {
            WorkspaceNavigation.SelectedItem = NavOverviewItem;
        }

        private void OnFilterTextChanged(object sender, TextChangedEventArgs e)
        {
            ViewModel.ApplyFilter(CommandSearchBox.Text, ViewModel.SelectedSection);
        }

        private void OnDismissFeedbackClick(object sender, RoutedEventArgs e)
        {
            ViewModel.ClearActionFeedback();
        }

        private async void OnOpenServiceClick(object sender, RoutedEventArgs e)
        {
            if (TryGetNode(sender) is not { } node)
            {
                return;
            }

            var result = await ServiceLifecycleManager.OpenInBrowserAsync(node.Config);
            ViewModel.SetActionFeedback(result.Message);
        }

        private void OnCopyServiceUrlClick(object sender, RoutedEventArgs e)
        {
            if (TryGetNode(sender) is not { } node)
            {
                return;
            }

            string urlToCopy = node.SupportsBrowserLaunch ? node.LaunchUrl : node.EndpointUrl;
            var result = ServiceLifecycleManager.CopyToClipboard(urlToCopy, urlToCopy);
            ViewModel.SetActionFeedback(result.Message);
        }

        private async void OnStartServiceClick(object sender, RoutedEventArgs e)
        {
            if (TryGetNode(sender) is not { } node)
            {
                return;
            }

            var result = ServiceLifecycleManager.StartService(node.Config, node.ExecutablePath);
            ViewModel.SetActionFeedback(result.Message);
            if (result.Success)
            {
                await Task.Delay(900);
                await RefreshNowAsync();
            }
        }

        private async void OnRestartServiceClick(object sender, RoutedEventArgs e)
        {
            if (TryGetNode(sender) is not { } node || _isDialogOpen)
            {
                return;
            }

            var decision = await ShowProcessConfirmationDialogAsync(node, isRestart: true);
            if (!decision.Confirmed)
            {
                return;
            }

            var result = await ServiceLifecycleManager.RestartServiceAsync(
                node.Config,
                node.Pid,
                node.ProcessName,
                node.ExecutablePath,
                decision.ForceTerminate);
            ViewModel.SetActionFeedback(result.Message);
            await Task.Delay(700);
            await RefreshNowAsync();
        }

        private async void OnStopServiceClick(object sender, RoutedEventArgs e)
        {
            if (TryGetNode(sender) is not { } node || node.Pid is not int pid || _isDialogOpen)
            {
                return;
            }

            var decision = await ShowProcessConfirmationDialogAsync(node, isRestart: false);
            if (!decision.Confirmed)
            {
                return;
            }

            var result = await ServiceLifecycleManager.StopProcessAsync(pid, node.ProcessName, decision.ForceTerminate);
            ViewModel.SetActionFeedback(result.Message);
            await Task.Delay(350);
            await RefreshNowAsync();
        }

        private async void OnAddServiceClick(object sender, RoutedEventArgs e)
        {
            if (_isDialogOpen)
            {
                return;
            }

            await ShowServiceEditorDialogAsync(existingNode: null);
        }

        private async void OnEditServiceClick(object sender, RoutedEventArgs e)
        {
            if (TryGetNode(sender) is not { } node || _isDialogOpen)
            {
                return;
            }

            await ShowServiceEditorDialogAsync(node);
        }

        private void OnOpenSnapshotsFolderClick(object sender, RoutedEventArgs e)
        {
            string dir = ServiceConfigStore.GetSnapshotsDirectory();
            string? fileToSelect = !string.IsNullOrWhiteSpace(ViewModel.LastSnapshotPath) && File.Exists(ViewModel.LastSnapshotPath)
                ? ViewModel.LastSnapshotPath
                : (File.Exists(ServiceConfigStore.GetLatestSnapshotPath()) ? ServiceConfigStore.GetLatestSnapshotPath() : null);

            var result = ServiceLifecycleManager.OpenFolderInExplorer(dir, fileToSelect);
            ViewModel.SetActionFeedback(result.Message);
        }

        private void OnCopySnapshotClick(object sender, RoutedEventArgs e)
        {
            if (!ViewModel.HasSnapshotPreview)
            {
                return;
            }

            var result = ServiceLifecycleManager.CopyToClipboard(ViewModel.LastSnapshotJson, "snapshot JSON");
            ViewModel.SetActionFeedback(result.Message);
        }

        private void OnCopyReportClick(object sender, RoutedEventArgs e)
        {
            string markdown = ViewModel.BuildMarkdownReport();
            var result = ServiceLifecycleManager.CopyToClipboard(markdown, "Markdown diagnostic report");
            ViewModel.SetActionFeedback(result.Message);
        }

        private void OnOpenLogsFolderClick(object sender, RoutedEventArgs e)
        {
            string logsDir = ServiceConfigStore.GetLogsDirectory();
            var result = ServiceLifecycleManager.OpenFolderInExplorer(logsDir);
            ViewModel.SetActionFeedback(result.Message);
        }

        private static ServiceNodeViewModel? TryGetNode(object sender) =>
            (sender as FrameworkElement)?.Tag as ServiceNodeViewModel;

        private async Task RefreshNowAsync()
        {
            if (ViewModel.RefreshAllCommand.CanExecute(null))
            {
                await ViewModel.RefreshAllCommand.ExecuteAsync(null);
            }
        }

        private async Task<(bool Confirmed, bool ForceTerminate)> ShowProcessConfirmationDialogAsync(
            ServiceNodeViewModel node,
            bool isRestart)
        {
            _isDialogOpen = true;
            try
            {
                string verb = isRestart ? "Restart" : "Stop";
                string processDisplay = node.Pid is int pid
                    ? $"{node.ProcessName} (PID {pid})"
                    : "Active listener";
                string bindDisplay = string.IsNullOrWhiteSpace(node.BindAddress)
                    ? "127.0.0.1"
                    : node.BindAddress;

                var body = new StackPanel { Spacing = 10, Width = 410 };
                body.Children.Add(new TextBlock
                {
                    Text = isRestart
                        ? $"Stop {node.Name} on :{node.Port} and relaunch it?"
                        : $"Terminate the process listening on :{node.Port} for {node.Name}?",
                    TextWrapping = TextWrapping.Wrap
                });
                body.Children.Add(new TextBlock
                {
                    Text = $"Owning Process: {processDisplay}\nBind Address: {bindDisplay}",
                    Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0x94, 0xA3, 0xB8)),
                    TextWrapping = TextWrapping.Wrap
                });

                var forceCheckBox = new CheckBox
                {
                    Content = "Force terminate process tree if graceful close fails",
                    IsChecked = false
                };
                body.Children.Add(forceCheckBox);

                var dialog = new ContentDialog
                {
                    XamlRoot = XamlRoot,
                    RequestedTheme = ElementTheme.Dark,
                    Title = $"{verb} {node.Name}",
                    Content = body,
                    PrimaryButtonText = verb,
                    CloseButtonText = "Cancel",
                    DefaultButton = ContentDialogButton.Close
                };

                var dialogResult = await dialog.ShowAsync();
                return (dialogResult == ContentDialogResult.Primary, forceCheckBox.IsChecked == true);
            }
            finally
            {
                _isDialogOpen = false;
            }
        }

        private async Task ShowServiceEditorDialogAsync(ServiceNodeViewModel? existingNode)
        {
            _isDialogOpen = true;
            try
            {
                bool isEdit = existingNode is not null;
                var nameBox = new TextBox
                {
                    Header = "Service Name *",
                    PlaceholderText = "e.g. Ollama Local Inference",
                    Text = existingNode?.Name ?? string.Empty
                };

                var portBox = new TextBox
                {
                    Header = "Loopback Port (1 - 65535) *",
                    PlaceholderText = "e.g. 11434",
                    Text = existingNode is not null ? existingNode.Port.ToString() : string.Empty
                };

                var categoryBox = new ComboBox
                {
                    Header = "Category",
                    IsEditable = true,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Text = existingNode?.Category ?? "Local AI"
                };
                categoryBox.Items.Add("Local AI");
                categoryBox.Items.Add("Creative");
                categoryBox.Items.Add("Backend");
                categoryBox.Items.Add("Frontend");
                categoryBox.Items.Add("Database");
                categoryBox.Items.Add("Tools");

                var healthPathBox = new TextBox
                {
                    Header = "Health Check Path",
                    PlaceholderText = "/health or /",
                    Text = existingNode?.Config.NormalizedHealthPath ?? "/"
                };

                var descriptionBox = new TextBox
                {
                    Header = "Description",
                    PlaceholderText = "Short description of the local service",
                    Text = existingNode?.Description ?? string.Empty
                };

                var browserLaunchCheck = new CheckBox
                {
                    Content = "Allow launching http://127.0.0.1:<port>/ in browser",
                    IsChecked = existingNode?.SupportsBrowserLaunch ?? true
                };

                var startCommandBox = new TextBox
                {
                    Header = "Start Command (optional)",
                    PlaceholderText = "Executable name or path (e.g. ollama or C:\\Tools\\server.exe)",
                    Text = existingNode?.Config.StartCommand ?? string.Empty
                };

                var startArgsBox = new TextBox
                {
                    Header = "Start Arguments (optional)",
                    PlaceholderText = "e.g. serve --port 11434",
                    Text = existingNode?.Config.StartArguments ?? string.Empty
                };

                var workingDirBox = new TextBox
                {
                    Header = "Working Directory (optional)",
                    PlaceholderText = "Defaults to executable directory or user profile",
                    Text = existingNode?.Config.WorkingDirectory ?? string.Empty
                };

                var validationText = new TextBlock
                {
                    Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xFC, 0xA5, 0xA5)),
                    TextWrapping = TextWrapping.Wrap,
                    Visibility = Visibility.Collapsed
                };

                var form = new StackPanel { Spacing = 8, Width = 440 };
                form.Children.Add(nameBox);
                form.Children.Add(portBox);
                form.Children.Add(categoryBox);
                form.Children.Add(healthPathBox);
                form.Children.Add(descriptionBox);
                form.Children.Add(browserLaunchCheck);
                form.Children.Add(startCommandBox);
                form.Children.Add(startArgsBox);
                form.Children.Add(workingDirBox);
                form.Children.Add(validationText);

                var scrollHost = new ScrollViewer
                {
                    Content = form,
                    MaxHeight = 460,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                };

                var dialog = new ContentDialog
                {
                    XamlRoot = XamlRoot,
                    RequestedTheme = ElementTheme.Dark,
                    Title = isEdit ? $"Edit {existingNode!.Name}" : "Add Loopback Service",
                    Content = scrollHost,
                    PrimaryButtonText = "Save",
                    SecondaryButtonText = isEdit ? "Delete" : string.Empty,
                    CloseButtonText = "Cancel",
                    DefaultButton = ContentDialogButton.Primary
                };

                ServiceEndpointConfig? savedConfig = null;
                dialog.PrimaryButtonClick += (_, args) =>
                {
                    string name = nameBox.Text.Trim();
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        validationText.Text = "Please enter a service name.";
                        validationText.Visibility = Visibility.Visible;
                        args.Cancel = true;
                        return;
                    }

                    if (!int.TryParse(portBox.Text.Trim(), out int port) || port < 1 || port > 65535)
                    {
                        validationText.Text = "Port must be an integer between 1 and 65535.";
                        validationText.Visibility = Visibility.Visible;
                        args.Cancel = true;
                        return;
                    }

                    string category = string.IsNullOrWhiteSpace(categoryBox.Text) ? "Tools" : categoryBox.Text.Trim();
                    string id = existingNode?.Id ?? $"custom-{port}-{Guid.NewGuid():N}"[..20];
                    string desc = string.IsNullOrWhiteSpace(descriptionBox.Text)
                        ? $"Custom loopback endpoint on :{port}"
                        : descriptionBox.Text.Trim();

                    savedConfig = new ServiceEndpointConfig(
                        Id: id,
                        Name: name,
                        Port: port,
                        Category: category,
                        HealthPath: ServiceEndpointConfig.NormalizeHealthPath(healthPathBox.Text),
                        Description: desc,
                        SupportsBrowserLaunch: browserLaunchCheck.IsChecked == true,
                        StartCommand: string.IsNullOrWhiteSpace(startCommandBox.Text) ? null : startCommandBox.Text.Trim(),
                        StartArguments: string.IsNullOrWhiteSpace(startArgsBox.Text) ? null : startArgsBox.Text.Trim(),
                        WorkingDirectory: string.IsNullOrWhiteSpace(workingDirBox.Text) ? null : workingDirBox.Text.Trim());
                };

                var outcome = await dialog.ShowAsync();
                if (outcome == ContentDialogResult.Primary && savedConfig is not null)
                {
                    ViewModel.SaveServiceConfig(savedConfig, existingNode?.Id);
                    ViewModel.SetActionFeedback($"Saved {savedConfig.Name} (:{savedConfig.Port}) to services.json.");
                    await RefreshNowAsync();
                }
                else if (outcome == ContentDialogResult.Secondary && existingNode is not null)
                {
                    if (ViewModel.DeleteServiceConfig(existingNode.Id))
                    {
                        ViewModel.SetActionFeedback($"Removed {existingNode.Name} from monitored services.");
                    }
                }
            }
            finally
            {
                _isDialogOpen = false;
            }
        }
    }
}
