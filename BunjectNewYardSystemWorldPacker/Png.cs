using System.Linq;

namespace Bunject.NewYardSystem.WorldPacker
{
  public static class Png
  {
    private static readonly byte[] signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    public static bool TryReadSize(byte[] bytes, out int width, out int height)
    {
      width = height = 0;

      // Check if it's the kind of file we're expecting
      if (bytes.Length < 24 || !bytes.Take(8).SequenceEqual(signature))
        return false;

      // reconstruct width/height values from bytes
      width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
      height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];

      return true;
    }
  }
}
