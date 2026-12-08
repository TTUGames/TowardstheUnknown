using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.UIElements;
public static class Insp { public static string Go() {
  var p = Object.FindAnyObjectByType<UIPause>(); var F = BindingFlags.NonPublic|BindingFlags.Instance;
  var panel = (VisualElement)p.GetType().GetField("panel", F).GetValue(p); var r = panel.worldBound;
  string s = $"panel classes=[{string.Join(" ", panel.GetClasses())}] rect={r} type={panel.GetType().Name} bottom={panel.resolvedStyle.bottom}\n";
  foreach (var f in panel.GetType().GetFields(F|BindingFlags.Public)) s += f.Name + "=" + f.GetValue(panel) + "; ";
  var j = panel.Q(className: "pause__journal"); s += "\njournal " + j?.worldBound + " parentPanelRect " + panel.layout;
  foreach (var b in panel.Query<VisualElement>(className: "outline-button").ToList()) s += "\n" + b.name + " " + b.worldBound;
  return s; } }
