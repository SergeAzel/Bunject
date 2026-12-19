using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.IO;

namespace Bunject.NewYardSystem.WorldPacker
{
  public partial class WorldCheck
  {
    internal T Read<T>(string path, string name, out JToken token, out List<string> unknownFields) where T : class
    {
      unknownFields = new List<string>();
      token = ParseObject(path, name);
      if (token == null)
        return null;

      try
      {
        return token.ToObject<T>(GetSerializer(unknownFields));
      }
      catch (JsonException e)
      {
        Problems.Add($"{name} has a value of the wrong type: {e.Message}");
        return null;
      }
    }

    private JToken ParseObject(string path, string name)
    {
      JToken token;
      try
      {
        token = JToken.Parse(File.ReadAllText(path), new JsonLoadSettings { CommentHandling = CommentHandling.Ignore });
      }
      catch (JsonException e)
      {
        Problems.Add($"{name} could not be parsed as JSON: {e.Message}");
        return null;
      }

      if (!(token is JObject))
      {
        Problems.Add($"{name} is JSON, but not a JSON object. Please wrap the whole file in curly braces.");
        return null;
      }
      return token;
    }

    private static JsonSerializer GetSerializer(List<string> found)
    {
      var settings = new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error };

      settings.Error += (sender, args) =>
      {
        if (args.ErrorContext.Error.Message.StartsWith("Could not find member"))
        {
          // If it's a "could not find member" error, collect it as an unknown field.
          if (!IsEditorField(args.ErrorContext.Member?.ToString()))
            found.Add(args.ErrorContext.Path);
          args.ErrorContext.Handled = true;
        }
      };

      return JsonSerializer.Create(settings);
    }

    private static bool IsEditorField(string name) => name?.StartsWith("BunEditor_") == true;
  }
}
