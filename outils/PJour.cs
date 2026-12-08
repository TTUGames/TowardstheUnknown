using System.Reflection; using UnityEngine;
public static class PJour { public static string Open() { var p = Object.FindAnyObjectByType<UIPause>(); p.GetType().GetMethod("OpenJournal", BindingFlags.NonPublic|BindingFlags.Instance).Invoke(p, null); return "opened"; } }
