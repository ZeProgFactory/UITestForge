using System.Diagnostics;

namespace UITestForge.Helpers;

internal static class AdbCommandHelper
{
   internal readonly record struct Result(int ExitCode, string Stdout, string Stderr, bool WasStopped);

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
}
