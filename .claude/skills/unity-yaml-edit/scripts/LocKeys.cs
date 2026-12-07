using UnityEditor;
using UnityEditor.Localization;

// The string table entries through the Localization editor API, which writes the tables' YAML with small diffs:
//   unity --json command script run --file .claude/skills/unity-yaml-edit/scripts/LocKeys.cs --entry LocKeys.Set --args '["UI","Key","Texte","Text"]'
//   LocKeys.SetSmart the same for a smart string, LocKeys.Get '["UI","Key"]', LocKeys.Remove '["UI","Key"]'. Edit mode only (it saves the assets)
public static class LocKeys
{
    // Adds (or rewrites) a key of a string table collection, in French and English, and saves the tables
    public static string Set(string collection, string key, string fr, string en) => Write(collection, key, fr, en, null);

    // The same as a smart string (plural, choose, named arguments): Localization.UI(key, arguments) formats it
    public static string SetSmart(string collection, string key, string fr, string en) => Write(collection, key, fr, en, true);

    private static string Write(string collection, string key, string fr, string en, bool? smart)
    {
        var tables = LocalizationEditorSettings.GetStringTableCollection(collection);
        if (tables == null) return "no collection " + collection;
        if (!tables.SharedData.Contains(key)) tables.SharedData.AddKey(key);
        foreach (var table in tables.StringTables)
        {
            string code = table.LocaleIdentifier.Code;
            var entry = table.AddEntry(key, code.StartsWith("fr") ? fr : en);
            if (smart.HasValue) entry.IsSmart = smart.Value;
            EditorUtility.SetDirty(table);
        }
        EditorUtility.SetDirty(tables.SharedData);
        AssetDatabase.SaveAssets();
        return $"{collection}/{key} set";
    }

    public static string Remove(string collection, string key)
    {
        var tables = LocalizationEditorSettings.GetStringTableCollection(collection);
        if (!tables.SharedData.Contains(key)) return "no key " + key;
        tables.RemoveEntry(key);
        foreach (var table in tables.StringTables) EditorUtility.SetDirty(table);
        EditorUtility.SetDirty(tables.SharedData);
        AssetDatabase.SaveAssets();
        return key + " removed";
    }

    public static string Get(string collection, string key)
    {
        var tables = LocalizationEditorSettings.GetStringTableCollection(collection);
        string result = key + ":";
        foreach (var table in tables.StringTables)
            result += $" {table.LocaleIdentifier.Code}=\"{table.GetEntry(key)?.Value}\"";
        return result;
    }
}
