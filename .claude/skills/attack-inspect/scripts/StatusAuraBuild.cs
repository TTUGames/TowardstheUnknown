using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the auras of Prefabs/VFX/Status again (StatusAuras), each played once when it comes: the armor's glass shields (the shape of the Defense icons)
/// turning around the body, and a status's ring of chevrons, rising for a bonus and sinking for a penalty, in the colors of
/// the status icons' plus and minus (Art/UI/Buff), with a few motes.
/// unity --json command script run --file .claude/skills/attack-inspect/scripts/StatusAuraBuild.cs --entry StatusAuraBuild.Run
/// </summary>
public static class StatusAuraBuild
{
    private const string Art = "Assets/Art/VFX/Status/", Prefabs = "Assets/Prefabs/VFX/Status/";

    public static string Run()
    {
        var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/VFX/ArmorBreak/GlassShard.mat");
        var mote = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/VFX/Death/DeathSpark.mat");
        Material chevrons = Mat("StatusChevrons", glass, 1.7f), plate = Mat("ArmorPlate", glass, 1.5f);

        Build("ArmorAura", root =>
        {
            Plates(root, "PlatesLow", plate, 0.7f, 0.5f, 0.7f);
            Plates(root, "PlatesHigh", plate, 1.2f, 0.46f, -0.55f);
        });
        // The plus's teal and the minus's pink of the status icons
        Color bonus = new Color32(69, 229, 216, 255), penalty = new Color32(232, 42, 101, 255);
        Status("StatusAura_AttackUp", chevrons, mote, bonus, true);
        Status("StatusAura_AttackDown", chevrons, mote, penalty, false);
        Status("StatusAura_DefenseUp", chevrons, mote, bonus, true);
        Status("StatusAura_DefenseDown", chevrons, mote, penalty, false);
        // Only its own materials: SaveAssets would write every asset the editor holds dirty
        AssetDatabase.SaveAssetIfDirty(chevrons);
        AssetDatabase.SaveAssetIfDirty(plate);
        return "built";
    }

    // A copy of the glass's material with its own texture
    private static Material Mat(string name, Material source, float intensity)
    {
        string path = Art + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            AssetDatabase.CreateAsset(material, path);
        }
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + ".png");
        material.SetTexture("_BaseMap", texture);
        material.SetTexture("_MainTex", texture);
        var color = new Color(intensity, intensity, intensity, 1);
        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void Build(string name, System.Action<Transform> fill)
    {
        string path = Prefabs + name + ".prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
        if (root.TryGetComponent(out ParticleSystemRenderer renderer)) Object.DestroyImmediate(renderer);
        if (root.TryGetComponent(out ParticleSystem system)) Object.DestroyImmediate(system);
        root.transform.localRotation = Quaternion.identity;
        fill(root.transform);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static ParticleSystem Make(Transform parent, string name, Material material, float height, float radius)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, height, 0);
        var system = go.AddComponent<ParticleSystem>();
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        var main = system.main;
        // Played once: no idle
        main.loop = false;
        main.playOnAwake = true;
        main.duration = 1;
        main.startSpeed = 0;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        // The aura's root is scaled back to a world size (StatusAuras)
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
        shape.radiusThickness = 0;
        shape.rotation = new Vector3(90, 0, 0);
        // A burst spreads evenly around the body
        shape.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;
        return system;
    }

    private static void Fade(ParticleSystem system, Color color, float inShare, float outShare)
    {
        var overLifetime = system.colorOverLifetime;
        overLifetime.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, inShare), new GradientAlphaKey(1, 1 - outShare), new GradientAlphaKey(0, 1) });
        overLifetime.color = gradient;
        var main = system.main;
        main.startColor = color;
    }

    // Upright plates of glass turning around the body, a few at a time
    private static void Plates(Transform root, string name, Material material, float height, float radius, float turn)
    {
        ParticleSystem system = Make(root, name, material, height, radius);
        var main = system.main;
        main.startLifetime = 1.5f;
        main.startSize = 0.32f;
        main.maxParticles = 8;
        Burst(system, 4);
        var velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.orbitalY = turn;
        velocity.x = velocity.y = velocity.z = 0;
        system.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.VerticalBillboard;
        // The HUD's armor blue (--color-shield), lifted for the glow
        Fade(system, new Color(0.25f, 0.78f, 1f, 0.95f), 0.25f, 0.35f);
    }

    private static void Status(string name, Material chevrons, Material mote, Color color, bool up)
    {
        Build(name, root =>
        {
            float from = up ? 0.2f : 1.55f, speed = up ? 0.55f : -0.55f;
            ParticleSystem arrows = Make(root, "Chevrons", chevrons, from, 0.36f);
            var main = arrows.main;
            main.startLifetime = 1.6f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.17f, 0.21f);
            main.startRotation = up ? 0 : Mathf.PI;
            main.startLifetime = 1.3f;
            main.maxParticles = 10;
            Burst(arrows, 5);
            Rise(arrows, speed);
            Fade(arrows, color, 0.2f, 0.4f);

            ParticleSystem motes = Make(root, "Motes", mote, from, 0.36f);
            main = motes.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.045f);
            main.maxParticles = 12;
            Burst(motes, 10);
            var shape = motes.shape;
            shape.arcMode = ParticleSystemShapeMultiModeValue.Random;
            shape.radiusThickness = 0.3f;
            Rise(motes, speed * 1.5f);
            Fade(motes, color, 0.2f, 0.5f);
        });
    }

    private static void Burst(ParticleSystem system, int count)
    {
        var emission = system.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });
    }

    private static void Rise(ParticleSystem system, float speed)
    {
        var velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = velocity.z = 0;
        velocity.y = speed;
    }
}
