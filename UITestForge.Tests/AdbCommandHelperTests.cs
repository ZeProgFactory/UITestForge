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
   public void ParseDevices_ReportsSerialsAndStates()
   {
      var devices = AdbCommandHelper.ParseDevices("List of devices attached\r\nemulator-5554\tdevice\r\nabc\tunauthorized\r\nxyz\tno permissions (verify udev rules)\r\n");

      Assert.AreEqual(3, devices.Count);
      Assert.AreEqual(new AdbCommandHelper.Device("emulator-5554", "device"), devices[0]);
      Assert.AreEqual(new AdbCommandHelper.Device("abc", "unauthorized"), devices[1]);
      Assert.AreEqual(new AdbCommandHelper.Device("xyz", "no permissions (verify udev rules)"), devices[2]);
   }

   [TestMethod]
   [DataRow("shell echo hello", "-s \"emulator-5554\" shell echo hello")]
   [DataRow("-s other shell echo hello", "-s other shell echo hello")]
   [DataRow("-H localhost -s other shell echo hello", "-H localhost -s other shell echo hello")]
   [DataRow("-Hlocalhost -P5037 -s other shell id", "-Hlocalhost -P5037 -s other shell id")]
   [DataRow("-d shell id", "-d shell id")]
   [DataRow("-e shell id", "-e shell id")]
   [DataRow("-t 1 shell id", "-t 1 shell id")]
   [DataRow("shell echo -s other", "-s \"emulator-5554\" shell echo -s other")]
   public void WithDevice_PreservesExplicitTransport(string arguments, string expected)
   {
      Assert.AreEqual(expected, AdbCommandHelper.WithDevice(arguments, "emulator-5554"));
      Assert.AreEqual(arguments, AdbCommandHelper.WithDevice(arguments, null));
   }

   [TestMethod]
   public void BoundedOutputBuffer_RetainsOnlyLatestCharactersAndResetsTruncation()
   {
      var buffer = new BoundedOutputBuffer(200_000);
      buffer.Append(new string('a', 200_000));
      Assert.AreEqual(200_000, buffer.Length);
      Assert.IsFalse(buffer.WasTruncated);
      buffer.Append("xyz");
      Assert.AreEqual(200_000, buffer.Length);
      Assert.AreEqual(new string('a', 199_997) + "xyz", buffer.ToString());
      Assert.IsTrue(buffer.WasTruncated);
      buffer.Clear();
      Assert.AreEqual(0, buffer.Length);
      Assert.IsFalse(buffer.WasTruncated);
   }

   [TestMethod]
   public async Task RunStreamingAsync_StreamsBothChannelsAndExitCode()
   {
      var executable = Path.Combine(Environment.SystemDirectory, "cmd.exe");
      var stdout = new System.Text.StringBuilder();
      var stderr = new System.Text.StringBuilder();
      var result = await AdbCommandHelper.RunStreamingAsync("/c echo output & echo error 1>&2 & exit /b 7", executable,
         (text, isError) => { (isError ? stderr : stdout).Append(text); return Task.CompletedTask; });

      Assert.AreEqual("output", stdout.ToString().Trim());
      Assert.AreEqual("error", stderr.ToString().Trim());
      Assert.AreEqual(7, result.ExitCode);
      Assert.IsFalse(result.WasStopped);
   }

   [TestMethod]
   public async Task RunStreamingAsync_DeliversOutputBeforeStopped()
   {
      var executable = Path.Combine(Environment.SystemDirectory, "ping.exe");
      using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10));
      var output = new System.Text.StringBuilder();
      var result = await AdbCommandHelper.RunStreamingAsync("-t 127.0.0.1", executable, (text, isError) =>
      {
         if (!isError)
         {
            output.Append(text);
            cancellation.Cancel();
         }
         return Task.CompletedTask;
      }, cancellation.Token);

      Assert.IsTrue(result.WasStopped);
      StringAssert.Contains(output.ToString(), "127.0.0.1");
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
