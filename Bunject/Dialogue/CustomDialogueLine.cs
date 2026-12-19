using System;
using System.Collections.Generic;
using Dialogue;
using HarmonyLib;

namespace Bunject.Dialogue
{
  public class CustomDialogueLine : DialogueLine
  {
    private readonly Traverse<string> contentTraverse;
    private readonly Traverse<HeadshotObject> headshotTraverse;

    public CustomDialogueLine()
    {
      var traverse = Traverse.Create(this);
      traverse.Field<bool>("forceTurn").Value = false;
      contentTraverse = traverse.Field<string>("content");
      headshotTraverse = traverse.Field<HeadshotObject>("headshotObject");
    }

    public string Headshot { get; set; }
    public DialogueTools Tools { get; set; } = new DialogueTools();

    public new string Content
    {
      get { return base.Content; }
      set { contentTraverse.Value = value; }
    }

    public new HeadshotObject HeadshotObject
    {
      get { return base.HeadshotObject; }
      set { headshotTraverse.Value = value; }
    }
  }

  public class DialogueTools
  {
    public int Traps { get; set; }
    public int Pickaxes { get; set; }
    public int Shovels { get; set; }
    public int Carrots { get; set; }

    public bool HasAny => Traps > 0 || Pickaxes > 0 || Shovels > 0 || Carrots > 0;
  }
}