using RepairX;
var failed = 0; var total = 0;
void Eq(string got, string want) { total++; if (got != want) { failed++; Console.WriteLine($"FAIL got '{got}' want '{want}'"); } }
string C(string s) => string.Join("|", Logic.Candidates(s));
Eq(C("\"C:\\A B\\x.exe\" -s"), "C:\\A B\\x.exe");
Eq(C("C:\\A B\\x.EXE /q"), "C:\\A B\\x.EXE");
Eq(C("C:\\my.exec\\app.exe"), "C:\\my.exec\\app.exe");
Eq(C("\"unterminated"), "");
Eq(C("\""), "");
Eq(C("script.cmd"), "");
Eq(C(""), "");
Eq(Logic.Dism(0, "No component store corruption detected."), "healthy");
Eq(Logic.Dism(0, "The component store is repairable."), "repairable");
Eq(Logic.Dism(0, "The component store cannot be repaired."), "unrepairable");
Eq(Logic.Dism(87, "No component store corruption detected."), "unknown");
Eq(Logic.Dism(0, ""), "unknown");
Console.WriteLine($"{total - failed}/{total} passed");
return failed == 0 ? 0 : 1;
