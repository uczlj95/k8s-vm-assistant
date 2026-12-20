using System.Text.RegularExpressions;

static class InteractiveCommand {
    // Automatic handling is limited to direct editor invocations.
    static readonly Regex Editor = new Regex(
        @"^(?:sudo\s+(?:-E\s+)?|env\s+)?(?:/(?:usr/)?(?:local/)?bin/)?(?:vi|vim|vimdiff|view|nvim|nano)(?:\s|$)",
        RegexOptions.CultureInvariant);

    public static bool IsEditor(string text) {
        return Editor.IsMatch(text.Trim());
    }

    // Pass one argument to ssh.exe using Windows argv quoting. No local cmd shell.
    public static string Quote(string value) {
        var result=new System.Text.StringBuilder("\"");
        int slashes=0;
        foreach(char c in value){
            if(c=='\\'){slashes++;continue;}
            if(c=='"')result.Append('\\',slashes*2+1);
            else result.Append('\\',slashes);
            result.Append(c);
            slashes=0;
        }
        return result.Append('\\',slashes*2).Append('"').ToString();
    }

    public static string Arguments(Node node,string text) {
        string remote=text.Trim().Replace("\r","")+"\nexec bash -il";
        return "-tt -o StrictHostKeyChecking=yes "+node.Options+node.Target+" "+Quote(remote);
    }
}
