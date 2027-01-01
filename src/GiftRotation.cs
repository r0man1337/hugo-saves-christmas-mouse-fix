using System.IO;

internal static class GiftRotation
{
    internal const string Original = "94CC3084CE87FA0297B39D8BD0E6E31871A4B1F678116BFB2CB8B3698CE9B8D5";
    internal const string Fixed = "E463E62C6E4D4B162565AEBCA6907A530A32F71D70B9CC7FC3587E84E5102AC7";

    internal static byte[] Apply(byte[] original)
    {
        const int branch = 0x22A3D;
        if (MousePatch.Hash(original) != Original || original[branch] != 0x7E)
            throw new InvalidDataException("Unexpected run.exe. Gift rotation patch cancelled.");

        // The gift conveyor compares timeGetTime() - lastTurn with 1000 ms.
        // Releasing the button clears lastTurn, so a signed comparison blocks
        // even the first click once bit 31 of the millisecond counter is set.
        byte[] result = (byte[])original.Clone();
        result[branch] = 0x76; // JLE -> JBE, same destination and repeat delay
        if (MousePatch.Hash(result) != Fixed)
            throw new InvalidDataException("Gift rotation patch verification failed.");
        return result;
    }
}
