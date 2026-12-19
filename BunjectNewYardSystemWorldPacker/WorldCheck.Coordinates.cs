using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Linq;

namespace Bunject.NewYardSystem.WorldPacker
{
  public partial class WorldCheck
  {
    private const int MinCoordinate = 0;
    private const int MaxXCoordinate = 14;
    private const int MaxYCoordinate = 8;

    internal void CheckCoordinate(JToken value, string where)
    {
      if (value == null || value.Type == JTokenType.Null)
        return;

      if (value is JArray pair && pair.Count == 2 && pair.All(v => v.Type == JTokenType.Integer))
      {
        var x = pair[0].Value<int>();
        var y = pair[1].Value<int>();

        if (x < MinCoordinate || x > MaxXCoordinate || y < MinCoordinate || y > MaxYCoordinate)
        {
          Problems.Add($"{where} {value.Path} {value.ToString(Formatting.None)} is out of bounds. Accepted coordinate range: [{MinCoordinate}, {MinCoordinate}] to [{MaxXCoordinate}, {MaxYCoordinate}].");
        }
      }
      else
      {
        Problems.Add($"{where} {value.Path} should be a coordinate like [3, 4], it has {value.ToString(Formatting.None)}.");
      }
    }

    internal void CheckRelativeCoordinate(JToken value, string where)
    {
      if (value == null || value.Type == JTokenType.Null)
        return;

      if (!(value is JArray pair && pair.Count == 2 && pair.All(v => v.Type == JTokenType.Integer)))
      {
        Problems.Add($"{where} {value.Path} should be a coordinate like [3, 4], it has {value.ToString(Formatting.None)}.");
      }
    }
  }
}
