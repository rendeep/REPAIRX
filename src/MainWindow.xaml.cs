using System.Windows;
namespace RepairX;

public partial class MainWindow : Window {
  CancellationTokenSource? cts;
  public MainWindow() => InitializeComponent();

  async void Scan(object s, RoutedEventArgs e) => await ScanAsync();

  async Task ScanAsync() {
    using var source = cts = new();
    Busy(true);
    var issues = new List<Issue>();
    IDiagnostic[] checks = [new StorageCheck(), new FirewallCheck(), new StartupCheck(), new ComponentStoreCheck()];
    try {
      for (var i = 0; i < checks.Length; i++) {
        Status.Text = $"Checking {checks[i].Name} ({i + 1}/{checks.Length})…";
        try { issues.AddRange(await checks[i].RunAsync(source.Token)); }
        catch (Exception ex) when (ex is not OperationCanceledException) {
          issues.Add(new("Informational", "Not checked", checks[i].Name, "Check failed", ex.Message, "Scan again."));
        }
      }
      Status.Text = $"Scan finished. {issues.Count} finding(s) from {checks.Length} checks. This is not a full health assessment.";
    }
    catch (OperationCanceledException) { Status.Text = "Scan cancelled. Results are partial."; }
    finally { Results.ItemsSource = issues; Busy(false); }
  }

  void Busy(bool busy) {
    ScanButton.IsEnabled = FixButton.IsEnabled = RestoreButton.IsEnabled = !busy;
    CancelButton.IsEnabled = busy;
  }
  void Cancel(object s, RoutedEventArgs e) => cts?.Cancel();

  async void Fix(object s, RoutedEventArgs e) {
    if (Results.SelectedItem is not Issue { StartupValue: { } name }) { Status.Text = "Select a startup finding. Other findings have no automatic repair yet."; return; }
    if (MessageBox.Show($"Remove startup entry '{name}'? A backup is saved first.", "Confirm repair", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
    string result;
    try { result = StartupCheck.Fix(name); } catch (Exception ex) { result = $"Repair failed: {ex.Message}"; }
    await ScanAsync();
    Status.Text = result;
  }

  async void Restore(object s, RoutedEventArgs e) {
    string result;
    try { result = StartupCheck.RestoreLast(); } catch (Exception ex) { result = $"Restore failed: {ex.Message}"; }
    await ScanAsync();
    Status.Text = result;
  }
}
