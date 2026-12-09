namespace Atc.Dsc.Configurations.Cli.Tui;

/// <summary>
/// Main TUI window with a two-panel split layout: profile list (left)
/// and detail view (right), plus a status bar at the bottom.
/// </summary>
[SuppressMessage("Reliability", "CA2213:Disposable fields should be disposed", Justification = "Terminal.Gui manages child view disposal")]
[SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "Terminal.Gui manages view lifecycle")]
public sealed class MainWindow : Window
{
    private readonly IProfileRepository repository;
    private readonly IProfileParser parser;
    private readonly IDscClient dscClient;
    private readonly IApplication app;
    private readonly EnvironmentInfo envInfo;
    private readonly IExecutionHistoryService historyService;
    private readonly ExtensionLoader extensionLoader;
    private readonly WinGetClient winGetClient = new();

    private static readonly string[] DetailTabLabels = ["Overview", "Resources", "Extensions", "Raw YAML"];

    private readonly ListView profileList;
    private readonly DetailTabBarView detailTabBar;
    private readonly View detailContent;
    private readonly TopTabBarView topTabBar;
    private readonly ColoredOutputView overviewText;
    private readonly ColoredOutputView resourcesText;
    private readonly ColoredOutputView extensionsText;
    private readonly ColoredOutputView rawYamlText;
    private readonly TextField filterField;
    private readonly ActionHintsView actionHints;
    private readonly LoadingSpinnerView spinner;
    private readonly ColoredOutputView executionLogView;
    private readonly ColoredOutputView environmentView;
    private readonly View profilesPage;

    private readonly ObservableCollection<string> profileDisplayNames = [];
    private readonly List<ProfileSummary> allProfileSummaries = [];
    private readonly List<int> filteredIndices = [];

    private int activeTopTab;
    private int activeDetailTab;
    private View? mountedDetailView;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    /// <param name="app">the Terminal.Gui application instance.</param>
    /// <param name="repository">the profile repository.</param>
    /// <param name="parser">the profile parser.</param>
    /// <param name="dscClient">the DSC client.</param>
    /// <param name="envInfo">the current environment info.</param>
    /// <param name="historyService">the execution history service.</param>
    public MainWindow(
        IApplication app,
        IProfileRepository repository,
        IProfileParser parser,
        IDscClient dscClient,
        EnvironmentInfo envInfo,
        IExecutionHistoryService historyService)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(dscClient);
        ArgumentNullException.ThrowIfNull(envInfo);
        ArgumentNullException.ThrowIfNull(historyService);

        this.app = app;
        this.repository = repository;
        this.parser = parser;
        this.dscClient = dscClient;
        this.envInfo = envInfo;
        this.historyService = historyService;
        extensionLoader = new ExtensionLoader(repository);

        Title = "atc-dsc - DSCv3 Configuration Manager";

        profileList = CreateProfileList();
        filterField = CreateFilterField();
        overviewText = CreateOverviewView();
        resourcesText = new ColoredOutputView
        {
            X = 0, Y = 0, Width = Dim.Fill(), Height = Dim.Fill(), CanFocus = false,
        };
        extensionsText = CreateScrollableLineView();
        rawYamlText = CreateScrollableLineView();
        detailTabBar = CreateDetailTabBar();
        detailContent = CreateDetailContent();

        spinner = new LoadingSpinnerView(app)
        {
            X = 1,
            Y = Pos.AnchorEnd(1),
            Width = Dim.Fill(),
            Height = 1,
        };

        var leftPanel = CreateLeftPanel();
        var rightPanel = CreateRightPanel(leftPanel);
        profilesPage = CreateProfilesPage(leftPanel, rightPanel);
        executionLogView = CreateExecutionLogView();
        environmentView = CreateEnvironmentView();
        topTabBar = CreateTopTabBar();
        actionHints = CreateActionHints();

        SetupPageLayout();
        Add(topTabBar, profilesPage, executionLogView, environmentView, actionHints);
        SwitchTopTab(0);
        AddKeyBindings();

        // Load profiles once the UI is ready. Initial focus belongs on the profile
        // list (set by SwitchTopTab(0)); we re-assert it here because Terminal.Gui's
        // internal init pass can shift focus during layout.
        Initialized += (_, _) =>
        {
            SwitchDetailTab(0);
            profileList.SetFocus();
            _ = RunGuardedAsync(LoadProfilesAsync);
        };
    }

    private ListView CreateProfileList()
    {
        var list = new ListView
        {
            X = 0,
            Y = 1,
            Width = Dim.Fill(),
            Height = Dim.Fill(),
            ShowMarks = true,
            MarkMultiple = true,
            CanFocus = true,
        };

        list.SetScheme(DarkTheme.CreateListScheme());

        list.ValueChanged += OnProfileSelectionChanged;

        list.KeyDown += (_, key) =>
        {
            if (key == Key.CursorLeft || key == Key.CursorRight ||
                (key == Key.CursorDown && list.SelectedItem == profileDisplayNames.Count - 1) ||
                (key == Key.CursorUp && list.SelectedItem == 0))
            {
                key.Handled = true;
            }
            else if (key == Key.Space)
            {
                list.MarkUnmarkSelectedItem();
                UpdateActionHints();
                key.Handled = true;
            }
        };

        return list;
    }

    private TextField CreateFilterField()
    {
        var field = new TextField
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = 1,
            Text = string.Empty,
        };

        field.TextChanged += (_, _) => ApplyFilter();
        return field;
    }

    private static ColoredOutputView CreateOverviewView()
        => new()
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill(),
            CanFocus = false,
        };

    private void SetupPageLayout()
    {
        profilesPage.Y = 1;
        profilesPage.Height = Dim.Fill(1);
        executionLogView.Y = 1;
        executionLogView.Height = Dim.Fill(1);
        environmentView.Y = 1;
        environmentView.Height = Dim.Fill(1);
    }

    private FrameView CreateLeftPanel()
    {
        var leftPanel = new FrameView
        {
            Title = "Profiles",
            X = 0,
            Y = 0,
            Width = Dim.Percent(20),
            Height = Dim.Fill(),
        };

        leftPanel.Add(filterField, profileList);
        return leftPanel;
    }

    private static ColoredOutputView CreateScrollableLineView() => new()
    {
        X = 0,
        Y = 0,
        Width = Dim.Fill(),
        Height = Dim.Fill(),
        CanFocus = false,
    };

    private static void PopulateLineView(
        ColoredOutputView view,
        string text)
    {
        view.Clear();

        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        foreach (var line in text.Split('\n'))
        {
            view.AppendLine(line.TrimEnd('\r'), DarkTheme.Default);
        }
    }

    private DetailTabBarView CreateDetailTabBar()
    {
        var bar = new DetailTabBarView(DetailTabLabels)
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = 1,
        };

        bar.TabClicked = SwitchDetailTab;
        return bar;
    }

    private View CreateDetailContent()
        => new()
        {
            X = 0,
            Y = 2,
            Width = Dim.Fill(),
            Height = Dim.Fill(1),
            CanFocus = true,
        };

    private ColoredOutputView ResolveDetailView(int index) => index switch
    {
        0 => overviewText,
        1 => resourcesText,
        2 => extensionsText,
        _ => rawYamlText,
    };

    private View CreateRightPanel(View leftPanel)
    {
        var rightPanel = new View
        {
            X = Pos.Right(leftPanel),
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill(),
            CanFocus = true,
        };

        rightPanel.Add(detailTabBar, detailContent, spinner);
        return rightPanel;
    }

    private static View CreateProfilesPage(
        View leftPanel,
        View rightPanel)
    {
        var page = new View
        {
            X = 0,
            Width = Dim.Fill(),
            CanFocus = true,
        };

        page.Add(leftPanel, rightPanel);
        return page;
    }

    private ColoredOutputView CreateExecutionLogView()
    {
        var view = new ColoredOutputView
        {
            X = 0,
            Width = Dim.Fill(),
            CanFocus = true,
        };

        var history = historyService.GetAll();
        if (history.Count == 0)
        {
            view.AppendLine("No executions yet.", DarkTheme.Dim);
            return view;
        }

        PopulateLogFromHistory(view, history);
        return view;
    }

    private static void PopulateLogFromHistory(
        ColoredOutputView view,
        IReadOnlyList<HistoryEntry> history)
    {
        foreach (var entry in history)
        {
            var modeLabel = entry.Mode == ExecutionMode.Test ? "TEST" : "APPLY";
            var statusAttr = entry.Success ? DarkTheme.Green : DarkTheme.Red;
            var statusLabel = entry.Success ? "PASS" : "FAIL";
            var ts = entry.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

            view.AppendLine(
                $"  {ts}  {entry.ProfileName,-35} {modeLabel,-6} {statusLabel}  ({entry.DurationSeconds:F1}s)",
                statusAttr);
        }
    }

    private ColoredOutputView CreateEnvironmentView()
    {
        var view = new ColoredOutputView
        {
            X = 0,
            Width = Dim.Fill(),
            CanFocus = true,
        };

        PopulateEnvironmentView(view);
        return view;
    }

    private void PopulateEnvironmentView(ColoredOutputView view)
    {
        view.Clear();

        view.AppendLine("Environment", DarkTheme.Header);
        view.AppendLine(new string('\u2500', 40), DarkTheme.Dim);
        view.AppendLine(string.Empty, DarkTheme.Default);

        var adminLabel = envInfo.IsAdmin ? "Yes" : "No";
        var adminAttr = envInfo.IsAdmin ? DarkTheme.Green : DarkTheme.Yellow;
        view.AppendLine($"  Admin:           {adminLabel}", adminAttr);

        var dscLabel = envInfo.DscCliAvailable
            ? envInfo.DscCliVersion ?? "available"
            : "not found";
        var dscAttr = envInfo.DscCliAvailable ? DarkTheme.Green : DarkTheme.Red;
        view.AppendLine($"  DSC CLI:         {dscLabel}", dscAttr);

        var winGetLabel = envInfo.WinGetAvailable
            ? envInfo.WinGetVersion ?? "available"
            : "not found";
        var winGetAttr = envInfo.WinGetAvailable ? DarkTheme.Green : DarkTheme.Red;
        view.AppendLine($"  WinGet:          {winGetLabel}", winGetAttr);

        view.AppendLine(
            $"  OS:              {Environment.OSVersion}",
            DarkTheme.Default);
        view.AppendLine(
            $"  .NET Runtime:    {Environment.Version}",
            DarkTheme.Default);
        view.AppendLine(string.Empty, DarkTheme.Default);
    }

    private static TopTabBarView CreateTopTabBar()
        => new(["Profiles/Configurations", "Execution Log", "Environment"])
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = 1,
        };

    private void SwitchTopTab(int index)
    {
        activeTopTab = index;

        profilesPage.Visible = index == 0;
        executionLogView.Visible = index == 1;
        environmentView.Visible = index == 2;

        topTabBar.SetActive(index);
        UpdateActionHints();

        if (index == 0)
        {
            profileList.SetFocus();
        }
    }

    private ActionHintsView CreateActionHints()
    {
        var view = new ActionHintsView
        {
            X = 0,
            Y = Pos.AnchorEnd(1),
            Width = Dim.Fill(),
            Height = 1,
        };

        view.SetHints(BuildActionHints());
        return view;
    }

    private async Task LoadProfilesAsync()
    {
        spinner.Label = "Loading profiles...";
        spinner.Start();

        try
        {
            var summaries = await repository.ListProfilesAsync();
            allProfileSummaries.Clear();
            allProfileSummaries.AddRange(summaries);

            filteredIndices.Clear();
            profileDisplayNames.Clear();

            for (var i = 0; i < summaries.Count; i++)
            {
                profileDisplayNames.Add(StripConfigurationSuffix(summaries[i].Name));
                filteredIndices.Add(i);
            }

            await profileList.SetSourceAsync(profileDisplayNames);

            if (summaries.Count > 0)
            {
                profileList.SelectedItem = 0;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            overviewText.Clear();
            overviewText.AppendLine($"Error loading profiles: {ex.Message}", DarkTheme.Red);
        }
        finally
        {
            spinner.Stop();
        }
    }

    private void AddKeyBindings()
    {
        profileList.KeyDown += HandleTabSwitchKey;
        detailContent.KeyDown += HandleTabSwitchKey;

        app.Keyboard.KeyDown += (_, key) =>
        {
            if (app.TopRunnableView != this)
            {
                return;
            }

            if (key == Key.Esc)
            {
                if (filterField.HasFocus)
                {
                    profileList.SetFocus();
                }
                else
                {
                    ConfirmQuit();
                }

                key.Handled = true;
                return;
            }

            if (filterField.HasFocus)
            {
                return;
            }

            HandleNonFilterKey(key);
        };
    }

    private void HandleTabSwitchKey(
        object? sender,
        Key key)
    {
        if (key == Key.Tab && IsProfilesTabActive())
        {
            HandleTabKey();
            key.Handled = true;
        }
    }

    private void HandleNonFilterKey(Key key)
    {
        if (key == Key.D1 || key == Key.D2 || key == Key.D3)
        {
            HandleTopTabKey(key);
            key.Handled = true;
        }
        else if (key == Key.Q)
        {
            ConfirmQuit();
            key.Handled = true;
        }
        else if (IsProfilesTabActive())
        {
            HandleProfilesKey(key);
        }
    }

    private void HandleProfilesKey(Key key)
    {
        if (key == Key.H)
        {
            FocusLeftPane();
            key.Handled = true;
        }
        else if (key == Key.L)
        {
            FocusRightPane();
            key.Handled = true;
        }
        else if ((key == Key.CursorLeft || key.IsCharacter('[')) && !profileList.HasFocus)
        {
            SwitchDetailTab((activeDetailTab - 1 + DetailTabLabels.Length) % DetailTabLabels.Length);
            key.Handled = true;
        }
        else if ((key == Key.CursorRight || key.IsCharacter(']')) && !profileList.HasFocus)
        {
            SwitchDetailTab((activeDetailTab + 1) % DetailTabLabels.Length);
            key.Handled = true;
        }
        else if (key == Key.J || key == Key.CursorDown)
        {
            HandleJKey();
            key.Handled = true;
        }
        else if (key == Key.K || key == Key.CursorUp)
        {
            HandleKKey();
            key.Handled = true;
        }
        else if (key == Key.G && !profileList.HasFocus)
        {
            HandleScrollToTop();
            key.Handled = true;
        }
        else if (key == Key.G.WithShift && !profileList.HasFocus)
        {
            HandleScrollToBottom();
            key.Handled = true;
        }
        else
        {
            HandleActionKeys(key);
        }
    }

    private void FocusLeftPane()
        => profileList.SetFocus();

    private void FocusRightPane()
        => detailContent.SetFocus();

    private void HandleTopTabKey(Key key)
    {
        var index = key == Key.D1 ? 0 : key == Key.D2 ? 1 : 2;
        SwitchTopTab(index);
    }

    private bool IsProfilesTabActive()
        => activeTopTab == 0;

    private void HandleTabKey()
    {
        if (profileList.HasFocus)
        {
            FocusRightPane();
        }
        else
        {
            FocusLeftPane();
        }
    }

    private void HandleJKey()
    {
        if (profileList.HasFocus)
        {
            profileList.MoveDown();
        }
        else
        {
            ActiveDetailView().Scroll(1);
        }
    }

    private void HandleKKey()
    {
        if (profileList.HasFocus)
        {
            profileList.MoveUp();
        }
        else
        {
            ActiveDetailView().Scroll(-1);
        }
    }

    private void HandleScrollToTop()
        => ActiveDetailView().ScrollToTop();

    private void HandleScrollToBottom()
        => ActiveDetailView().ScrollToEnd();

    private void HandleActionKeys(Key key)
    {
        if (key == Key.A.WithCtrl)
        {
            SelectAll(selected: true);
            key.Handled = true;
        }
        else if (key == Key.D.WithCtrl)
        {
            SelectAll(selected: false);
            key.Handled = true;
        }
        else if (key == Key.T)
        {
            _ = RunGuardedAsync(() => ExecuteSelectedAsync(ExecutionMode.Test));
            key.Handled = true;
        }
        else if (key == Key.Enter)
        {
            _ = RunGuardedAsync(() => ExecuteSelectedAsync(ExecutionMode.Apply));
            key.Handled = true;
        }
        else if (key.IsCharacter('/'))
        {
            FocusFilter();
            key.Handled = true;
        }
        else if (key.IsCharacter('?'))
        {
            ShowHelp();
            key.Handled = true;
        }
    }

    private void ConfirmQuit()
    {
        var result = MessageBox.Query(
            app,
            "Quit",
            "Are you sure you want to exit?",
            "Cancel",
            "Quit");

        if (result == 1)
        {
            app.RequestStop();
        }
    }

    private ColoredOutputView ActiveDetailView()
        => ResolveDetailView(activeDetailTab);

    private void SwitchDetailTab(int index)
    {
        activeDetailTab = index;

        var active = ResolveDetailView(index);
        if (!ReferenceEquals(mountedDetailView, active))
        {
            if (mountedDetailView is not null)
            {
                detailContent.Remove(mountedDetailView);
            }

            detailContent.Add(active);
            mountedDetailView = active;
        }

        detailTabBar.SetActive(index);
        detailContent.SetNeedsLayout();
        detailContent.SetNeedsDraw();
    }

    private void SelectAll(bool selected)
    {
        profileList.MarkAll(selected);
        profileList.SetNeedsLayout();
        UpdateActionHints();
    }

    private void UpdateActionHints()
    {
        actionHints.SetHints(BuildActionHints());
    }

    private List<ActionHint> BuildActionHints()
    {
        var txt = DarkTheme.StatusBarKey;
        var list = new List<ActionHint>();

        if (IsProfilesTabActive())
        {
            AppendProfileHints(list, txt);
        }

        list.Add(new ActionHint("q", "Quit", txt, txt));
        return list;
    }

    private void AppendProfileHints(
        List<ActionHint> list,
        Terminal.Gui.Drawing.Attribute txt)
    {
        list.Add(new ActionHint("Space", "Toggle", txt, txt));
        list.Add(new ActionHint("←/→", "Switch tab", txt, txt));
        list.Add(new ActionHint("t", "Test", txt, txt));

        if (envInfo.IsAdmin)
        {
            list.Add(new ActionHint("Enter", "Apply", txt, txt));
        }

        list.Add(new ActionHint("?", "Help", txt, txt));

        var marked = profileList.GetAllMarkedItems();
        var count = marked.Count();
        if (count > 0)
        {
            list.Add(new ActionHint($"{count}", "selected", DarkTheme.StatusBarHighlight, txt));
        }

        if (!envInfo.IsAdmin)
        {
            list.Add(new ActionHint("\u2014", "test only", txt, txt));
        }
    }

    private void OnProfileSelectionChanged(
        object? sender,
        ValueChangedEventArgs<int?> e)
    {
        var index = e.NewValue;
        if (index is not >= 0 || index.Value >= filteredIndices.Count)
        {
            return;
        }

        UpdateActionHints();

        _ = RunGuardedAsync(() => LoadProfileDetailAsync(filteredIndices[index.Value]));
    }

    private async Task LoadProfileDetailAsync(int index)
    {
        if (index < 0 || index >= allProfileSummaries.Count)
        {
            return;
        }

        var summary = allProfileSummaries[index];

        spinner.Label = $"Loading {summary.Name}...";
        spinner.Start();

        try
        {
            var content = await repository.GetProfileContentAsync(summary.FileName);
            var profile = parser.Parse(content, summary.FileName);

            PopulateOverviewTab(profile, summary.FileName);

            // Start loading resources tab (winget info loads async)
            var packages = await winGetClient.GetAllPackagesAsync();
            PopulateResourcesTab(profile, packages);

            // Extensions tab
            PopulateLineView(extensionsText, await extensionLoader.LoadAsync(summary.FileName));

            // Raw YAML tab
            PopulateLineView(rawYamlText, content);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            overviewText.Clear();
            overviewText.AppendLine($"Error loading profile: {ex.Message}", DarkTheme.Red);
        }
        finally
        {
            spinner.Stop();
        }
    }

    private void PopulateOverviewTab(
        Contracts.Profile profile,
        string fileName)
    {
        overviewText.Clear();

        overviewText.AppendLine(profile.Name, DarkTheme.Header);
        overviewText.AppendLine(new string('\u2500', profile.Name.Length), DarkTheme.Dim);
        overviewText.AppendLine(string.Empty, DarkTheme.Default);

        if (profile.Description is not null)
        {
            overviewText.AppendLine(profile.Description, DarkTheme.Default);
            overviewText.AppendLine(string.Empty, DarkTheme.Default);
        }

        AppendResourceBreakdown(profile.Resources);

        overviewText.AppendLine(string.Empty, DarkTheme.Default);
        overviewText.AppendLine($"File: {profile.FileName}", DarkTheme.Dim);
        overviewText.AppendLine("Source: GitHub", DarkTheme.Dim);

        AppendLastTestResult(fileName);
    }

    private void AppendLastTestResult(string fileName)
    {
        var all = historyService.GetAll();
        var lastTest = FindLatest(all, fileName, ExecutionMode.Test);
        var lastApply = FindLatest(all, fileName, ExecutionMode.Apply);

        if (lastTest is null && lastApply is null)
        {
            return;
        }

        overviewText.AppendLine(string.Empty, DarkTheme.Default);

        var parts = new StringBuilder("History:  ");
        AppendHistorySegment(parts, "TEST", lastTest);

        if (lastTest is not null && lastApply is not null)
        {
            parts.Append("  \u2502  ");
        }

        AppendHistorySegment(parts, "APPLY", lastApply);

        var attr = GetHistoryLineAttr(lastTest, lastApply);
        overviewText.AppendLine(parts.ToString(), attr);
    }

    private static void AppendHistorySegment(
        StringBuilder sb,
        string mode,
        HistoryEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        var symbol = entry.Success ? "\u2713" : "\u2717";
        var ts = entry.Timestamp.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
        sb.Append(CultureInfo.InvariantCulture, $"{mode} {symbol} {ts}");
    }

    private static Terminal.Gui.Drawing.Attribute GetHistoryLineAttr(
        HistoryEntry? test,
        HistoryEntry? apply)
    {
        var anyFailed = (test is not null && !test.Success) ||
                        (apply is not null && !apply.Success);
        return anyFailed ? DarkTheme.Red : DarkTheme.Green;
    }

    private static HistoryEntry? FindLatest(
        IReadOnlyList<HistoryEntry> all,
        string fileName,
        ExecutionMode mode)
    {
        for (var i = all.Count - 1; i >= 0; i--)
        {
            if (all[i].Mode == mode &&
                string.Equals(all[i].FileName, fileName, StringComparison.OrdinalIgnoreCase))
            {
                return all[i];
            }
        }

        return null;
    }

    private void AppendResourceBreakdown(IReadOnlyList<Resource> resources)
    {
        overviewText.AppendLine(
            $"Resources ({resources.Count})",
            DarkTheme.Header);

        var groups = GroupResourcesByType(resources);
        foreach (var (type, count) in groups)
        {
            var attr = GetTypeColor(type);
            var label = count > 1 ? PluralizeType(type) : type;
            overviewText.AppendLine($"  \u25a0 {count} {label}", attr);
        }
    }

    internal static IReadOnlyList<(string Type, int Count)> GroupResourcesByType(
        IReadOnlyList<Resource> resources)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var res in resources)
        {
            var type = AbbreviateType(res.Type);
            counts.TryGetValue(type, out var current);
            counts[type] = current + 1;
        }

        var result = new List<(string, int)>(counts.Count);

        foreach (var kvp in counts)
        {
            result.Add((kvp.Key, kvp.Value));
        }

        result.Sort((a, b) => b.Item2.CompareTo(a.Item2));
        return result;
    }

    internal static Terminal.Gui.Drawing.Attribute GetTypeColor(
        string abbreviatedType) => abbreviatedType switch
    {
        "Package" => DarkTheme.Green,
        "Script" => DarkTheme.Cyan,
        "PowerShell" => DarkTheme.Yellow,
        "VS Config" => DarkTheme.Blue,
        "Assertion" => DarkTheme.Dim,
        _ => DarkTheme.Default,
    };

    internal static string PluralizeType(string type) => type switch
    {
        "PowerShell" => "PowerShell",
        "VS Config" => "VS Configs",
        _ => type + "s",
    };

    private void PopulateResourcesTab(
        Contracts.Profile profile,
        Dictionary<string, WinGetPackageInfo> packages)
    {
        resourcesText.Clear();

        var resList = profile.Resources;

        resourcesText.AppendLine(
            $" {"#",2}  {"Name",-30} {"Type",-10} {"Status",-14} {"Installed",-14} {"Available",-14}",
            DarkTheme.Header);
        resourcesText.AppendLine(
            " " + new string('\u2500', 86),
            DarkTheme.Dim);

        for (var i = 0; i < resList.Count; i++)
        {
            AppendResourceRow(resList, i, packages);
        }
    }

    private void AppendResourceRow(
        IReadOnlyList<Resource> resList,
        int index,
        Dictionary<string, WinGetPackageInfo> packages)
    {
        var res = resList[index];
        var name = res.Name.Length > 30 ? res.Name[..29] + "." : res.Name;
        var type = AbbreviateType(res.Type);

        if (res.Type == "Microsoft.WinGet/Package")
        {
            AppendPackageRow(index, name, type, res, packages);
        }
        else
        {
            resourcesText.AppendLine(
                $" {index + 1,2}  {name,-30} {type,-10} {"-",-14}",
                GetTypeColor(type));
        }

        AppendDependencyLines(resList, res);
    }

    private void AppendPackageRow(
        int index,
        string name,
        string type,
        Resource res,
        Dictionary<string, WinGetPackageInfo> packages)
    {
        var packageId = res.Properties?.TryGetValue("id", out var idObj) == true
            ? idObj.ToString() ?? string.Empty
            : string.Empty;

        if (packageId.Length == 0 ||
            !packages.TryGetValue(packageId, out var pkg))
        {
            resourcesText.AppendLine(
                $" {index + 1,2}  {name,-30} {type,-10} {"\u25cb not installed",-14}",
                DarkTheme.Dim);
            return;
        }

        var hasUpgrade = pkg.AvailableVersion is not null;
        var statusLabel = hasUpgrade ? "\u2b06 upgrade" : "\u2713 installed";
        var statusAttr = hasUpgrade ? DarkTheme.Yellow : DarkTheme.Green;
        var installed = pkg.InstalledVersion.Length > 14
            ? pkg.InstalledVersion[..13] + "."
            : pkg.InstalledVersion;
        var available = hasUpgrade
            ? (pkg.AvailableVersion!.Length > 14
                ? pkg.AvailableVersion[..13] + "."
                : pkg.AvailableVersion)
            : string.Empty;

        resourcesText.AppendLine(
            $" {index + 1,2}  {name,-30} {type,-10} {statusLabel,-14} {installed,-14} {available,-14}",
            statusAttr);
    }

    private void AppendDependencyLines(
        IReadOnlyList<Resource> resList,
        Resource res)
    {
        foreach (var dep in res.DependsOn)
        {
            var idx = ResolveDependencyIndex(dep, resList);
            var depName = idx.HasValue ? resList[idx.Value - 1].Name : "?";
            resourcesText.AppendLine(
                $"      \u2514\u2500 depends on: {depName} (#{idx?.ToString(CultureInfo.InvariantCulture) ?? "?"})",
                DarkTheme.Dim);
        }
    }

    private Task ExecuteSelectedAsync(ExecutionMode executionMode)
    {
        if (executionMode == ExecutionMode.Apply &&
            !envInfo.IsAdmin)
        {
            MessageBox.Query(
                app,
                "Administrator Required",
                "Apply requires administrator privileges.\nPlease restart as admin, or use Test instead.",
                "OK");

            return Task.CompletedTask;
        }

        List<int> marked = [.. profileList.GetAllMarkedItems()];
        var indices = marked.Count > 0
            ? marked
            : profileList.SelectedItem.HasValue && profileList.SelectedItem.Value >= 0
                ? [profileList.SelectedItem.Value]
                : new List<int>();

        if (indices.Count == 0)
        {
            return Task.CompletedTask;
        }

        List<ProfileSummary> profiles = [.. indices.Select(i => allProfileSummaries[filteredIndices[i]])];

        if (!ConfirmExecution(executionMode, profiles))
        {
            return Task.CompletedTask;
        }

        var executionDialog = new ExecutionDialog(
            app,
            repository,
            dscClient,
            profiles,
            executionMode);

        app.Run(executionDialog);

        RecordAndRefreshLog(executionDialog);
        ReloadActiveProfile();

        return Task.CompletedTask;
    }

    private void RecordAndRefreshLog(ExecutionDialog dialog)
    {
        var results = dialog.GetResults();
        foreach (var (fileName, result) in results)
        {
            historyService.RecordAsync(result, fileName).GetAwaiter().GetResult();
        }

        // Rebuild the log view from the full history
        executionLogView.Clear();
        PopulateLogFromHistory(executionLogView, historyService.GetAll());
    }

    private void ReloadActiveProfile()
    {
        var index = profileList.SelectedItem;
        if (index is >= 0 && index.Value < filteredIndices.Count)
        {
            _ = RunGuardedAsync(() => LoadProfileDetailAsync(filteredIndices[index.Value]));
        }
    }

    private bool ConfirmExecution(
        ExecutionMode executionMode,
        List<ProfileSummary> profiles)
    {
        if (executionMode != ExecutionMode.Apply)
        {
            return true;
        }

        const string modeLabel = "Apply";
        var names = string.Join(", ", profiles.Select(p => p.Name));
        var result = MessageBox.Query(
            app,
            $"Confirm {modeLabel}",
            $"Apply {profiles.Count} profile(s)?\n\n{names}",
            "Cancel",
            modeLabel);

        return result == 1;
    }

    private void ShowHelp()
    {
        const string helpText = """
                                Keyboard Shortcuts
                                ==================

                                Navigation:
                                  j, Down      Scroll down (or move in list)
                                  k, Up        Scroll up (or move in list)
                                  h, l         Switch to left, right panel
                                  Tab          Toggle panel focus
                                  Left, [      Previous detail tab
                                  Right, ]     Next detail tab

                                Selection:
                                  Space        Toggle profile selection
                                  Ctrl+a       Select all profiles
                                  Ctrl+d       Deselect all profiles

                                Actions:
                                  Enter        Apply selected profiles
                                  t            Test selected profiles
                                  /            Filter profiles
                                  Esc          Clear filter / Quit
                                  ?            Show this help

                                General:
                                  q            Quit
                                """;

        var trimmed = helpText.TrimEnd();
        ShowHelpDialog(trimmed);
    }

    private void ShowHelpDialog(string text)
    {
        var lineCount = text.Split('\n').Length;

        var dialog = new Dialog
        {
            Title = "Help",
            Width = 52,
            Height = lineCount + 6,
        };

        var label = new Label
        {
            X = 1,
            Y = 0,
            Width = Dim.Fill(1),
            Height = lineCount,
            Text = text,
            CanFocus = false,
        };

        var okButton = new Button
        {
            X = Pos.Center(),
            Y = lineCount + 1,
            Text = "OK",
            IsDefault = true,
        };

        okButton.Accepting += (_, _) => app.RequestStop();

        dialog.Add(label, okButton);
        app.Run(dialog);
    }

    private void FocusFilter()
    {
        filterField.SetFocus();
    }

    private void ApplyFilter()
    {
        var filter = filterField.Text.Trim();

        filteredIndices.Clear();
        profileDisplayNames.Clear();

        for (var i = 0; i < allProfileSummaries.Count; i++)
        {
            var name = allProfileSummaries[i].Name;

            if (filter.Length == 0 ||
                name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                filteredIndices.Add(i);
                profileDisplayNames.Add(StripConfigurationSuffix(name));
            }
        }

        profileList.SetSource(profileDisplayNames);

        if (profileDisplayNames.Count > 0)
        {
            profileList.SelectedItem = 0;
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Top-level guard for fire-and-forget async; must not leak unobserved exceptions")]
    private async Task RunGuardedAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            // Expected during shutdown — ignore.
        }
        catch (Exception ex)
        {
            app.Invoke(() => MessageBox.Query(
                app,
                "Error",
                ex.Message,
                "OK"));
        }
    }

    internal static string StripConfigurationSuffix(string name)
        => name.Replace(" configuration", string.Empty, StringComparison.OrdinalIgnoreCase);

    internal static string AbbreviateType(string type) => type switch
    {
        "Microsoft.WinGet/Package" => "Package",
        "Microsoft.Windows/WindowsPowerShell" => "PowerShell",
        "Microsoft.DSC.Transitional/RunCommandOnSet" => "Script",
        "Microsoft.VisualStudio.DSC/VSComponents" => "VS Config",
        "Microsoft.DSC/Assertion" => "Assertion",
        _ => type.Contains('/', StringComparison.Ordinal)
            ? type[(type.IndexOf('/', StringComparison.Ordinal) + 1)..]
            : type,
    };

    internal static int? ResolveDependencyIndex(
        string dep,
        IReadOnlyList<Resource> resources)
    {
        // Extract resource name from: [resourceId('Type', 'Name')]
        var match = Regex.Match(
            dep,
            @"resourceId\('[^']+',\s*'(?<name>[^']+)'\)",
            RegexOptions.ExplicitCapture,
            TimeSpan.FromSeconds(1));

        if (!match.Success)
        {
            return null;
        }

        var name = match.Groups["name"].Value;

        for (var i = 0; i < resources.Count; i++)
        {
            if (resources[i].Name.Equals(name, StringComparison.Ordinal))
            {
                return i + 1;
            }
        }

        return null;
    }
}