using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

internal static class MousePatch
{
    internal const string Original = "4279596FA8D21802CE2B3FD87C97A22EBD355F17BCBE1B4FF67B44905FF63F31";
    internal const string Fixed = "D8393EEBEEE614F461781FB235FD1AB8336778F8E196B3B901B4452357BF878F";

    internal static string Hash(byte[] data)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
    }

    internal static byte[] Apply(byte[] original)
    {
        string hash = Hash(original);
        if (hash == Fixed)
            throw new InvalidDataException("This graphics DLL is already patched.");
        if (hash != Original)
            throw new InvalidDataException("Unsupported gfxdirx.dll. SHA-256: " + hash +
                "\nPlease include this hash and your edition in a GitHub issue. Keep the DLL private.");

        // Only this exact build has matching file offsets and RVAs here.
        const int site = 0x2FE3, helper = 0xC870, name = 0xC8D0;
        const int returnAddress = site + 5;
        const int user32 = 0xE818, getModuleHandle = 0xD1D8, getProcAddress = 0xD1D4;
        byte[] result = (byte[])original.Clone();
        using (var stream = new MemoryStream(result))
        using (var w = new BinaryWriter(stream))
        {
            // Extend .text's virtual size into its existing zero padding.
            stream.Position = 0x1E0;
            w.Write(0xB8DD);
            stream.Position = site;
            w.Write((byte)0xE8);                     // call helper
            w.Write(helper - returnAddress);
            w.Write((byte)0x90);

            // MouseProc has already rejected negative hook codes and saved ESI.
            // Use the return address as a base so the DLL can be relocated.
            stream.Position = helper;
            w.Write(new byte[] { 0x53, 0x50, 0x51, 0x52 }); // save ebx, eax, ecx, edx
            w.Write(new byte[] { 0x8B, 0x5C, 0x24, 0x10 });
            w.Write(new byte[] { 0x8D, 0x83 });
            w.Write(user32 - returnAddress);
            w.Write(new byte[] { 0x50, 0xFF, 0x93 });
            w.Write(getModuleHandle - returnAddress);
            w.Write(new byte[] { 0x8D, 0x8B });
            w.Write(name - returnAddress);
            w.Write(new byte[] { 0x51, 0x50, 0xFF, 0x93 });
            w.Write(getProcAddress - returnAddress);

            // cnc-ddraw hook=3 supplies GetCursorPos in game coordinates.
            // lParam at esp+0x24 points to MOUSEHOOKSTRUCT, which starts with POINT.
            w.Write(new byte[] { 0x85, 0xC0, 0x74, 0x06 }); // skip if unresolved
            w.Write(new byte[] { 0xFF, 0x74, 0x24, 0x24, 0xFF, 0xD0 });
            w.Write(new byte[] { 0x5A, 0x59, 0x58, 0x5B });
            w.Write(original, site, 6);              // replay displaced instruction
            w.Write((byte)0xC3);
            stream.Position = name;
            w.Write(Encoding.ASCII.GetBytes("GetCursorPos\0"));
        }
        if (Hash(result) != Fixed)
            throw new InvalidDataException("Patched DLL verification failed.");
        return result;
    }
}
