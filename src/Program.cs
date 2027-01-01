using System;
using System.IO;
using System.Reflection;

[assembly: AssemblyTitle("Hugo Saves Christmas Mouse Fix")]
[assembly: AssemblyVersion("1.1.0.0")]

internal static class Program
{
    const string Backup = "HugoMouseFix-backup";
    const string Manifest = Backup + "/original.sha256";
    // Three lines represent a v1.0 or graphics-only backup. A fourth line
    // records ownership of run.exe only when we actually patch that file.
    const int GraphicsFiles = 3;
    static readonly string[] Files = { "gfxdirx.dll", "ddraw.dll", "ddraw.ini", "run.exe" };
    static readonly string[] Installed = { MousePatch.Fixed, DirectDraw.DllHash, MousePatch.Hash(DirectDraw.Settings), GiftRotation.Fixed };

    static int Main(string[] args)
    {
        bool interactive = args.Length == 0;
        try
        {
            Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
            Console.WriteLine("Hugo Saves Christmas | Mouse & Fullscreen Fix 1.1.0\n");
            Console.WriteLine("Game folder: " + Directory.GetCurrentDirectory());
            if (!File.Exists(Manifest) && (!File.Exists("run.exe") || !File.Exists("gfxdirx.dll")))
                throw new IOException("Extract HugoMouseFix.exe into the game folder next to run.exe and gfxdirx.dll.");

            string action;
            if (interactive)
            {
                Console.WriteLine("\nClose the game before continuing.");
                Console.WriteLine("1  Install or update (includes gift rotation for supported run.exe)");
                Console.WriteLine("   Backs up files and fetches cnc-ddraw from GitHub if needed.");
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

    static void CheckFiles(int count)
    {
        for (int i = 0; i < count; i++)
        {
            string file = Files[i];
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

    static bool NeedsRotation(string hash)
    {
        if (hash == GiftRotation.Original) return true;
        if (hash == "-") throw new IOException("Missing run.exe.");
        if (hash == GiftRotation.Fixed)
            Console.WriteLine("Gift rotation fix already present.");
        else
            Console.WriteLine("Skipping gift rotation for unknown run.exe. SHA-256: " + hash);
        return false;
    }

    static void Update()
    {
        string[] before = ValidateBackup();
        for (int i = 0; i < GraphicsFiles; i++)
            if (Digest(Files[i]) != Installed[i])
                throw new IOException("Incomplete installation. Restore first.");

        string hash = Digest("run.exe");
        if (NeedsRotation(hash))
        {
            CheckFiles(Files.Length);
            byte[] patched = GiftRotation.Apply(File.ReadAllBytes("run.exe"));
            if (before.Length == GraphicsFiles)
            {
                // Keep the original v1.0 backups. Record the new backup before
                // changing the game so an interrupted upgrade can be retried.
                string copy = Path.Combine(Backup, "run.exe");
                if (!File.Exists(copy)) File.Copy("run.exe", copy);
                if (Digest(copy) != GiftRotation.Original)
                    throw new IOException("Unexpected run.exe in the backup folder.");
                string manifest = string.Join("\r\n", before) + "\r\n" + GiftRotation.Original + "\r\n";
                Replace(Manifest, System.Text.Encoding.ASCII.GetBytes(manifest));
            }
            if (Digest("run.exe") != GiftRotation.Original) throw new IOException("Game changed during setup.");
            Replace("run.exe", patched);
            if (Digest("run.exe") != GiftRotation.Fixed)
                throw new IOException("Verification failed. Original run.exe is in " + Backup + ".");
            Console.WriteLine("Gift rotation fixed. Start the game with run.exe.");
        }
        else Console.WriteLine("Mouse and fullscreen fix already installed.");
    }

    static void Install()
    {
        if (Directory.Exists(Backup)) { Update(); return; }

        byte[] patched = MousePatch.Apply(File.ReadAllBytes(Files[0]));
        string[] before = Array.ConvertAll(Files, Digest);
        bool rotate = NeedsRotation(before[GraphicsFiles]);
        if (!rotate) Array.Resize(ref before, GraphicsFiles);
        CheckFiles(before.Length);
        byte[][] desired = { patched, DirectDraw.GetWrapper(), DirectDraw.Settings,
                             rotate ? GiftRotation.Apply(File.ReadAllBytes("run.exe")) : null };
        if (before[0] != MousePatch.Original || (before[1] != "-" && before[1] != DirectDraw.DllHash))
            throw new IOException("Game files changed during setup. Try again.");

        Directory.CreateDirectory(Backup);
        for (int i = 0; i < before.Length; ++i)
        {
            if (before[i] == "-") continue;
            string copy = Path.Combine(Backup, Files[i]);
            File.Copy(Files[i], copy);
            if (Digest(copy) != before[i]) throw new IOException("Backup verification failed.");
        }
        File.WriteAllLines(Manifest, before);
        try
        {
            for (int i = 0; i < before.Length; ++i)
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
        if (rotate) Console.WriteLine("Gift rotation fixed.");
        Console.WriteLine("\nInstalled. Open run.exe directly to play.\nBackup: " + Backup);
    }

    static string[] ValidateBackup()
    {
        if (!File.Exists(Manifest)) throw new IOException("No complete backup found in " + Backup + ".");
        if ((File.GetAttributes(Backup) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Cannot restore from a linked directory.");
        string[] before = File.ReadAllLines(Manifest);
        if ((before.Length != GraphicsFiles && before.Length != Files.Length) ||
            (before.Length == Files.Length && before[GraphicsFiles] != GiftRotation.Original) ||
            before[0] != MousePatch.Original ||
            (before[1] != "-" && before[1] != DirectDraw.DllHash))
            throw new InvalidDataException("Unexpected backup manifest.");
        // Validate every file before altering any of them. A partial restore can be retried.
        for (int i = 0; i < before.Length; ++i)
        {
            if (Digest(Path.Combine(Backup, Files[i])) != before[i])
                throw new IOException("Missing or modified backup: " + Files[i]);
            string current = Digest(Files[i]);
            if (current != "-" && current != Installed[i] && current != before[i])
                throw new IOException(Files[i] + " changed after setup. Move it to a safe location and retry.");
        }
        return before;
    }

    static void Restore()
    {
        string[] before = ValidateBackup();
        CheckFiles(before.Length);
        for (int i = 0; i < before.Length; ++i)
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
