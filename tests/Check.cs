using System;
using System.IO;
using System.Linq;

class Check {
    static void Require(bool value, string description) {
        if (!value) throw new Exception(description);
    }

    static int Main() {
        try {
            CheckConfiguration();
            CheckRemoteService();
            Console.WriteLine("All tests passed.");
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    static void CheckConfiguration() {
        string[] rows = { "10.20.30.40|student|2222", "-", "10.20.30.40|root|22" };
        Node[] parsed = Node.Decode(rows);
        Require(parsed[1] == null && parsed[0].Target == "student@10.20.30.40" &&
            parsed[0].Options.Contains("Port=2222 "), "Node values");
        foreach (string bad in new[] { "-", "10.20.30.40|a|22", "10.20.30.500|a|22", "10.0.0.1|a|65536", "10.0.0.2|-x|22" }) {
            bool rejected = false;
            try { Node.Decode(new[] { bad, "-", bad == "-" ? "-" : rows[2] }); }
            catch (ArgumentException) { rejected = true; }
            Require(rejected, "Invalid configuration accepted: " + bad);
        }

        string original = ConfigStore.FileName;
        string temp = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".txt");
        ConfigStore.FileName = temp;
        try {
            ConfigStore.Save(parsed, parsed);
            ConfigStore.Save(parsed, parsed);
            Require(rows.SequenceEqual(File.ReadAllLines(temp)), "Configuration round trip");
            var saved = (Node[])parsed.Clone();
            saved[1] = parsed[0];
            ConfigStore.Save(parsed, saved);
            Node[] stored;
            var loaded = ConfigStore.Load(out stored);
            Require(loaded[1] == null && stored[1].Address == parsed[0].Address, "Disabled node must retain settings");
        } finally {
            ConfigStore.FileName = original;
            if (File.Exists(temp)) File.Delete(temp);
        }
        Console.WriteLine("Connection settings checks passed.");
    }

    static void CheckRemoteService() {
        Require(RemoteService.Quote(@"C:\test folder\data.yaml") == "\"C:\\test folder\\data.yaml\"", "Path quoting");
        using (var service = new RemoteService()) {
            string executable = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            var result = service.Run(executable, "/d /c \"echo output & echo error 1>&2 & exit /b 7\"", null, null).GetAwaiter().GetResult();
            Require(result.ExitCode == 7 && result.Output.Contains("output") && result.Error.Contains("error"),
                "Command feedback");
            Require(!service.Busy, "Finished process was retained");
            result = service.Run(executable, "/d /c exit /b 0", null, null).GetAwaiter().GetResult();
            Require(result.ExitCode == 0, "Second operation failed");
        }
        Console.WriteLine("Process feedback checks passed.");
    }
}
