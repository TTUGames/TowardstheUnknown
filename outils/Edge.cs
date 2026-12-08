using System.Linq; using UnityEngine; using UnityEngine.UIElements;
public static class Edge { public static string Set(float o) {
  string s = "";
  foreach (var d in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None)) {
    var rooms = d.rootVisualElement.Query(className: "minimap-room--edge").ToList(); if (d.rootVisualElement.Query(className: "minimap-room").ToList().Count == 0) continue;
    foreach (VisualElement r in rooms) r.style.opacity = o;
    VisualElement m = d.rootVisualElement.Query(className: "minimap-room").First().parent;
    s += $"edge={rooms.Count} all={d.rootVisualElement.Query(className: "minimap-room").ToList().Count} area={m.parent.worldBound}"; }
  return s; } }
