using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Bunject.NewYardSystem.Sources
{
  internal class WorldSourceList
  {
    private readonly string listPath;

    public List<string> Paths { get; private set; } = new List<string>();

    public WorldSourceList(string listPath)
    {
      this.listPath = listPath;

      if (!File.Exists(listPath))
        return;

      try
      {
        Paths = JsonConvert.DeserializeObject<List<string>>(File.ReadAllText(listPath)) ?? new List<string>();
      }
      catch (Exception e)
      {
        Debug.LogError($"[BNYS] {listPath} couldn't be read, so it was renamed to .bad and the list starts empty.  {e.Message}");
        File.Copy(listPath, listPath + ".bad", true);
        File.Delete(listPath);
      }
    }

    public void Save()
    {
      File.WriteAllText(listPath, JsonConvert.SerializeObject(Paths, Formatting.Indented));
    }
  }
}
