using System;
using System.IO;
using System.Reflection;

[assembly: AssemblyTitle("Hugo Saves Christmas Mouse Fix")]
[assembly: AssemblyVersion("1.0.0.0")]

internal static class Program
{
    const string Backup = "HugoMouseFix-backup";
    const string Manifest = Backup + "/original.sha256";
    static readonly string[] Files = { "gfxdirx.dll", "ddraw.dll", "ddraw.ini" };
    static readonly string[] Installed = { MousePatch.Fixed, DirectDraw.DllHash, MousePatch.Hash(DirectDraw.Settings) };

    static int Main(string[] args)
    {
        bool interactive = args.Length == 0;
        try
        {
            Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
            Console.WriteLine("Hugo Saves Christmas | Mouse & Fullscreen Fix 1.0\n");
            Console.WriteLine("Game folder: " + Directory.GetCurrentDirectory());
            if (!File.Exists("run.exe") || !File.Exists("gfxdirx.dll"))
                throw new IOException("Extract HugoMouseFix.exe into the game folder next to run.exe and gfxdirx.dll.");

            string action;
            if (interactive)
            {
                Console.WriteLine("\nClose the game before continuing.");
                Console.WriteLine("1  Install (backs up files and fetches cnc-ddraw from GitHub if needed)");
                Console.WriteLine("2  Restore original files");
                Console.Write("\nEnter 1 or 2, or press Enter to cancel: ");
                action = Console.ReadLine();
                if (string.IsNullOrEmpty(action)) return 0;
            }
            else action = args[0];

            if (action == "1" || action == "--install") Install();
            else if (action == "2" || action == "--restore") Restore();
            else throw new ArgumentException("Choose 1 (install) or 2 (restore).");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("\nCould not finish: " + ex.Message);
            if (ex is UnauthorizedAccessException)
                Console.Error.WriteLine("Try a writable copy of the game in your Documents folder.");
            return 1;
        }
        finally
        {
            if (interactive) { Console.Write("\nPress Enter to close."); Console.ReadLine(); }
        }
    }

    static string Digest(string path)
    {
        return File.Exists(path) ? MousePatch.Hash(File.ReadAllBytes(path)) : "-";
    }

    static void CheckFiles()
    {
        foreach (string file in Files)
        {
            if (Directory.Exists(file)) throw new IOException("Expected a file at " + file);
            if (!File.Exists(file)) continue;
            if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Move linked file out of the game folder first: " + file);
            using (File.Open(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        }
    }

    static void Replace(string file, byte[] data)
    {
        string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temp, data);
            if (File.Exists(file)) File.Replace(temp, file, null);
            else File.Move(temp, file);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    static void Install()
    {
        if (Directory.Exists(Backup))
        {
            if (File.Exists(Manifest) && Digest(Files[0]) == MousePatch.Fixed &&
                Digest(Files[1]) == Installed[1] && Digest(Files[2]) == Installed[2])
            {
                Console.WriteLine("Already installed. Start the game with run.exe.");
                return;
            }
            throw new IOException("Backup already exists. Use Restore first or check " + Backup + ".");
        }

        byte[] patched = MousePatch.Apply(File.ReadAllBytes(Files[0]));
        CheckFiles();
        byte[][] desired = { patched, DirectDraw.GetWrapper(), DirectDraw.Settings };
        string[] before = Array.ConvertAll(Files, Digest);
        if (before[0] != MousePatch.Original || (before[1] != "-" && before[1] != DirectDraw.DllHash))
            throw new IOException("Game files changed during setup. Try again.");

        Directory.CreateDirectory(Backup);
        for (int i = 0; i < Files.Length; ++i)
        {
            if (before[i] == "-") continue;
            string copy = Path.Combine(Backup, Files[i]);
            File.Copy(Files[i], copy);
            if (Digest(copy) != before[i]) throw new IOException("Backup verification failed.");
        }
        File.WriteAllLines(Manifest, before);
        try
        {
            for (int i = 0; i < Files.Length; ++i)
            {
                if (Digest(Files[i]) != before[i]) throw new IOException("File changed: " + Files[i]);
                if (before[i] != Installed[i]) Replace(Files[i], desired[i]);
                if (Digest(Files[i]) != Installed[i]) throw new IOException("Verification failed: " + Files[i]);
            }
        }
        catch
        {
            Console.Error.WriteLine("Installation interrupted. Attempting to restore the backup.");
            Restore();
            throw;
        }
        Console.WriteLine("\nInstalled. Open run.exe directly to play.\nBackup: " + Backup);
    }

    static void Restore()
    {
        if (!File.Exists(Manifest)) throw new IOException("No complete backup found in " + Backup + ".");
        if ((File.GetAttributes(Backup) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Cannot restore from a linked directory.");
        string[] before = File.ReadAllLines(Manifest);
        if (before.Length != Files.Length || before[0] != MousePatch.Original ||
            (before[1] != "-" && before[1] != DirectDraw.DllHash))
            throw new InvalidDataException("Unexpected backup manifest.");
        CheckFiles();
        // Validate every file before altering any of them. A partial restore can be retried.
        for (int i = 0; i < Files.Length; ++i)
        {
            if (Digest(Path.Combine(Backup, Files[i])) != before[i])
                throw new IOException("Missing or modified backup: " + Files[i]);
            string current = Digest(Files[i]);
            if (current != "-" && current != Installed[i] && current != before[i])
                throw new IOException(Files[i] + " changed after setup. Move it to a safe location and retry.");
        }
        for (int i = 0; i < Files.Length; ++i)
        {
            string file = Files[i];
            if (Digest(file) == before[i]) continue;
            if (before[i] == "-") File.Delete(file);
            else Replace(file, File.ReadAllBytes(Path.Combine(Backup, file)));
            if (Digest(file) != before[i]) throw new IOException("Restore failed for " + file);
        }
        string archive = Backup + "-restored-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        Directory.Move(Backup, archive);
        Console.WriteLine("Original files restored. Backup kept in " + archive + ".");
    }
}
