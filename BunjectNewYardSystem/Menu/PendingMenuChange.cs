using System;
using UnityEngine;

namespace Bunject.NewYardSystem.Menu
{
  // Anything that changes what the page draws waits for a layout pass, or IMGUI loses track of its controls
  internal class PendingMenuChange
  {
    private Action change;

    public void Set(Action action)
    {
      change = action;
    }

    public void ApplyOnLayout()
    {
      if (Event.current.type != EventType.Layout || change == null)
        return;

      var apply = change;
      change = null;
      apply();
    }
  }
}
