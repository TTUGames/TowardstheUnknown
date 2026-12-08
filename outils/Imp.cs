public static class Imp { public static string Go(string p) { UnityEditor.AssetDatabase.ImportAsset(p, UnityEditor.ImportAssetOptions.ForceUpdate); return "imported " + p; } }
