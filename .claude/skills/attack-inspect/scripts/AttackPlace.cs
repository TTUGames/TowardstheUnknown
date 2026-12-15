using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Sets the objects of the Anniversary VFX of an attack (Prefabs/VFX/Attacks/<name>), from its line of place.txt, run again as often as
// needed. A line: <name> then the objects' settings, "<path>:<key>=<value>,<key>=<value>", separated by spaces; "." is the root, a path
// with spaces writes them as "_", vectors are x/y/z.
//   root:    rate=<VFXPlayRate>  wrap=<prefab path: the content nested in place of the root's own effect; self: that effect itself, in a child <name>VFX>
//   the words starting with "@" are the ability's own settings, written by timing.py (place.sh runs both)
//   objects: pos  rot  scale  start=<start delay>  life=<min>[~max]  size=<min>[~max]  burst=<time of its bursts>  hier=1 (its systems and their children follow its scale)  light=<intensity>  range=<light>  off=1
// Out of Play mode. The root faces away from the target: forward is -z
public static class AttackPlace
{
    private const string Specs = ".claude/skills/attack-inspect/scripts/place.txt";

    /// <param name="names">Names separated by commas, or * for all the lines</param>
    public static string Run(string names)
    {
        var done = new List<string>();
        string[] wanted = names.Split(',');
        foreach (string line in File.ReadAllLines(Specs))
        {
            string[] parts = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || parts[0].StartsWith("#") || names != "*" && !wanted.Contains(parts[0])) continue;
            done.Add(parts[0] + Place(parts[0], parts.Skip(1).Where(p => p[0] != '@').ToArray()));
        }
        return string.Join("\n", done);
    }

    private static string Place(string name, string[] specs)
    {
        if (specs.Length == 0) return "";
        string path = $"Assets/Prefabs/VFX/Attacks/{name}.prefab", problems = "";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        foreach (string spec in specs)
        {
            int colon = spec.IndexOf(':');
            string child = spec.Substring(0, colon).Replace('_', ' ');
            foreach (string pair in spec.Substring(colon + 1).Split(','))
            {
                string[] kv = pair.Split('=');
                Transform target = child == "." ? root.transform : root.transform.Find(child);
                if (target == null || !Set(root, target, kv[0], kv[1])) problems += $" [{child}:{pair} not applied]";
            }
        }
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return problems;
    }

    private static bool Set(GameObject root, Transform target, string key, string value)
    {
        target.TryGetComponent(out ParticleSystem system);
        target.TryGetComponent(out Light light);
        switch (key)
        {
            case "rate": root.GetComponent<VFXPlayRate>().playRate = F(value); return true;
            case "wrap": return value == "self" ? WrapSelf(root) : Wrap(root, value);
            case "pos": target.localPosition = V(value); return true;
            case "rot": target.localRotation = Quaternion.Euler(V(value)); return true;
            case "scale": target.localScale = value.Contains("/") ? V(value) : Vector3.one * F(value); return true;
            case "hier":
                foreach (ParticleSystem child in target.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystem.MainModule childMain = child.main;
                    childMain.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }
                return true;
            case "off": target.gameObject.SetActive(value != "1"); return true;
            case "light" when light != null: light.intensity = F(value); return true;
            case "range" when light != null: light.range = F(value); return true;
        }
        if (system == null) return false;
        ParticleSystem.MainModule main = system.main;
        switch (key)
        {
            case "start": main.startDelay = Curve(value); return true;
            case "life": main.startLifetime = Curve(value); return true;
            case "size": main.startSize = Curve(value); return true;
            case "burst":
                ParticleSystem.EmissionModule emission = system.emission;
                var bursts = new ParticleSystem.Burst[emission.burstCount];
                emission.GetBursts(bursts);
                for (int i = 0; i < bursts.Length; i++) bursts[i].time = F(value);
                emission.SetBursts(bursts);
                return true;
        }
        return false;
    }

    // The root's own effect (a graph or a system on it) goes, and the prefab holding the same effect is nested under it, so that it can
    // be moved and scaled: a root's transform is the code's
    private static bool Wrap(GameObject root, string prefabPath)
    {
        string name = Path.GetFileNameWithoutExtension(prefabPath);
        if (root.transform.Find(name) != null) return true;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return false;
        foreach (System.Type type in new[] { typeof(UnityEngine.VFX.VisualEffect), typeof(ParticleSystem) })
            if (root.TryGetComponent(type, out Component effect))
            {
                // Removed with the renderer it requires
                Object.DestroyImmediate(effect);
                if (root.TryGetComponent(out Renderer renderer)) Object.DestroyImmediate(renderer);
            }
        // What the nested prefab holds too
        foreach (Transform child in prefab.transform)
        {
            Transform twin = root.transform.Find(child.name);
            if (twin != null) Object.DestroyImmediate(twin.gameObject);
        }
        ((GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform)).transform.SetAsFirstSibling();
        return true;
    }

    // The same for an effect held by the root alone: its systems move into a child, what the builders added (Ground, ImpactSparks) stays
    private static bool WrapSelf(GameObject root)
    {
        string name = root.name + "VFX";
        if (root.transform.Find(name) != null) return true;
        GameObject copy = Object.Instantiate(root, root.transform);
        copy.name = name;
        copy.transform.SetAsFirstSibling();
        foreach (MonoBehaviour script in copy.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(script);
        var added = new[] { "Ground", "ImpactSparks" };
        foreach (Transform child in copy.transform.Cast<Transform>().ToArray())
            if (added.Contains(child.name)) Object.DestroyImmediate(child.gameObject);
        foreach (Transform child in root.transform.Cast<Transform>().ToArray())
            if (child != copy.transform && !added.Contains(child.name)) Object.DestroyImmediate(child.gameObject);
        if (root.TryGetComponent(out ParticleSystem system)) Object.DestroyImmediate(system);
        if (root.TryGetComponent(out ParticleSystemRenderer renderer)) Object.DestroyImmediate(renderer);
        return true;
    }

    private static ParticleSystem.MinMaxCurve Curve(string value)
    {
        string[] bounds = value.Split('~');
        return bounds.Length == 1 ? new ParticleSystem.MinMaxCurve(F(value)) : new ParticleSystem.MinMaxCurve(F(bounds[0]), F(bounds[1]));
    }

    private static Vector3 V(string value)
    {
        string[] v = value.Split('/');
        return new Vector3(F(v[0]), F(v[1]), F(v[2]));
    }

    private static float F(string value) => float.Parse(value, CultureInfo.InvariantCulture);
}
