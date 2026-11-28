using System.Diagnostics;

namespace UITestForge.Helpers;

internal static class AdbCommandHelper
{
   internal readonly record struct Result(int ExitCode, string Stdout, string Stderr, bool WasStopped);
   internal readonly record struct StreamResult(int ExitCode, bool WasStopped);
   internal readonly record struct Device(string Serial, string State)
   {
      public override string ToString() => $"{Serial} ({State})";
   }

   public static string ParseArguments(string command)
   {
      var trimmed = command.Trim();
      var separator = trimmed.IndexOfAny([' ', '\t', '\r', '\n']);
      var executable = separator < 0 ? trimmed : trimmed[..separator];
      if (!executable.Equals("adb", StringComparison.OrdinalIgnoreCase) &&
          !executable.Equals("adb.exe", StringComparison.OrdinalIgnoreCase))
         throw new ArgumentException("Enter an ADB command, for example: adb version.", nameof(command));

      return separator < 0 ? string.Empty : trimmed[(separator + 1)..].TrimStart();
   }

   public static IReadOnlyList<Device> ParseDevices(string output)
   {
      var devices = new List<Device>();
      foreach (var line in output.Split('\n'))
      {
         var fields = line.Trim().Split('\t', 2);
         if (fields.Length != 2 || string.IsNullOrWhiteSpace(fields[0]) || string.IsNullOrWhiteSpace(fields[1]))
            continue;
         var serial = fields[0].Trim();
         if (serial.Any(c => char.IsWhiteSpace(c) || c is '"' or '\\'))
            throw new ArgumentException("ADB returned an invalid device serial.", nameof(output));
         devices.Add(new Device(serial, fields[1].Trim()));
      }
      return devices;
   }

   public static string WithDevice(string arguments, string? serial)
   {
      if (string.IsNullOrEmpty(serial))
         return arguments;
      if (serial.Any(c => char.IsWhiteSpace(c) || c is '"' or '\\'))
         throw new ArgumentException("The selected device serial is invalid.", nameof(serial));

      var tokens = System.Text.RegularExpressions.Regex.Matches(arguments, "(?:[^\\s\\\"]|\\\"[^\\\"]*\\\")+")
         .Select(match => match.Value).ToArray();
      for (var i = 0; i < tokens.Length; i++)
      {
         var token = tokens[i];
         if (token is "-d" or "-e" or "-s" or "-t" ||
             token.StartsWith("-s", StringComparison.Ordinal) || token.StartsWith("-t", StringComparison.Ordinal))
            return arguments;
         if (token is "-H" or "-P" or "-L" or "--one-device")
         {
            i++;
            continue;
         }
         if (token is "-a" or "--exit-on-write-error" ||
             token.StartsWith("-H", StringComparison.Ordinal) ||
             token.StartsWith("-P", StringComparison.Ordinal) ||
             token.StartsWith("-L", StringComparison.Ordinal))
            continue;
         break;
      }
      return $"-s \"{serial}\" {arguments}";
   }

   public static string ResolveExecutable(string? configuredPath = null)
   {
      if (!string.IsNullOrWhiteSpace(configuredPath))
      {
         var path = configuredPath.Trim().Trim('"');
         if (!File.Exists(path))
            throw new FileNotFoundException("The configured ADB executable was not found.", path);
         return path;
      }

      var executable = OperatingSystem.IsWindows() ? "adb.exe" : "adb";
      var sdkRoots = new[]
      {
         Environment.GetEnvironmentVariable("ANDROID_HOME"),
         Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT"),
         OperatingSystem.IsWindows() ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Android", "Sdk") : null,
         OperatingSystem.IsWindows() ? @"C:\Program Files (x86)\Android\android-sdk" : null,
         OperatingSystem.IsMacOS() || OperatingSystem.IsMacCatalyst()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Android", "sdk") : null,
      };
      foreach (var root in sdkRoots)
      {
         if (string.IsNullOrWhiteSpace(root))
            continue;
         var candidate = Path.Combine(root, "platform-tools", executable);
         if (File.Exists(candidate))
            return candidate;
      }

      return "adb";
   }

   public static async Task<Result> RunAsync(string arguments, string? configuredPath = null, CancellationToken cancellationToken = default)
   {
      cancellationToken.ThrowIfCancellationRequested();
      var psi = new ProcessStartInfo(ResolveExecutable(configuredPath), arguments)
      {
         UseShellExecute = false,
         RedirectStandardOutput = true,
         RedirectStandardError = true,
         CreateNoWindow = true,
      };
      using var process = Process.Start(psi)
         ?? throw new InvalidOperationException("Failed to start adb.");
      var stdout = process.StandardOutput.ReadToEndAsync();
      var stderr = process.StandardError.ReadToEndAsync();
      var stopped = false;
      try
      {
         await process.WaitForExitAsync(cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
         stopped = true;
         try
         {
            process.Kill();
         }
         catch (InvalidOperationException) when (process.HasExited)
         {
            // The process exited between cancellation and Kill.
         }
         await process.WaitForExitAsync();
      }

      return new Result(process.ExitCode, await stdout, await stderr, stopped);
   }

   public static async Task<StreamResult> RunStreamingAsync(
      string arguments, string? configuredPath, Func<string, bool, Task> onOutput, CancellationToken cancellationToken = default)
   {
      ArgumentNullException.ThrowIfNull(onOutput);
      cancellationToken.ThrowIfCancellationRequested();
      var psi = new ProcessStartInfo(ResolveExecutable(configuredPath), arguments)
      {
         UseShellExecute = false,
         RedirectStandardOutput = true,
         RedirectStandardError = true,
         CreateNoWindow = true,
      };
      using var process = Process.Start(psi)
         ?? throw new InvalidOperationException("Failed to start adb.");
      using var outputLock = new SemaphoreSlim(1, 1);

      async Task ReadOutputAsync(StreamReader reader, bool isError)
      {
         try
         {
            var buffer = new char[4096];
            int count;
            while ((count = await reader.ReadAsync(buffer.AsMemory())) > 0)
            {
               await outputLock.WaitAsync();
               try { await onOutput(new string(buffer, 0, count), isError); }
               finally { outputLock.Release(); }
            }
         }
         catch
         {
            try { process.Kill(); }
            catch (InvalidOperationException) when (process.HasExited) { }
            throw;
         }
      }

      var stdout = ReadOutputAsync(process.StandardOutput, false);
      var stderr = ReadOutputAsync(process.StandardError, true);
      var stopped = false;
      try
      {
         await process.WaitForExitAsync(cancellationToken);
      }
      catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
      {
         stopped = true;
         try { process.Kill(); }
         catch (InvalidOperationException) when (process.HasExited) { }
         await process.WaitForExitAsync();
      }
      await Task.WhenAll(stdout, stderr);
      return new StreamResult(process.ExitCode, stopped);
   }
}
