using System.ComponentModel;
using UITestForge.Helpers;

namespace UITestForge;

public partial class ADBConsolePage : ContentPage
{
	private const string AdbPathPreference = "AdbConsoleExecutablePath";
	private CancellationTokenSource? _runningCommand;

	public ADBConsolePage()
	{
		InitializeComponent();
		OutputPad.IsReadOnly = true;
		AdbPathEntry.Text = Preferences.Default.Get(AdbPathPreference, string.Empty);
	}

	private async void OnRunClicked(object? sender, EventArgs e)
	{
		if (_runningCommand is not null)
			return;

		try
		{
			var arguments = AdbCommandHelper.ParseArguments(CommandEntry.Text ?? string.Empty);
			var executablePath = AdbPathEntry.Text?.Trim() ?? string.Empty;
			Preferences.Default.Set(AdbPathPreference, executablePath);
			using var cancellation = new CancellationTokenSource();
			_runningCommand = cancellation;
			RunButton.IsEnabled = false;
			StopButton.IsEnabled = true;
			OutputPad.Text = "Running...";

			var result = await AdbCommandHelper.RunAsync(arguments, executablePath, cancellation.Token);
			var output = result.Stdout;
			if (result.Stderr.Length > 0)
			{
				if (output.Length > 0 && !output.EndsWith('\n'))
					output += Environment.NewLine;
				output += result.Stderr;
			}
			if (output.Length > 0 && !output.EndsWith('\n'))
				output += Environment.NewLine;
			OutputPad.Text = output + (result.WasStopped ? "[Stopped]" : $"[Exit code: {result.ExitCode}]");
		}
		catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
		{
			OutputPad.Text = $"Unable to run ADB: {ex.Message}";
		}
		finally
		{
			_runningCommand = null;
			RunButton.IsEnabled = true;
			StopButton.IsEnabled = false;
		}
	}

	private void OnStopClicked(object? sender, EventArgs e)
	{
		StopButton.IsEnabled = false;
		_runningCommand?.Cancel();
	}
}
