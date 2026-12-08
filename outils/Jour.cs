using System.Reflection; using UnityEngine; using UnityEngine.UIElements;
public static class Jour {
  const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static MainMenu Menu() => Object.FindAnyObjectByType<MainMenu>();
  public static string Open() { var m = Menu(); m.GetType().GetMethod("ShowJournal", F).Invoke(m, null); return "journal"; }
  public static string Page(int p) { var m = Menu(); var j = m.GetType().GetField("journal", F).GetValue(m); j.GetType().GetMethod("ShowPage", F).Invoke(j, new object[] { p, false }); return "page " + p; }
  public static string Home() { var m = Menu(); m.GetType().GetMethod("ShowHome", F).Invoke(m, null); return "home"; }
  public static string Scroll(int p, float y) { var m = Menu(); var d = m.GetComponent<UIDocument>(); int i = 0; foreach (var s in d.rootVisualElement.Query<ScrollView>().Visible().ToList()) { s.scrollOffset = new Vector2(0, y); i++; } return "scrolled " + i; }
}
