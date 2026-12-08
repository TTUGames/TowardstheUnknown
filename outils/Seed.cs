using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.UIElements;
public static class Seed { public static string Go() {
  var p = Object.FindAnyObjectByType<UIPause>(); var F = BindingFlags.NonPublic|BindingFlags.Instance;
  var panel = (VisualElement)p.GetType().GetField("panel", F).GetValue(p); var root = panel.parent;
  return string.Join("\n", root.Query<TextElement>().ToList().Where(l => l.text.Contains("626262") || l.text.Contains("1335")).Select(l => { VisualElement a = l; string path=""; while (a != null && a != root) { path = (a.name ?? "") + "." + string.Join(".", a.GetClasses().Take(2)) + "/" + path; a = a.parent; } return l.text + " @" + l.worldBound + " vis=" + (l.resolvedStyle.display) + " " + path; })); } }
