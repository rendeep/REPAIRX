using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using Microsoft.Win32;
namespace RepairX;

public record Issue(string Severity, string Status, string Category, string Title, string Detail, string Action, string? StartupValue = null);
public interface IDiagnostic { string Name { get; } Task<IReadOnlyList<Issue>> RunAsync(CancellationToken ct); }

public class StorageCheck : IDiagnostic {
  public string Name => "Storage";
  public Task<IReadOnlyList<Issue>> RunAsync(CancellationToken ct) => Task.Run<IReadOnlyList<Issue>>(() =>
    DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady && d.AvailableFreeSpace < d.TotalSize / 10)
      .Select(d => new Issue("Medium", "Warning", Name, $"Low free space on {d.Name}",
        $"{d.AvailableFreeSpace / 1073741824.0:F1} GB free (under 10%).", "Review large files. Nothing is deleted automatically.")).ToList(), ct);
}

public class FirewallCheck : IDiagnostic {
  public string Name => "Security";
  public Task<IReadOnlyList<Issue>> RunAsync(CancellationToken ct) => Task.Run<IReadOnlyList<Issue>>(() => {
    var found = new List<Issue>();
    foreach (var p in new[] { "DomainProfile", "StandardProfile", "PublicProfile" }) {
      using var k = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\{p}");
      if (k?.GetValue("EnableFirewall") is int v && v == 0)
        found.Add(new("High", "Potential", Name, $"Windows Firewall off: {p}", "Local setting is disabled. Group policy or another firewall may apply.", "Check Windows Security > Firewall."));
    }
    return found;
  }, ct);
}

public class ComponentStoreCheck : IDiagnostic {
  public string Name => "System files";
  public async Task<IReadOnlyList<Issue>> RunAsync(CancellationToken ct) {
    using var id = WindowsIdentity.GetCurrent();
    if (!new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator))
      return [new("Informational", "Not checked", Name, "Component store not checked", "DISM requires administrator rights.", "Run REPAIRX as administrator and scan again.")];
    var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "Dism.exe")) { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
    foreach (var a in new[] { "/Online", "/Cleanup-Image", "/CheckHealth", "/English" }) psi.ArgumentList.Add(a);
    using var proc = Process.Start(psi)!;
    string text;
    try { text = await proc.StandardOutput.ReadToEndAsync(ct); await proc.WaitForExitAsync(ct); }
    catch (OperationCanceledException) { proc.Kill(); throw; }
    return Logic.Dism(proc.ExitCode, text) switch {
      "healthy" => [],
      "repairable" => [new("High", "Confirmed", Name, "Component store corruption", "DISM reports repairable corruption.", "As administrator: DISM /Online /Cleanup-Image /RestoreHealth, then sfc /scannow.")],
      "unrepairable" => [new("Critical", "Confirmed", Name, "Component store cannot be repaired", "DISM reports it cannot repair the store.", "Back up your files, then consider an in-place Windows repair install.")],
      _ => [new("Medium", "Warning", Name, "DISM result needs review", $"Exit code {proc.ExitCode}.", @"Review C:\Windows\Logs\DISM\dism.log.")]
    };
  }
}
