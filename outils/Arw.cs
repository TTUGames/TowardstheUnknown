using System.Reflection; using UnityEngine;
public static class Arw { public static string Set(float width, float head, float dashes) {
  var m = Object.FindAnyObjectByType<MovePreview>(); var F = BindingFlags.NonPublic|BindingFlags.Instance;
  m.GetType().GetField("arrowWidth", F).SetValue(m, width); m.GetType().GetField("headLength", F).SetValue(m, head); m.GetType().GetField("dashesPerMeter", F).SetValue(m, dashes);
  foreach (var l in m.GetComponentsInChildren<LineRenderer>(true)) l.widthMultiplier = width; return "set"; } }
