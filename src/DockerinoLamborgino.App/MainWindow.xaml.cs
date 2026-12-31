using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using DockerinoLamborgino.Core;

namespace DockerinoLamborgino.App;

public partial class MainWindow : Window
{
    private const double ToolsColumnWidth = 310;
    private const double ProjectsColumnWidth = 300;
    private const double CollapsedProjectsColumnWidth = 42;
    private readonly SessionRegistry registry = new();
    private readonly ObservableCollection<SessionItem> sessions = [];
    private readonly ObservableCollection<ProjectConfiguration> projects = [];
    private readonly ObservableCollection<object> projectRows = [];
    private readonly IProjectConfigurationAdapter projectConfigurations;
    private readonly ProjectConfigurationService configurationService;
    private readonly DisplayOrderStore displayOrder;
    private readonly ProjectLayoutStore projectLayoutStore;
    private ProjectLayout? projectLayout;
    private readonly ApplicationOptionsStore applicationOptions = new();
    private readonly ObservableCollection<LaunchAction> displayedActions = [];
    private Point dragStart;
    private object? dragItem;
    private readonly LauncherWindow launcher;
    private bool exiting;
    private bool projectsColumnCollapsed;
    private bool projectToolsColumnCollapsed;

    public MainWindow()
    {
        var args = Environment.GetCommandLineArgs().Skip(1).ToArray();
        string? storage = null;
        bool launcherOnly = false;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--launcher-only" && !launcherOnly) launcherOnly = true;
            else if (args[i] == "--project-storage" && storage is null && i + 1 < args.Length &&
                     System.IO.Path.IsPathFullyQualified(args[i + 1])) storage = args[++i];
            else throw new ArgumentException("Usage: [--launcher-only] [--project-storage <absolute directory>]");
        }
        projectConfigurations = new CoreProjectConfigurationAdapter(storage);
        configurationService = new ProjectConfigurationService(storage);
        displayOrder = new DisplayOrderStore(configurationService.StorageDirectory);
        projectLayoutStore = new ProjectLayoutStore(configurationService.StorageDirectory);
        InitializeComponent();
        StateChanged += (_, _) => UpdateMaximizeButton();
        UpdateMaximizeButton();
        GitRepositoriesPanel.Initialize(new CoreGitRepositoryAdapter(projectConfigurations));
        launchOrchestrator = new LaunchOrchestrator(new WindowSessionFactory(this));
        commandServer = new LocalCommandServer(DispatchCommandAsync);
        commandServer.Start();
        SessionsList.ItemsSource = sessions;
        ProjectsList.ItemsSource = projectRows;
        RefreshProjects();
        launcher = new LauncherWindow();
        launcher.OpenRequested += ShowDashboard;
        launcher.ExitRequested += ExitApplication;
        launcher.StopActiveSessionsRequested += StopActiveSessionsFromLauncher;
        launcher.Show();
        if (launcherOnly) Loaded += (_, _) => Hide();
        Closing += (_, e) =>
        {
            if (!exiting)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            if ((registry.List().Any(s => s.State is SessionState.Starting or SessionState.Running or SessionState.Stopping) ||
                managedViews.Values.Any(v => v.State is TerminalSessionState.Starting or TerminalSessionState.Running) ||
                launchOrchestrator.List().Any(l => l.State == ManagedLaunchState.Running)) &&
                WarningDialog.Show(this, "Exiting will terminate running terminal sessions. Continue?",
                    "Exit dockerino-lamborgino") != MessageBoxResult.Yes)
            {
                e.Cancel = true;
                exiting = false;
            }
        };
        Closed += (_, _) =>
        {
            foreach (var item in sessions)
                if (managedViews.TryGetValue(item.Id, out var view)) view.Stop();
                else registry.Stop(item.Id);
            _ = commandServer.DisposeAsync();
            launcher.Close();
        };
    }

    private void FindProject_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Select one project directory" };
        if (dialog.ShowDialog(this) == true)
        {
            new ProjectManagerWindow(projectConfigurations, displayOrder, directory: dialog.FolderName) { Owner = this }.ShowDialog();
            RefreshProjects();
        }
    }

    private void ManageProjects_Click(object sender, RoutedEventArgs e)
    {
        var selectedProjectId = (ProjectsList.SelectedItem as ProjectConfiguration)?.Id;
        new ProjectManagerWindow(projectConfigurations, displayOrder, projectId: selectedProjectId) { Owner = this }.ShowDialog();
        RefreshProjects((ProjectsList.SelectedItem as ProjectConfiguration)?.Id);
    }

    private void RefreshProjects(Guid? preferredId = null)
    {
        var selectedId = preferredId ?? (ProjectsList.SelectedItem as ProjectConfiguration)?.Id;
        string? layoutError = null;
        var loaded = configurationService.List().Where(r => r.Project is not null && r.Issues.All(i => i.IsResourceAvailability))
            .Select(r => r.Project!).ToArray();
        projects.Clear();
        foreach (var project in loaded) projects.Add(project);
        try { projectLayout = projectLayoutStore.Read(loaded.Select(p => p.Id)); }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            projectLayout = null;
            layoutError = $"Could not load project layout: {ex.Message}";
        }
        if (preferredId is Guid requested && projectLayout?.Entries.OfType<ProjectLayoutFolder>()
                .FirstOrDefault(f => !f.IsExpanded && f.Projects.Contains(requested)) is { } containingFolder)
            ChangeLayout(layout => layout.SetExpanded(containingFolder.Id, true));
        RebuildProjectRows(selectedId);
        UpdateProjectDetails();
        if (layoutError is not null) StatusText.Text = layoutError;
    }

    private void ProjectsList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (ProjectsList.SelectedItem is ProjectFolderRow)
        {
            ProjectsList.SelectedItem = e.RemovedItems.OfType<ProjectConfiguration>().FirstOrDefault();
            return;
        }
        if (ProjectsList.SelectedItem is ProjectConfiguration)
            projectToolsColumnCollapsed = false;
        UpdateProjectDetails();
    }

    private void ProjectRow_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ProjectConfiguration project } row)
            row.Margin = projectRows.OfType<ProjectFolderRow>().Any(f => f.ProjectIds.Contains(project.Id))
                ? new Thickness(20, 0, 0, 0) : new Thickness(0);
    }

    private void FolderOptions_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { DataContext: ProjectFolderRow folder } button) return;
        var menu = new System.Windows.Controls.ContextMenu { PlacementTarget = button };
        var rename = new System.Windows.Controls.MenuItem { Header = "Rename folder" };
        rename.Click += (_, _) =>
        {
            var name = FolderNameDialog.Show(this, "Rename folder", folder.Name);
            if (name is not null) RenameFolder(folder.Id, name);
        };
        var delete = new System.Windows.Controls.MenuItem { Header = "Delete folder" };
        delete.Click += (_, _) =>
        {
            if (WarningDialog.Show(this, "Delete this folder? Its projects will remain in the project list.",
                    "Delete folder") == MessageBoxResult.Yes)
                DeleteFolder(folder.Id);
        };
        menu.Items.Add(rename);
        menu.Items.Add(delete);
        menu.IsOpen = true;
        e.Handled = true;
    }

    private void CreateFolder_Click(object sender, RoutedEventArgs e)
    {
        var name = FolderNameDialog.Show(this, "Create folder");
        if (name is not null) CreateFolder(name);
    }

    private void ToggleFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ProjectFolderRow folder })
            SetFolderExpanded(folder.Id, !folder.Expanded);
        e.Handled = true;
    }

    private void ProjectsList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is System.Windows.Controls.TextBlock { Tag: ProjectConfiguration }) return;
        if (e.OriginalSource is DependencyObject quickLaunchSource &&
            System.Windows.Controls.ItemsControl.ContainerFromElement(ProjectsList, quickLaunchSource) is System.Windows.Controls.ListBoxItem &&
            FindAncestor<System.Windows.Controls.Button>(quickLaunchSource) is { DataContext: LaunchAction }) return;
        if (e.OriginalSource is not DependencyObject source ||
            System.Windows.Controls.ItemsControl.ContainerFromElement(ProjectsList, source) is not System.Windows.Controls.ListBoxItem item ||
            !item.IsSelected) return;

        if (projectToolsColumnCollapsed)
        {
            projectToolsColumnCollapsed = false;
            UpdateColumns();
        }
        else
            ProjectsList.SelectedItem = null;
        e.Handled = true;
    }

    private void UpdateProjectDetails()
    {
        var project = ProjectsList.SelectedItem as ProjectConfiguration;
        SelectedProjectName.Text = project?.Name ?? "Select a project";
        SelectedProjectPath.Text = project?.Directory ?? "";
        EditProjectButton.IsEnabled = project is not null;
        GitRepositoriesPanel.SetProject(project);
        displayedActions.Clear();
        if (project is not null)
        {
            var diagnostics = configurationService.Get(project.Id).Issues;
            if (diagnostics.Count > 0)
                StatusText.Text = string.Join(Environment.NewLine, diagnostics.Select(i => $"{i.Path}: {i.Message}"));
            else
                StatusText.Text = "";
            IReadOnlyList<LaunchAction> ordered = project.Actions;
            try { ordered = DisplayOrderStore.Apply(project.Actions, displayOrder.Read(project.Id), a => a.Id); }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            { StatusText.Text = $"Could not load launch order: {ex.Message}"; }
            foreach (var action in ordered) displayedActions.Add(action);
        }
        LaunchActionsList.ItemsSource = displayedActions;
        NoActionsText.Visibility = project is null || project.Actions.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        LaunchDescription.Text = project is null ? "" : $"{project.Actions.Count} launch action(s) configured.";
        if (project is null) StatusText.Text = "Choose a project to see its tools.";
        UpdateColumns();
    }

    private void UpdateStatusIndicators()
    {
        bool HasError(IEnumerable<SessionItem> items) =>
            items.Any(item => item.State == TerminalSessionState.Failed || item.LaunchError is not null);
        bool IsLoading(IEnumerable<SessionItem> items) =>
            items.Any(item => item.State == TerminalSessionState.Starting);
        bool IsRunning(IEnumerable<SessionItem> items) =>
            items.Any(item => item.State == TerminalSessionState.Running);

        foreach (var item in sessions)
        {
            var container = SessionsList.ItemContainerGenerator.ContainerFromItem(item) as System.Windows.Controls.ListBoxItem;
            if (container is null || FindVisualChild(container, "SessionStatusIndicator") is not { } indicator)
                continue;
            SetIndicator(indicator,
                item.State == TerminalSessionState.Failed || item.LaunchError is not null,
                item.State == TerminalSessionState.Starting,
                isRunning: false);
        }

        foreach (var project in projects)
        {
            var container = ProjectsList.ItemContainerGenerator.ContainerFromItem(project) as System.Windows.Controls.ListBoxItem;
            if (container is null || FindVisualChild(container, "ProjectStatusIndicator") is not { } indicator)
                continue;
            var associated = sessions.Where(item => item.ProjectId == project.Id);
            SetIndicator(indicator, HasError(associated), IsLoading(associated), IsRunning(associated));
        }

        foreach (var folder in projectRows.OfType<ProjectFolderRow>())
        {
            var container = ProjectsList.ItemContainerGenerator.ContainerFromItem(folder) as System.Windows.Controls.ListBoxItem;
            if (container is null || FindVisualChild(container, "FolderStatusIndicator") is not { } indicator)
                continue;
            var associated = sessions.Where(item => item.ProjectId is Guid id && folder.ProjectIds.Contains(id));
            SetIndicator(indicator, HasError(associated), IsLoading(associated), IsRunning(associated));
        }

        launcher.SetTerminalStatus(HasError(sessions), IsLoading(sessions));
        launcher.SetHasActiveSessions(IsLoading(sessions) || IsRunning(sessions));
    }

    private async void StopActiveSessionsFromLauncher()
    {
        bool IsActive(SessionItem item) =>
            item.State is TerminalSessionState.Starting or TerminalSessionState.Running;
        var targetCount = sessions.Count(IsActive);
        if (targetCount == 0) return;
        if (WarningDialog.Show(this,
                $"Stop and close {targetCount} active terminal session(s)?",
                "Stop active terminals") != MessageBoxResult.Yes)
            return;

        var targets = sessions.Where(IsActive).ToArray();
        foreach (var item in targets)
            if (sessions.Contains(item) && IsActive(item))
                await CloseSessionTabAsync(item);
    }

    private static System.Windows.Controls.TextBlock? FindVisualChild(DependencyObject parent, string name)
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is System.Windows.Controls.TextBlock textBlock && textBlock.Name == name)
                return textBlock;
            if (FindVisualChild(child, name) is { } nested)
                return nested;
        }
        return null;
    }

    private static void SetIndicator(System.Windows.Controls.TextBlock indicator, bool hasError, bool isLoading,
        bool isRunning)
    {
        if (!hasError && !isLoading && !isRunning)
        {
            indicator.Visibility = Visibility.Collapsed;
            indicator.ToolTip = null;
            System.Windows.Automation.AutomationProperties.SetName(indicator, "Terminal status: normal");
            return;
        }

        var (color, label) = hasError
            ? ("#FFFF7777", "Error")
            : isLoading
                ? ("#FFFFD166", "Loading")
                : ("#FF70D88A", "Running");
        indicator.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter()
            .ConvertFromString(color)!;
        indicator.ToolTip = $"Terminal status: {label.ToLowerInvariant()}";
        indicator.Visibility = Visibility.Visible;
        System.Windows.Automation.AutomationProperties.SetName(indicator, $"Terminal status: {label}");
    }

    private void RefreshStatusIndicators()
    {
        SessionsList.Items.Refresh();
        ProjectsList.Items.Refresh();
        UpdateStatusIndicators();
    }

    private void StatusIndicator_Loaded(object sender, RoutedEventArgs e) => UpdateStatusIndicators();

    private void OrderHandle_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: not null } handle) return;
        dragStart = e.GetPosition(this);
        dragItem = handle.Tag;
        handle.CaptureMouse();
        e.Handled = true;
    }

    private void OrderHandle_MouseMove(object sender, MouseEventArgs e)
    {
        if (sender is not FrameworkElement handle || dragItem is null) return;
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            dragItem = null;
            handle.ReleaseMouseCapture();
            return;
        }
        var point = e.GetPosition(this);
        if (Math.Abs(point.X - dragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(point.Y - dragStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        var item = dragItem;
        dragItem = null;
        handle.ReleaseMouseCapture();
        DragDrop.DoDragDrop(handle, item, DragDropEffects.Move);
    }

    private void OrderHandle_MouseUp(object sender, MouseButtonEventArgs e)
    {
        dragItem = null;
        if (sender is FrameworkElement handle) handle.ReleaseMouseCapture();
        e.Handled = true;
    }

    private void Order_DragOver(object sender, DragEventArgs e)
    {
        bool valid = sender == ProjectsList && (e.Data.GetDataPresent(typeof(ProjectConfiguration)) ||
            e.Data.GetDataPresent(typeof(ProjectFolderRow))) ||
            sender == LaunchActionsList && e.Data.GetDataPresent(typeof(LaunchAction));
        e.Effects = valid ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private static int DropIndex(System.Windows.Controls.ItemsControl list, DragEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source ||
            System.Windows.Controls.ItemsControl.ContainerFromElement(list, source) is not FrameworkElement container)
            return list.Items.Count;
        var index = list.ItemContainerGenerator.IndexFromContainer(container);
        return index < 0 ? list.Items.Count : index + (e.GetPosition(container).Y >= container.ActualHeight / 2 ? 1 : 0);
    }

    private void Projects_Drop(object sender, DragEventArgs e)
    {
        var project = e.Data.GetData(typeof(ProjectConfiguration)) as ProjectConfiguration;
        var folder = e.Data.GetData(typeof(ProjectFolderRow)) as ProjectFolderRow;
        if (project is null && folder is null) return;
        var container = e.OriginalSource is DependencyObject source
            ? System.Windows.Controls.ItemsControl.ContainerFromElement(ProjectsList, source) as System.Windows.Controls.ListBoxItem
            : null;
        var target = container?.DataContext;
        var point = container is null ? default : e.GetPosition(container);
        bool after = container is not null && point.Y >= container.ActualHeight / 2;
        if (project is not null && target is ProjectFolderRow destination &&
            point.Y >= container!.ActualHeight * .25 && point.Y < container.ActualHeight * .75)
        {
            MoveProjectToFolder(project.Id, destination.Id, null, false);
        }
        else if (target is ProjectConfiguration targetProject &&
                 projectRows.OfType<ProjectFolderRow>().FirstOrDefault(f => f.ProjectIds.Contains(targetProject.Id)) is { } parent &&
                 project is not null && point.X >= 20)
            MoveProjectToFolder(project.Id, parent.Id, targetProject.Id, after);
        else
        {
            Guid? anchorId = target switch
            {
                ProjectFolderRow f => f.Id,
                ProjectConfiguration p => projectRows.OfType<ProjectFolderRow>()
                    .FirstOrDefault(f => f.ProjectIds.Contains(p.Id))?.Id ?? p.Id,
                _ => null
            };
            if (project is not null) MoveProjectToRoot(project.Id, anchorId, after);
            else if (folder is not null) MoveFolderToRoot(folder.Id, anchorId, after);
        }
        e.Handled = true;
    }

    private void Actions_Drop(object sender, DragEventArgs e)
    {
        if (ProjectsList.SelectedItem is not ProjectConfiguration project ||
            e.Data.GetData(typeof(LaunchAction)) is not LaunchAction item) return;
        var reordered = displayedActions.ToList();
        if (!DisplayOrderStore.Move(reordered, item, DropIndex(LaunchActionsList, e))) return;
        try
        {
            displayOrder.Save(reordered.Select(a => a.Id).ToArray(), project.Id);
            displayedActions.Move(displayedActions.IndexOf(item), reordered.IndexOf(item));
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        { StatusText.Text = $"Could not save launch order: {ex.Message}"; }
        e.Handled = true;
    }

    private void NewSession_Click(object sender, RoutedEventArgs e)
    {
        string workingDirectory;
        try
        {
            workingDirectory = applicationOptions.GetAvailableTerminalWorkingDirectory();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or
                                   InvalidOperationException or System.IO.IOException or
                                   System.Text.Json.JsonException or ArgumentException or NotSupportedException)
        {
            StatusText.Text = $"Could not open a new terminal: {ex.Message}";
            return;
        }

        var view = new TerminalSessionView(ReadTerminalAppearance()) { Visibility = Visibility.Collapsed };
        view.WorkingDirectory = workingDirectory;
        TerminalHost.Children.Add(view);
        Guid? sessionId = null;
        var pending = new List<TerminalSessionState>();
        void Report(TerminalSessionState state)
        {
            if (state is TerminalSessionState.Starting or TerminalSessionState.Stopped) return;
            if (sessionId is null) { pending.Add(state); return; }
            var mapped = state switch
            {
                TerminalSessionState.Running => SessionState.Running,
                TerminalSessionState.Exited => SessionState.Exited,
                _ => SessionState.Failed
            };
            registry.ReportState(sessionId.Value, mapped, mapped == SessionState.Failed ? view.Status : null);
        }
        view.StateChanged += Report;
        var info = registry.Open(null, new ViewSession(view));
        sessionOutput.TryAdd(info.Id, view.OutputHistory);
        sessionId = info.Id;
        foreach (var state in pending) Report(state);
        var item = new SessionItem(info.Id, $"Terminal {sessions.Count + 1}", view);
        item.ProjectId = null;
        item.Status = view.Status;
        item.State = view.State;
        sessions.Add(item);
        view.StateChanged += state =>
        {
            item.State = state;
            RefreshStatusIndicators();
        };
        view.StatusChanged += status =>
        {
            item.Status = status;
            RefreshStatusIndicators();
            if (SessionsList.SelectedItem == item) StatusText.Text = status;
        };
        SessionsList.SelectedItem = item;
        UpdateStatusIndicators();
        ShowTerminalPanel();
    }

    private TerminalAppearance ReadTerminalAppearance()
    {
        try
        {
            var result = applicationOptions.GetTerminalAppearance(TerminalAppearanceFonts.IsInstalled);
            TerminalAppearanceWarning.Text = string.Join(" ", result.Warnings);
            return result.Appearance;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or
                                   InvalidOperationException or System.IO.IOException or
                                   System.Text.Json.JsonException or ArgumentException or NotSupportedException)
        {
            TerminalAppearanceWarning.Text = $"Could not read terminal appearance; using Oscuro suave: {ex.Message}";
            return TerminalAppearance.SoftDark;
        }
    }

    private void SessionsList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        var selected = SessionsList.SelectedItem as SessionItem;
        foreach (var item in sessions)
            item.View.Visibility = item == selected ? Visibility.Visible : Visibility.Collapsed;
        if (selected is null) return;
        if (registry.List().Any(s => s.Id == selected.Id))
            registry.Select(selected.Id);
        StatusText.Text = selected.View.Status;
    }

    private void RunAction_Click(object sender, RoutedEventArgs e)
    {
        if (ProjectsList.SelectedItem is not ProjectConfiguration project ||
            (sender as System.Windows.Controls.Button)?.Tag is not LaunchAction action) return;
        try
        {
            var launch = StartLaunch(project.Id, action.Id);
            StatusText.Text = $"Launch {action.Name} started.";
            ShowTerminalPanel();
        }
        catch (Exception ex) { StatusText.Text = ex.Message; }
    }

    private void QuickLaunch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { DataContext: LaunchAction action } button ||
            FindAncestor<System.Windows.Controls.ListBoxItem>(button) is not { DataContext: ProjectConfiguration project }) return;
        try
        {
            StartLaunch(project.Id, action.Id);
            StatusText.Text = $"Launch {action.Name} started.";
            ShowTerminalPanel();
        }
        catch (Exception ex) { StatusText.Text = ex.Message; }
        e.Handled = true;
    }

    private static T? FindAncestor<T>(DependencyObject element) where T : DependencyObject
    {
        for (var current = element; current is not null; current = System.Windows.Media.VisualTreeHelper.GetParent(current))
            if (current is T ancestor) return ancestor;
        return null;
    }

    private void LaunchActionButton_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button button || button.Tag is not LaunchAction action) return;
        try
        {
            button.Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter()
                .ConvertFromString(action.Color)!;
        }
        catch (FormatException) { button.Background = System.Windows.Media.Brushes.DarkSlateGray; }
    }

    private void QuickLaunchButton_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button button || button.DataContext is not LaunchAction action) return;
        try
        {
            button.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter()
                .ConvertFromString(action.Color)!;
        }
        catch (FormatException) { button.Foreground = System.Windows.Media.Brushes.DarkSlateGray; }
    }

    private async void CloseSessionTab_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as System.Windows.Controls.Button)?.Tag is not SessionItem item) return;
        await CloseSessionTabAsync(item);
    }

    private async void CloseAllSessionTabs_Click(object sender, RoutedEventArgs e)
    {
        var targets = sessions.ToArray();
        if (targets.Length == 0) return;
        if (targets.Any(item => item.View.State is null or TerminalSessionState.Starting or TerminalSessionState.Running) &&
            WarningDialog.Show(this, "Closing all terminal tabs will interrupt running terminal sessions. Continue?",
                "Close all terminals") != MessageBoxResult.Yes)
            return;

        CloseAllTerminalsButton.IsEnabled = false;
        try
        {
            foreach (var item in targets)
                if (sessions.Contains(item)) await CloseSessionTabAsync(item);
        }
        finally { CloseAllTerminalsButton.IsEnabled = true; }
    }

    private async Task CloseSessionTabAsync(SessionItem item)
    {
        var wasSelected = SessionsList.SelectedItem == item;
        if (managedViews.ContainsKey(item.Id))
        {
            try { await launchOrchestrator.StopSessionAsync(item.Id); }
            catch (Exception ex) { StatusText.Text = ex.Message; }
            managedViews.Remove(item.Id);
        }
        else
        {
            var result = registry.Stop(item.Id);
            if (result.Error is not null) StatusText.Text = result.Error;
        }
        sessions.Remove(item);
        TerminalHost.Children.Remove(item.View);
        RefreshStatusIndicators();
        if (wasSelected) SessionsList.SelectedItem = sessions.LastOrDefault();
        UpdateTerminalPanel();
    }

    private void UpdateTerminalPanel()
    {
        UpdateColumns();
    }

    private void UpdateColumns()
    {
        var hasSessions = sessions.Count > 0;
        var hasProject = ProjectsList.SelectedItem is ProjectConfiguration;
        ProjectsColumn.Width = new GridLength(projectsColumnCollapsed
            ? CollapsedProjectsColumnWidth
            : ProjectsColumnWidth);
        ProjectsColumnContent.Visibility = projectsColumnCollapsed ? Visibility.Collapsed : Visibility.Visible;
        ExpandProjectsButton.Visibility = projectsColumnCollapsed ? Visibility.Visible : Visibility.Collapsed;
        ProjectsColumnSurface.Padding = projectsColumnCollapsed ? new Thickness(5) : new Thickness(14);
        ProjectToolsColumn.Width = hasProject && !projectToolsColumnCollapsed
            ? new GridLength(ToolsColumnWidth)
            : new GridLength(0);
        TerminalColumn.Width = hasSessions ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        TerminalPanel.Visibility = hasSessions ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ToggleProjectsColumn_Click(object sender, RoutedEventArgs e)
    {
        projectsColumnCollapsed = !projectsColumnCollapsed;
        UpdateColumns();
    }

    private void ToggleProjectTools_Click(object sender, RoutedEventArgs e)
    {
        projectToolsColumnCollapsed = !projectToolsColumnCollapsed;
        UpdateColumns();
    }

    private void ShowTerminalPanel() => UpdateColumns();

    private void ShowDashboard()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        exiting = true;
        Close();
    }

    private void Hide_Click(object sender, RoutedEventArgs e) => Hide();
    private void ApplicationOptions_Click(object sender, RoutedEventArgs e) =>
        new ApplicationOptionsWindow { Owner = this }.ShowDialog();

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void UpdateMaximizeButton()
    {
        bool isMaximized = WindowState == WindowState.Maximized;
        MaximizeButton.Content = isMaximized ? "❐" : "□";
        MaximizeButton.ToolTip = isMaximized ? "Restore" : "Maximize";
        System.Windows.Automation.AutomationProperties.SetName(
            MaximizeButton, isMaximized ? "Restore dashboard" : "Maximize dashboard");
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source &&
            FindAncestor<System.Windows.Controls.Button>(source) is not null) return;
        if (e.ClickCount == 2)
        {
            Maximize_Click(sender, e);
            e.Handled = true;
            return;
        }
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private sealed class ViewSession(TerminalSessionView view) : ISession
    {
        public void Start() => view.Start();
        public void Stop() => view.Stop();
    }

    private sealed class SessionItem(Guid id, string name, TerminalSessionView view)
    {
        public Guid Id { get; } = id;
        public TerminalSessionView View { get; } = view;
        public string Name { get; } = name;
        public string Status { get; set; } = "Starting";
        public Guid? ProjectId { get; set; }
        public TerminalSessionState? State { get; set; }
        public string? LaunchError { get; set; }
    }
}
