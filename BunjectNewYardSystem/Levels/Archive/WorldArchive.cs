using SharpCompress.Archives;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Bunject.NewYardSystem.Levels.Archive
{
  public class WorldArchive
  {
    private readonly Dictionary<string, byte[]> entries = new Dictionary<string, byte[]>();

    public IEnumerable<string> EntryNames => entries.Keys;

    private const long MaxUnpackedBytes = 64 * 1024 * 1024;
    private const int CopyBufferSize = 80 * 1024;

    public static WorldArchive Load(string path)
    {
      var result = new WorldArchive();
      var buffer = new byte[CopyBufferSize];
      long total = 0;

      using (var archive = ArchiveFactory.OpenArchive(path))
      {
        foreach (var entry in archive.Entries.Where(e => !e.IsDirectory))
        {
          using (var stream = entry.OpenEntryStream())
          using (var memory = new MemoryStream())
          {
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
              total += read;
              if (total > MaxUnpackedBytes)
                throw new InvalidDataException("Archive unpacks to more than 64 MB.");
              memory.Write(buffer, 0, read);
            }
            result.entries[entry.Key.Replace('\\', '/')] = memory.ToArray();
          }
        }
      }

      return result;
    }

    public Stream Open(string name)
    {
      return entries.TryGetValue(name, out var bytes) ? new MemoryStream(bytes, false) : null;
    }
  }
}
