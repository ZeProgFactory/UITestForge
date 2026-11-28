using System.ComponentModel;
using System.Text;
using System.Text.Json;
using CommunityToolkit.Maui.Storage;
using UITestForge.Helpers;
#if WINDOWS
using Microsoft.UI.Xaml.Controls;
using Windows.System;
#endif

namespace UITestForge;

public partial class ADBConsolePage : ContentPage
{
	private const string AdbPathPreference = "AdbConsoleExecutablePath";
	private const string CommandHistoryPreference = "AdbConsoleCommandHistory";
	private const int CommandHistoryLimit = 20;
	private const int OutputCharacterLimit = 200_000;
	private readonly List<string> _commandHistory = [];
	private readonly BoundedOutputBuffer _output = new(OutputCharacterLimit);
	private bool? _lastOutputWasError;
	private CancellationTokenSource? _runningCommand;
	private string _historyDraft = string.Empty;
	private int _historyIndex = -1;
	private bool _isNavigatingHistory;
#if WINDOWS
	private TextBox? _windowsCommandEntry;
#endif

	public ADBConsolePage()
	{
		InitializeComponent();
		OutputPad.IsReadOnly = true;
		AdbPathEntry.Text = Preferences.Default.Get(AdbPathPreference, string.Empty);
		LoadCommandHistory();
		CommandEntry.HandlerChanged += OnCommandEntryHandlerChanged;
	}

	private async void OnRunClicked(object? sender, EventArgs e)
	{
		if (_runningCommand is not null)
			return;

		try
		{
			var command = CommandEntry.Text?.Trim() ?? string.Empty;
			var arguments = AdbCommandHelper.ParseArguments(command);
			var selectedDevice = DevicePicker.SelectedItem is AdbCommandHelper.Device device ? device.Serial : null;
			arguments = AdbCommandHelper.WithDevice(arguments, selectedDevice);
			RememberCommand(command);
			var executablePath = AdbPathEntry.Text?.Trim() ?? string.Empty;
			Preferences.Default.Set(AdbPathPreference, executablePath);
			using var cancellation = new CancellationTokenSource();
			_runningCommand = cancellation;
			RunButton.IsEnabled = false;
			StopButton.IsEnabled = true;
			ClearOutput();
			SetOutputStatus("Running...", false);

			var result = await AdbCommandHelper.RunStreamingAsync(arguments, executablePath,
				(text, isError) => Dispatcher.DispatchAsync(() => AppendOutput(text, isError)), cancellation.Token);
			SetOutputStatus(result.WasStopped ? "Stopped" : $"Exit code: {result.ExitCode}", !result.WasStopped && result.ExitCode != 0);
		}
		catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
		{
			SetOutputStatus($"Unable to run ADB: {ex.Message}", true);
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

	private void OnAdbPathChanged(object? sender, Microsoft.Maui.Controls.TextChangedEventArgs e)
	{
		DevicePicker.ItemsSource = null;
		DeviceStatusLabel.Text = "Refresh to list connected devices.";
	}

	private async void OnRefreshDevicesClicked(object? sender, EventArgs e)
	{
		RefreshDevicesButton.IsEnabled = false;
		DeviceStatusLabel.Text = "Refreshing devices...";
		try
		{
			var selectedSerial = DevicePicker.SelectedItem is AdbCommandHelper.Device device ? device.Serial : null;
			var executablePath = AdbPathEntry.Text?.Trim() ?? string.Empty;
			var result = await AdbCommandHelper.RunAsync("devices", executablePath);
			if (executablePath != (AdbPathEntry.Text?.Trim() ?? string.Empty))
			{
				DeviceStatusLabel.Text = "ADB path changed; refresh devices again.";
				return;
			}
			if (result.ExitCode != 0)
				throw new InvalidOperationException($"adb devices exited with code {result.ExitCode}: {result.Stderr.Trim()}");
			var devices = AdbCommandHelper.ParseDevices(result.Stdout);
			var items = new object[] { "ADB default (no device selected)" }.Concat(devices.Cast<object>()).ToList();
			DevicePicker.ItemsSource = items;
			DevicePicker.SelectedIndex = devices.ToList().FindIndex(d => d.Serial == selectedSerial) + 1;
			DeviceStatusLabel.Text = devices.Count == 0 ? "No devices found." : $"{devices.Count} device(s) found.";
		}
		catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
		{
			DevicePicker.ItemsSource = null;
			DeviceStatusLabel.Text = $"Unable to list devices: {ex.Message}";
		}
		finally
		{
			RefreshDevicesButton.IsEnabled = true;
		}
	}

	private void AppendOutput(string text, bool isError)
	{
		if (_lastOutputWasError != isError && (isError || _lastOutputWasError is not null))
		{
			var current = _output.ToString();
			if (current.Length > 0 && current[^1] != '\n')
				_output.Append(Environment.NewLine);
			_output.Append(isError ? "[stderr] " : "[stdout] ");
		}
		_lastOutputWasError = isError;
		_output.Append(text);
		OutputTruncatedLabel.IsVisible = _output.WasTruncated;
		OutputPad.Text = _output.ToString();
		if (AutoScrollSwitch.IsToggled)
			OutputPad.SetCaretOffset(_output.Length);
	}

	private void ClearOutput()
	{
		_output.Clear();
		_lastOutputWasError = null;
		OutputTruncatedLabel.IsVisible = false;
		OutputPad.Text = string.Empty;
	}

	private void SetOutputStatus(string message, bool isError)
	{
		OutputStatusLabel.Text = message;
		OutputStatusLabel.TextColor = isError ? Colors.Red : Colors.Gray;
	}

	private void OnClearOutputClicked(object? sender, EventArgs e) => ClearOutput();

	private async void OnCopyOutputClicked(object? sender, EventArgs e)
	{
		try { await Clipboard.Default.SetTextAsync(_output.ToString()); }
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
		{
			await DisplayAlertAsync("Copy failed", ex.Message, "OK");
		}
	}

	private async void OnSaveOutputClicked(object? sender, EventArgs e)
	{
		try
		{
			using var stream = new MemoryStream(Encoding.UTF8.GetBytes(_output.ToString()));
			var result = await FileSaver.Default.SaveAsync("adb-output.txt", stream, CancellationToken.None);
			if (!result.IsSuccessful && result.Exception is not OperationCanceledException)
				await DisplayAlertAsync("Save failed", result.Exception?.Message ?? "Unable to save output.", "OK");
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
		{
			await DisplayAlertAsync("Save failed", ex.Message, "OK");
		}
	}

	private void OnCommandTextChanged(object? sender, Microsoft.Maui.Controls.TextChangedEventArgs e)
	{
		if (_isNavigatingHistory)
			return;

		_historyIndex = -1;
	}

	private void OnCommandEntryHandlerChanged(object? sender, EventArgs e)
	{
#if WINDOWS
		if (_windowsCommandEntry is not null)
		{
			_windowsCommandEntry.KeyDown -= OnWindowsCommandKeyDown;
			_windowsCommandEntry = null;
		}

		if (CommandEntry.Handler?.PlatformView is TextBox textBox)
		{
			_windowsCommandEntry = textBox;
			textBox.KeyDown += OnWindowsCommandKeyDown;
		}
#endif
	}

#if WINDOWS
	private void OnWindowsCommandKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
	{
		if (e.Key == VirtualKey.Up)
		{
			RecallOlderCommand();
			e.Handled = true;
		}
		else if (e.Key == VirtualKey.Down)
		{
			RecallNewerCommand();
			e.Handled = true;
		}
	}
#endif

	private void RecallOlderCommand()
	{
		if (_commandHistory.Count == 0)
			return;

		if (_historyIndex == -1)
			_historyDraft = CommandEntry.Text ?? string.Empty;

		if (_historyIndex < _commandHistory.Count - 1)
			_historyIndex++;

		SetCommandFromHistory(_commandHistory[_historyIndex]);
	}

	private void RecallNewerCommand()
	{
		if (_historyIndex == -1)
			return;

		_historyIndex--;
		SetCommandFromHistory(_historyIndex == -1 ? _historyDraft : _commandHistory[_historyIndex]);
	}

	private void SetCommandFromHistory(string command)
	{
		_isNavigatingHistory = true;
		try
		{
			CommandEntry.Text = command;
			CommandEntry.CursorPosition = command.Length;
			CommandEntry.SelectionLength = 0;
		}
		finally
		{
			_isNavigatingHistory = false;
		}
	}

	private void RememberCommand(string command)
	{
		if (string.IsNullOrWhiteSpace(command))
			return;

		_commandHistory.RemoveAll(existing => string.Equals(existing, command, StringComparison.Ordinal));
		_commandHistory.Insert(0, command);
		if (_commandHistory.Count > CommandHistoryLimit)
			_commandHistory.RemoveRange(CommandHistoryLimit, _commandHistory.Count - CommandHistoryLimit);

		_historyIndex = -1;
		_historyDraft = string.Empty;
		Preferences.Default.Set(CommandHistoryPreference, JsonSerializer.Serialize(_commandHistory));
	}

	private void LoadCommandHistory()
	{
		var serialized = Preferences.Default.Get(CommandHistoryPreference, string.Empty);
		if (string.IsNullOrWhiteSpace(serialized))
			return;

		try
		{
			var commands = JsonSerializer.Deserialize<List<string>>(serialized);
			if (commands is null)
				return;

			foreach (var command in commands)
			{
				if (!string.IsNullOrWhiteSpace(command) &&
					!_commandHistory.Contains(command, StringComparer.Ordinal))
					_commandHistory.Add(command);
			}

			if (_commandHistory.Count > CommandHistoryLimit)
				_commandHistory.RemoveRange(CommandHistoryLimit, _commandHistory.Count - CommandHistoryLimit);
		}
		catch (JsonException)
		{
			Preferences.Default.Remove(CommandHistoryPreference);
		}
	}
}
