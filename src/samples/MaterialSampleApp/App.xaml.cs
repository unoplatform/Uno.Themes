namespace Uno.Themes.Samples;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
sealed partial class App : Application
{
	private Shell _shell;
	public static Microsoft.UI.Xaml.Window MainWindow { get; private set; }

	static App() =>
		InitializeLogging();

	/// <summary>
	/// Initializes the singleton application object.
	/// </summary>
	public App()
	{
		// Application.Current only ever points at the default-ALC application, so a head hosted in a
		// secondary ALC by ThemesSampleApp must hand sample pages its own instance for theme lookups.
		SampleThemeHelper.CurrentApplication = this;

		ConfigureXamlDisplay();
		SamplePageLayout.ActiveDesign = Design.Material;

		this.InitializeComponent();

		MaterialThemeVersion.Apply(this, MaterialThemeVersion.IsExpressive);
		SampleThemeHelper.VariantSwitch = new(
			"Material v3",
			() => MaterialThemeVersion.IsExpressive,
			isExpressive =>
			{
				MaterialThemeVersion.Apply(this, isExpressive);
				// Deferred: the toggle raising this is part of the shell being replaced.
				MainWindow.DispatcherQueue.TryEnqueue(RebuildShell);
			});
	}

	/// <summary>
	/// Invoked when the application is launched normally by the end user.
	/// </summary>
	protected override void OnLaunched(LaunchActivatedEventArgs e)
	{
		// Do not use Window.Current here: it is a process-wide static in the shared Uno.UI, so when
		// this app is hosted in a secondary ALC (ThemesSampleApp) it would grab the host's window.
		// The first new Window() maps to the main window on single-window platforms, so this stays
		// correct standalone too.
		MainWindow = new Microsoft.UI.Xaml.Window();
		NavigationHelper.MainWindow = MainWindow;

		if (MainWindow is Microsoft.UI.Xaml.Window window)
		{
			if (!(window.Content is Shell))
			{
				window.Content = _shell = NavigationHelper.BuildShell();
			}
		}

		NavigationHelper.ShellNavigateToHandler = sample =>
			NavigationHelper.NavigateTo(_shell, sample, trySynchronizeCurrentItem: true);

		MainWindow.Activate();
	}

	/// <summary>
	/// Rebuilds the shell so every element re-resolves its implicit style against the current theme,
	/// keeping the light/dark choice and the open sample.
	/// </summary>
	private void RebuildShell()
	{
		var openSample = _shell?.NavigationView.Content?.GetType();
		var requestedTheme = (MainWindow.Content as FrameworkElement)?.RequestedTheme ?? ElementTheme.Default;

		MainWindow.Content = _shell = NavigationHelper.BuildShell();
		_shell.RequestedTheme = requestedTheme;

		if (NavigationHelper.GetSamples().FirstOrDefault(sample => sample.ViewType == openSample) is { } sample)
		{
			NavigationHelper.NavigateTo(_shell, sample, trySynchronizeCurrentItem: true);
		}
	}

	public static void InitializeLogging()
	{
#if DEBUG
		var factory = LoggerFactory.Create(builder =>
		{
			var UINamespace = typeof(UIElement).Namespace ?? string.Empty;
#if __WASM__
			builder.AddProvider(new global::Uno.Extensions.Logging.WebAssembly.WebAssemblyConsoleLoggerProvider());
#elif __IOS__ || __MACCATALYST__
			builder.AddProvider(new global::Uno.Extensions.Logging.OSLogLoggerProvider());
#else
			builder.AddConsole();
#endif

			builder.SetMinimumLevel(LogLevel.Information);
			builder.AddFilter("Uno", LogLevel.Warning);
			builder.AddFilter("Windows", LogLevel.Warning);
			builder.AddFilter("Microsoft", LogLevel.Warning);
		});

		global::Uno.Extensions.LogExtensionPoint.AmbientLoggerFactory = factory;

#if HAS_UNO
		global::Uno.UI.Adapter.Microsoft.Extensions.Logging.LoggingAdapter.Initialize();
#endif
#endif
	}

	// Name our own assembly explicitly: with no argument, XamlDisplay.Init() looks for the
	// generated ShowMeTheXAML.XamlDictionary in Assembly.GetEntryAssembly(), which is the
	// ThemesSampleApp wrapper when this app is hosted in a secondary ALC. That probe misses
	// silently — unregistered keys resolve to an empty string — so every "show me the XAML"
	// pane renders blank. Standalone this is a no-op: the entry assembly is already this one.
	static void ConfigureXamlDisplay()
	{
		XamlDisplay.Init(typeof(App).Assembly);
	}
}
