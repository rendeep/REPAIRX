namespace RepairX;
public static class Logic {
  // Every plausible program path in a startup command; empty means "cannot tell".
  public static List<string> Candidates(string command) {
    var c = command.Trim();
    var list = new List<string>();
    if (c.StartsWith('"')) { var end = c.IndexOf('"', 1); if (end > 1) list.Add(c[1..end]); return list; }
    for (var i = c.IndexOf(".exe", StringComparison.OrdinalIgnoreCase); i >= 0; i = c.IndexOf(".exe", i + 4, StringComparison.OrdinalIgnoreCase))
      if (i + 4 == c.Length || c[i + 4] == ' ') list.Add(c[..(i + 4)]);
    return list;
  }
  public static string Dism(int exit, string text) =>
    exit != 0 ? "unknown" :
    text.Contains("No component store corruption detected") ? "healthy" :
    text.Contains("component store is repairable") ? "repairable" :
    text.Contains("component store cannot be repaired") ? "unrepairable" : "unknown";
}
