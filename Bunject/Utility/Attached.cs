using System.Runtime.CompilerServices;

namespace Bunject.Utility
{
  internal static class Attached<TData> where TData : class, new()
  {
    internal static readonly ConditionalWeakTable<object, TData> Table = new ConditionalWeakTable<object, TData>();
  }

  public static class AttachedExtensions
  {
    public static TData GetAttached<TData>(this object owner) where TData : class, new()
    {
      return Attached<TData>.Table.GetValue(owner, _ => new TData());
    }

    public static bool TryGetAttached<TData>(this object owner, out TData data) where TData : class, new()
    {
      if (owner == null)
      {
        data = null;
        return false;
      }
      return Attached<TData>.Table.TryGetValue(owner, out data);
    }
  }
}
