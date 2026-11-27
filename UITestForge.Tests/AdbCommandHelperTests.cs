using UITestForge.Helpers;

namespace UITestForge.Tests;

[TestClass]
public class AdbCommandHelperTests
{
   [TestMethod]
   [DataRow("adb version", "version")]
   [DataRow("  ADB.EXE   -s emulator-5554 shell echo \"hello world\"  ", "-s emulator-5554 shell echo \"hello world\"")]
   [DataRow("adb", "")]
   public void ParseArguments_AcceptsAdbCommands(string command, string expected)
   {
      Assert.AreEqual(expected, AdbCommandHelper.ParseArguments(command));
   }

   [TestMethod]
   [DataRow("")]
   [DataRow("adbs version")]
   [DataRow("echo adb version")]
   public void ParseArguments_RejectsOtherCommands(string command)
   {
      Assert.ThrowsExactly<ArgumentException>(() => AdbCommandHelper.ParseArguments(command));
   }

   [TestMethod]
   public void ResolveExecutable_UsesConfiguredPathAndRejectsMissingPath()
   {
      var executable = Path.Combine(Environment.SystemDirectory, "cmd.exe");
      Assert.AreEqual(executable, AdbCommandHelper.ResolveExecutable($"\"{executable}\""));
      Assert.ThrowsExactly<FileNotFoundException>(() => AdbCommandHelper.ResolveExecutable(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())));
   }

   [TestMethod]
   public async Task RunAsync_CapturesBothStreamsAndExitCode()
   {
      var executable = Path.Combine(Environment.SystemDirectory, "cmd.exe");
      var result = await AdbCommandHelper.RunAsync("/c echo output & echo error 1>&2 & exit /b 7", executable);

      Assert.AreEqual(7, result.ExitCode);
      Assert.AreEqual("output", result.Stdout.Trim());
      Assert.AreEqual("error", result.Stderr.Trim());
      Assert.IsFalse(result.WasStopped);
   }

   [TestMethod]
   public async Task RunAsync_StopsLongRunningProcessAndReturnsOutput()
   {
      var executable = Path.Combine(Environment.SystemDirectory, "ping.exe");
      using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(2));
      var result = await AdbCommandHelper.RunAsync("-t 127.0.0.1", executable, cancellation.Token);

      Assert.IsTrue(result.WasStopped);
      StringAssert.Contains(result.Stdout, "127.0.0.1");
   }
}
