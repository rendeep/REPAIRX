using System.IO;
using System.Text.Json;
using Microsoft.Win32;
namespace RepairX;

public class StartupCheck : IDiagnostic {
  const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
  static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RepairX", "Backups");
  record Backup(string Name, string Value, RegistryValueKind Kind);
  public string Name => "Startup";

  static bool IsMissing(string command) {
    var paths = Logic.Candidates(Environment.ExpandEnvironmentVariables(command));
    return paths.Count > 0 && paths.All(p => Path.IsPathFullyQualified(p) && !p.StartsWith(@"\\")
      && new DriveInfo(Path.GetPathRoot(p)!).IsReady && !File.Exists(p));
  }

  public Task<IReadOnlyList<Issue>> RunAsync(CancellationToken ct) => Task.Run<IReadOnlyList<Issue>>(() => {
    using var k = Registry.CurrentUser.OpenSubKey(Run);
    if (k is null) return [];
    return k.GetValueNames().Where(n => k.GetValue(n) is string s && IsMissing(s))
      .Select(n => new Issue("Low", "Potential", Name, $"Startup target not found: {n}", $"{k.GetValue(n)}", "Remove this startup value (backed up first).", n)).ToList();
  }, ct);

  public static string Fix(string name) {
    using var k = Registry.CurrentUser.OpenSubKey(Run, true) ?? throw new InvalidOperationException("Run key unavailable.");
    if (k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not string value || !IsMissing(value)) return "Skipped: entry changed since the scan.";
    Directory.CreateDirectory(Folder);
    var file = Path.Combine(Folder, $"{DateTime.UtcNow:yyyyMMddHHmmssfff}.json");
    var backup = new Backup(name, value, k.GetValueKind(name));
    File.WriteAllText(file, JsonSerializer.Serialize(backup));
    if (JsonSerializer.Deserialize<Backup>(File.ReadAllText(file)) != backup) throw new IOException("Backup verification failed.");
    k.DeleteValue(name);
    return k.GetValue(name) is null ? "Removed and verified." : "Failed: value still present.";
  }

  public static string RestoreLast() {
    var file = Directory.Exists(Folder) ? Directory.GetFiles(Folder, "*.json").Order().LastOrDefault() : null;
    if (file is null) return "No backup to restore.";
    var b = JsonSerializer.Deserialize<Backup>(File.ReadAllText(file))!;
    using var k = Registry.CurrentUser.CreateSubKey(Run);
    if (k.GetValue(b.Name) is not null) return $"Not restored: {b.Name} already exists.";
    k.SetValue(b.Name, b.Value, b.Kind);
    File.Move(file, file + ".restored");
    return $"Restored {b.Name}.";
  }
}
