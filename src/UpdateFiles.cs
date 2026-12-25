using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

// The part of the updater that needs neither the game nor the internet: reading update.txt and swapping files.
public class UpdateFiles
{
    // Only plain dll and png names, so an update can never write outside the mod's folder or touch config.txt.
    static readonly Regex SafeName = new Regex(@"^[A-Za-z0-9_]{1,60}\.(dll|png)$");
    static readonly Regex Sha256Text = new Regex("^[0-9a-f]{64}$");

    public Version Version;
    public readonly Dictionary<string, string> Hashes = new Dictionary<string, string>(); // file name -> SHA-256

    // update.txt: "version=1.2.3" and one "file=Name.dll|<sha256>" per file. Null if anything looks wrong.
    public static UpdateFiles Parse(string text)
    {
        UpdateFiles u = new UpdateFiles();
        foreach (string raw in (text ?? "").Replace("\r", "").Split('\n'))
        {
            string line = raw.Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith("version=", StringComparison.Ordinal))
            {
                if (u.Version != null || !Version.TryParse(line.Substring(8), out u.Version)) return null;
            }
            else if (line.StartsWith("file=", StringComparison.Ordinal))
            {
                int bar = line.IndexOf('|');
                if (bar < 0) return null;
                string name = line.Substring(5, bar - 5), hash = line.Substring(bar + 1);
                if (!SafeName.IsMatch(name) || !Sha256Text.IsMatch(hash) || u.Hashes.ContainsKey(name)) return null;
                u.Hashes[name] = hash;
            }
            else return null;
        }
        return u.Version != null && u.Hashes.Count > 0 ? u : null;
    }

    public bool IsNewerThan(string installed)
    {
        return Version > new Version(installed);
    }

    public bool Matches(string name, byte[] data)
    {
        return data != null && Hash(data) == Hashes[name];
    }

    public static string Hash(byte[] data)
    {
        using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
    }

    // All files or none: if one cannot be replaced, the ones already done are put back.
    public static void Install(string folder, Dictionary<string, byte[]> files)
    {
        foreach (KeyValuePair<string, byte[]> f in files) File.WriteAllBytes(Path.Combine(folder, f.Key + ".new"), f.Value);
        List<string> done = new List<string>();
        try
        {
            foreach (string name in files.Keys)
            {
                string path = Path.Combine(folder, name);
                File.Delete(path + ".old");
                // A dll in use cannot be overwritten, but it can be renamed.
                if (File.Exists(path)) File.Move(path, path + ".old");
                done.Add(path);
                File.Move(path + ".new", path);
            }
        }
        catch
        {
            foreach (string path in done)
            {
                if (!File.Exists(path + ".old")) { File.Delete(path); continue; }
                File.Delete(path);
                File.Move(path + ".old", path);
            }
            foreach (string name in files.Keys) File.Delete(Path.Combine(folder, name + ".new"));
            throw;
        }
    }

    // Leftovers of the previous update. A file still in use is left for next time.
    public static void CleanUp(string folder)
    {
        foreach (string pattern in new[] { "*.old", "*.new" })
            foreach (string path in Directory.GetFiles(folder, pattern))
                try { File.Delete(path); } catch (Exception) { }
    }

    public static bool IsEnabled(string configPath)
    {
        if (!File.Exists(configPath)) return true;
        foreach (string line in File.ReadAllLines(configPath))
            if (line.Replace(" ", "").Trim().Equals("AutoUpdate=false", StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }
}
