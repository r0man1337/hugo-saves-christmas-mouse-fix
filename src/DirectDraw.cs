using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;

internal static class DirectDraw
{
    internal const string DllHash = "85E0F7D530DFDA134793A57CB3E76B0287DCC96892EE57162DD68F47283B03A9";
    const string ZipHash = "0B13AB89A64C9918189B1DADD449EF6ED3CB3B7B19CABD96D8ADBD95505BB908";
    const string Url = "https://github.com/FunkyFr3sh/cnc-ddraw/releases/download/v7.1.0.0/cnc-ddraw.zip";

    internal static byte[] GetWrapper()
    {
        if (File.Exists("ddraw.dll"))
        {
            byte[] existing = File.ReadAllBytes("ddraw.dll");
            if (MousePatch.Hash(existing) != DllHash)
                throw new InvalidDataException("A different ddraw.dll is installed. Move it out of the game folder first.");
            return existing;
        }

        byte[] zip;
        if (File.Exists("cnc-ddraw.zip"))
            zip = File.ReadAllBytes("cnc-ddraw.zip");
        else
        {
            Console.WriteLine("Downloading cnc-ddraw 7.1.0.0 from the official GitHub release...");
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.UserAgent] = "HugoMouseFix/1.1";
                try { zip = client.DownloadData(Url); }
                catch (WebException ex)
                {
                    throw new IOException(ex.Message + "\nFor offline setup, put cnc-ddraw.zip next to the installer.\n" + Url);
                }
            }
        }

        if (MousePatch.Hash(zip) != ZipHash)
            throw new InvalidDataException("Unexpected cnc-ddraw.zip. Use the official 7.1.0.0 release.\n" + Url);
        using (var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read))
        using (var input = archive.GetEntry("ddraw.dll").Open())
        using (var output = new MemoryStream())
        {
            input.CopyTo(output);
            byte[] dll = output.ToArray();
            if (MousePatch.Hash(dll) != DllHash)
                throw new InvalidDataException("Unexpected ddraw.dll in the archive.");
            return dll;
        }
    }

    // Supply explicit defaults for the important settings even on a fresh install.
    internal static readonly byte[] Settings = Encoding.ASCII.GetBytes(string.Join("\r\n", new[] {
        "[ddraw]", "renderer=auto", "shader=Bilinear", "maxgameticks=0", "singlecpu=true",
        "nonexclusive=true", "d3d9_filter=2", "keyunlockcursor1=0x09", "",
        "[run]", "windowed=true", "fullscreen=true", "maintas=true", "adjmouse=true",
        "devmode=false", "hook=3", "savesettings=0", "width=0", "height=0",
        "border=false", "resizable=false", "minfps=30", ""
    }));
}
