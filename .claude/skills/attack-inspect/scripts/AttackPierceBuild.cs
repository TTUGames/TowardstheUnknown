using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the VFX of the two thrusts again, Prefabs/VFX/Attacks/Estoc and Impale, with their meshes and materials (Art/VFX/Pierce,
/// shader Pierce): particles drawing meshes along the thrust, forward being -z. The times are real seconds from the play of the
/// VFX (the placement's delay of the ability: place.txt); Hit is the blow. Estoc: the feet set, a white lance through the target and the
/// cones of the air it breaks, chips out of its back. Impale: Eko winding on the blade, a blue lance to the heart, which beats
/// twice and bursts.
/// unity --json command script run --file .claude/skills/attack-inspect/scripts/AttackPierceBuild.cs --entry AttackPierceBuild.Run
/// </summary>
public static class AttackPierceBuild
{
    private const string Art = "Assets/Art/VFX/Pierce/", Prefabs = "Assets/Prefabs/VFX/Attacks/";
    // The height of the blade at the strike, from the top of the tile
    private const float Axis = 0.58f;

    private static Material spark, flare, dust;

    public static string Run()
    {
        spark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/VFX/Death/DeathSpark.mat");
        dust = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/VFX/Ground/Mat_GroundStain.mat");
        flare = Flare();
        Mesh lance = Save("Lance", Lathe(14, 24, t => Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(t, 1.6f))), 0.8f)));
        Mesh cone = Save("Cone", Lathe(28, 8, t => 0.18f + 0.82f * Mathf.Pow(1 - t, 0.65f)));
        Mesh helix = Save("Helix", Helix(2, 1.6f, 56));
        Mesh shard = Save("Shard", Shard());

        Color white = new Color(1.5f, 1.35f, 1.3f), red = new Color(1.9f, 0.32f, 0.3f);
        Color blue = new Color(0.1f, 0.5f, 2.6f), cyan = new Color(0.9f, 2.6f, 3.6f);
        Material estocLance = Mat("EstocLance", red, new Color(4, 3.6f, 3.4f), 0.42f, 0, 0.7f, 0.2f, 0.2f, 0.35f, 0.02f, 0.5f, new Vector4(0.35f, 2), true);
        Material estocAir = Mat("EstocAir", new Color(0.75f, 0.5f, 0.48f), white, 0.16f, 1, 0.9f, 0.05f, 0.05f, 0.5f, 0.5f, 0.15f, new Vector4(0.5f, 3));
        Material impaleLance = Mat("ImpaleLance", blue, cyan, 0.36f, 0, 0.7f, 0.14f, 0.25f, 0.3f, 0.02f, 0.6f, new Vector4(0.4f, 2), true);
        Material impaleAir = Mat("ImpaleAir", blue * 0.6f, cyan * 0.6f, 0.16f, 1, 0.9f, 0.05f, 0.05f, 0.5f, 0.5f, 0.2f, new Vector4(0.5f, 3));
        Material ribbon = Mat("ImpaleRibbon", blue, cyan, 0.5f, 0, 0.35f, 0.35f, 0.45f, 0.15f, 0.1f, 0.5f, new Vector4(0.8f, 1));
        Material aura = Mat("ImpaleAura", blue, cyan * 0.8f, 0.5f, 0, 0.4f, 0.45f, 0.6f, 0.1f, 0.1f, 0.5f, new Vector4(0.8f, 1), true);
        Material heart = Mat("ImpaleHeart", blue, cyan, 0.3f, 1, 0.5f, 0.01f, 0.2f, 0.4f, 0.4f, 0.4f, new Vector4(0.5f, 1), true);

        Build("Estoc", root => Estoc(root, lance, cone, estocLance, estocAir));
        Build("Impale", root => Impale(root, lance, cone, helix, shard, impaleLance, impaleAir, ribbon, heart, aura));
        Tracer();
        foreach (Material material in new[] { estocLance, estocAir, impaleLance, impaleAir, ribbon, heart, aura, flare }) AssetDatabase.SaveAssetIfDirty(material);
        return "built";
    }

    private static void Estoc(Transform root, Mesh lance, Mesh cone, Material blade, Material air)
    {
        const float Hit = 0.2f;
        Color hot = new Color(1, 0.62f, 0.5f);
        // The feet dig in, then the dust goes backwards with the start
        Dust(root, "FeetDust", 0, 5, new Vector3(0, 0.05f, 0.1f), 0.5f, 0.35f);
        Dust(root, "StartDust", Hit - 0.05f, 9, new Vector3(0, 0.08f, 0.2f), 1.9f, 0.6f);
        Star(root, "TipGlint", new Vector3(0, Axis, -0.5f), 0.03f, 0.16f, 0.55f, Color.white);

        Thin(MeshBurst(root, "Lance", lance, blade, new Vector3(0, Axis, 0.75f), Hit - 0.035f, 0.24f, new Vector3(0.1f, 0.1f, 3.6f)));
        MeshBurst(root, "LanceEdge", lance, air, new Vector3(0, Axis, 0.9f), Hit - 0.035f, 0.2f, new Vector3(0.2f, 0.2f, 3.6f));
        // The air breaks three times along the thrust, wider and later each time
        for (int i = 0; i < 3; i++)
            Grow(MeshBurst(root, "AirCone" + (i + 1), cone, air, new Vector3(0, Axis, -0.2f - 0.6f * i), Hit - 0.02f + 0.025f * i, 0.2f + 0.02f * i,
                new Vector3(0.28f + 0.07f * i, 0.28f + 0.07f * i, 0.24f)), 0.3f, 1);

        Lines(root, "SpeedLines", new Vector3(0, Axis + 0.05f, 1.1f), Hit - 0.05f, 22, 0.45f, 13, 22, 0.1f, 0.18f, 0.012f, 0.026f, Color.white, 0.05f);
        Lines(root, "Draft", new Vector3(0, Axis, -0.6f), Hit + 0.02f, 10, 0.25f, 8, 13, 0.16f, 0.26f, 0.014f, 0.028f, hot, 0.05f);
        Star(root, "HitFlash", new Vector3(0, Axis, -0.75f), Hit - 0.01f, 0.12f, 1.5f, new Color(1, 0.9f, 0.85f));
        // Through flesh and rock: the chips go out of the back
        Spray(root, "Chips", new Vector3(0, Axis, -1.15f), Hit, 26, 16, 5, 13, 0.14f, 0.34f, 0.022f, 0.05f, hot);
        Flash(root, Hit, new Vector3(0, Axis + 0.2f, -0.7f), new Color(1, 0.75f, 0.65f), 0.7f);
    }

    private static void Impale(Transform root, Mesh lance, Mesh cone, Mesh helix, Mesh shard, Material blade, Material air, Material ribbon, Material heart, Material aura)
    {
        const float Hit = 0.5f, Beat1 = Hit + 0.07f, Beat2 = Hit + 0.23f, Burst = Hit + 0.36f;
        Color eko = new Color(0.2f, 0.62f, 1), pale = new Color(0.6f, 0.92f, 1);
        var hold = new Vector3(0, Axis, -0.5f);
        var chest = new Vector3(0, Axis - 0.04f, -1);

        // The blade steeped in Eko: motes drawn in from all around, ribbons winding on the blade, brighter until the thrust
        ParticleSystem motes = Make(root, "EkoMotes", spark, hold, 0);
        var main = motes.main;
        main.duration = 0.36f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(-3.6f, -2.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.085f);
        main.startColor = new ParticleSystem.MinMaxGradient(eko, pale);
        main.maxParticles = 48;
        var emission = motes.emission;
        emission.rateOverTime = 130;
        var shape = motes.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.8f;
        shape.radiusThickness = 0.15f;
        Stretch(motes, 0.07f);
        Fade(motes, 0.3f, 0.2f);
        MeshBurst(root, "BladeAura", lance, aura, new Vector3(0, Axis, -0.1f), 0.14f, 0.46f, new Vector3(0.055f, 0.055f, 0.85f));
        for (int i = 0; i < 2; i++)
            MeshBurst(root, "BladeRibbon" + (i + 1), helix, aura, new Vector3(0, Axis, -0.16f), 0.16f + 0.14f * i, 0.36f, new Vector3(0.1f, 0.1f, 0.75f), 540);
        Star(root, "BladeGlow", hold, 0.2f, 0.3f, 0.7f, eko);

        // The thrust
        Thin(MeshBurst(root, "Lance", lance, blade, new Vector3(0, Axis, 0.5f), Hit - 0.04f, 0.36f, new Vector3(0.14f, 0.14f, 3)));
        MeshBurst(root, "LanceEdge", lance, air, new Vector3(0, Axis, 0.6f), Hit - 0.04f, 0.35f, new Vector3(0.28f, 0.28f, 3.1f));
        MeshBurst(root, "LanceRibbons", helix, ribbon, new Vector3(0, Axis, -0.1f), Hit - 0.03f, 0.48f, new Vector3(0.3f, 0.3f, 2.2f), -300);
        for (int i = 0; i < 2; i++)
            Grow(MeshBurst(root, "AirCone" + (i + 1), cone, air, new Vector3(0, Axis, -0.25f - 0.95f * i), Hit - 0.01f + 0.03f * i, 0.24f,
                new Vector3(0.34f + 0.1f * i, 0.34f + 0.1f * i, 0.26f)), 0.3f, 1);
        Lines(root, "EkoLines", new Vector3(0, Axis, 0.9f), Hit - 0.05f, 16, 0.4f, 12, 19, 0.12f, 0.2f, 0.014f, 0.03f, pale, 0.05f);
        Spray(root, "EkoSpray", new Vector3(0, Axis, -1.1f), Hit, 22, 14, 4, 10, 0.2f, 0.45f, 0.024f, 0.05f, eko);
        Flash(root, Hit, new Vector3(0, Axis + 0.2f, -0.7f), eko, 1.3f);

        // The heart, reached: it beats twice, then bursts
        foreach ((string name, float at, float size) in new[] { ("Beat1", Beat1, 0.32f), ("Beat2", Beat2, 0.45f) })
        {
            Star(root, name, chest, at, 0.2f, size * 2.6f, pale);
            Grow(MeshBurst(root, name + "Wave", cone, heart, chest, at, 0.24f, new Vector3(size, size, 0.05f)), 0.2f, 1);
        }
        Star(root, "FatalFlash", chest, Burst, 0.2f, 2.3f, pale);
        ParticleSystem shards = MeshBurst(root, "FatalShards", shard, blade, chest, Burst, 0.5f, Vector3.one * 0.2f, 0, 14);
        main = shards.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.2f);
        main.startSize3D = false;
        main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.5f);
        shape = shards.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.08f;
        shards.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.Velocity;
        var limit = shards.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 0.5f;
        limit.dampen = 0.14f;
        Spray(root, "FatalSparks", chest, Burst, 26, 180, 1.5f, 5, 0.3f, 0.65f, 0.022f, 0.048f, eko);
    }

    // The bullet of GunShot, seen leaving the barrel: a streak from the muzzle, gone before the nearest target's back
    private static void Tracer()
    {
        const string Path = Prefabs + "GunShot.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(Path);
        foreach (string name in new[] { "Tracer", "Burst" })
            if (root.transform.Find(name) is Transform old) Object.DestroyImmediate(old.gameObject);
        Lines(root.transform, "Tracer", Vector3.zero, 0, 1, 0.001f, 26, 26, 0.06f, 0.06f, 0.07f, 0.07f, new Color(1, 0.85f, 0.4f), 0.03f);
        Spray(root.transform, "Burst", Vector3.zero, 0, 14, 20, 5, 12, 0.07f, 0.16f, 0.02f, 0.045f, new Color(1, 0.8f, 0.35f));
        PrefabUtility.SaveAsPrefabAsset(root, Path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // ---- Particle systems

    private static void Build(string name, System.Action<Transform> fill)
    {
        string path = Prefabs + name + ".prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
        if (root.TryGetComponent(out VFXPlayRate rate)) Object.DestroyImmediate(rate);
        fill(root.transform);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static ParticleSystem Make(Transform parent, string name, Material material, Vector3 position, float delay)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        var system = go.AddComponent<ParticleSystem>();
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        var main = system.main;
        main.loop = false;
        main.playOnAwake = true;
        main.duration = 1;
        main.startDelay = delay;
        main.startSpeed = 0;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var emission = system.emission;
        emission.rateOverTime = 0;
        var shape = system.shape;
        shape.enabled = false;
        return system;
    }

    private static void Emit(ParticleSystem system, int count)
    {
        system.emission.SetBursts(new[] { new ParticleSystem.Burst(0, count) });
        var main = system.main;
        main.maxParticles = count;
    }

    // A mesh drawn along the thrust, turning around it at so many degrees per second
    private static ParticleSystem MeshBurst(Transform parent, string name, Mesh mesh, Material material, Vector3 position, float delay, float life,
        Vector3 size, float turn = 0, int count = 1)
    {
        ParticleSystem system = Make(parent, name, material, position, delay);
        var main = system.main;
        main.startLifetime = life;
        main.startSize3D = true;
        main.startSizeX = size.x;
        main.startSizeY = size.y;
        main.startSizeZ = size.z;
        Emit(system, count);
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = mesh;
        renderer.alignment = ParticleSystemRenderSpace.Local;
        renderer.enableGPUInstancing = false;
        renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal, ParticleSystemVertexStream.Color,
            ParticleSystemVertexStream.UV, ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX
        });
        if (turn != 0)
        {
            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.separateAxes = true;
            rotation.x = rotation.y = 0;
            rotation.z = turn * Mathf.Deg2Rad;
        }
        return system;
    }

    private static void Grow(ParticleSystem system, float from, float to)
    {
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, from, 0, 4), new Keyframe(1, to, 0, 0)));
    }

    // Narrows on its axis, as a streak the eye loses
    private static void Thin(ParticleSystem system)
    {
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.separateAxes = true;
        var narrow = new AnimationCurve(new Keyframe(0, 1, 0, 0), new Keyframe(0.25f, 0.9f, -1.5f, -2.5f), new Keyframe(1, 0.06f, -0.3f, 0));
        size.x = size.y = new ParticleSystem.MinMaxCurve(1, narrow);
        size.z = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Constant(0, 1, 1));
    }

    private static void Star(Transform parent, string name, Vector3 position, float delay, float life, float size, Color color)
    {
        ParticleSystem system = Make(parent, name, flare, position, delay);
        var main = system.main;
        main.startLifetime = life;
        main.startSize = size;
        main.startColor = color;
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        Emit(system, 1);
        var overLifetime = system.sizeOverLifetime;
        overLifetime.enabled = true;
        overLifetime.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.3f, 0, 8), new Keyframe(0.25f, 1, 0, 0), new Keyframe(1, 0, -1.5f, 0)));
        // In front of the body it plays in
        system.GetComponent<ParticleSystemRenderer>().sortingFudge = -5;
    }

    // Streaks thrown forward from a disc across the thrust
    private static void Lines(Transform parent, string name, Vector3 position, float delay, int count, float radius, float slow, float fast,
        float shortest, float longest, float thin, float thick, Color color, float stretch)
    {
        ParticleSystem system = Make(parent, name, spark, position, delay);
        Throw(system, count, slow, fast, shortest, longest, thin, thick, color, stretch);
        var shape = system.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 0;
        shape.radius = radius;
        shape.rotation = new Vector3(0, 180, 0);
    }

    private static void Spray(Transform parent, string name, Vector3 position, float delay, int count, float angle, float slow, float fast,
        float shortest, float longest, float thin, float thick, Color color)
    {
        ParticleSystem system = Make(parent, name, spark, position, delay);
        Throw(system, count, slow, fast, shortest, longest, thin, thick, color, 0.035f);
        var main = system.main;
        main.gravityModifier = 0.8f;
        var shape = system.shape;
        shape.enabled = true;
        shape.shapeType = angle >= 180 ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone;
        if (angle < 180) shape.angle = angle;
        shape.radius = 0.06f;
        shape.rotation = new Vector3(0, 180, 0);
        var limit = system.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 1.5f;
        limit.dampen = 0.1f;
    }

    private static void Throw(ParticleSystem system, int count, float slow, float fast, float shortest, float longest, float thin, float thick, Color color, float stretch)
    {
        var main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(shortest, longest);
        main.startSpeed = new ParticleSystem.MinMaxCurve(slow, fast);
        main.startSize = new ParticleSystem.MinMaxCurve(thin, thick);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
        Emit(system, count);
        Stretch(system, stretch);
        Fade(system, 0.1f, 0.5f);
    }

    private static void Stretch(ParticleSystem system, float speed)
    {
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.velocityScale = speed;
        renderer.lengthScale = 1;
    }

    private static void Fade(ParticleSystem system, float inShare, float outShare)
    {
        var overLifetime = system.colorOverLifetime;
        overLifetime.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, inShare), new GradientAlphaKey(1, 1 - outShare), new GradientAlphaKey(0, 1) });
        overLifetime.color = gradient;
    }

    // The room's dust, thrown backwards along the ground
    private static void Dust(Transform parent, string name, float delay, int count, Vector3 position, float speed, float size)
    {
        ParticleSystem system = Make(parent, name, dust, position, delay);
        var main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
        main.startColor = new Color(1, 1, 1, 0.4f);
        Emit(system, count);
        var shape = system.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 24;
        shape.radius = 0.12f;
        shape.rotation = new Vector3(-14, 0, 0);
        var limit = system.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 0.15f;
        limit.dampen = 0.12f;
        Grow(system, 0.4f, 1.3f);
        Fade(system, 0.12f, 0.65f);
        var tint = new SerializedObject(system.gameObject.AddComponent<PlaceDustTint>());
        tint.FindProperty("colors").objectReferenceValue = AssetDatabase.LoadAssetAtPath<PlaceDust>("Assets/Data/PlaceDust.asset");
        tint.ApplyModifiedPropertiesWithoutUndo();
    }

    // The light of the blow, carried by a particle without a picture
    private static void Flash(Transform parent, float delay, Vector3 position, Color color, float intensity)
    {
        ParticleSystem system = Make(parent, "Light", null, position, delay);
        system.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.None;
        var main = system.main;
        main.startLifetime = 0.13f;
        main.startColor = color;
        Emit(system, 1);
        Fade(system, 0.05f, 0.8f);
        var go = new GameObject("Source");
        go.transform.SetParent(system.transform, false);
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 3.2f;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
        light.enabled = false;
        var lights = system.lights;
        lights.enabled = true;
        lights.light = light;
        lights.ratio = 1;
        lights.maxLights = 1;
        lights.useParticleColor = true;
        lights.alphaAffectsIntensity = true;
        lights.sizeAffectsRange = false;
    }

    // ---- Materials and meshes

    private static Material Mat(string name, Color color, Color core, float coreWidth, float rim, float noise, float travel, float hold, float tail, float tip, float darken, Vector4 tiling, bool through = false)
    {
        string path = Art + "Mat_" + name + ".mat";
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Art + "Pierce.shader");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_Color", color);
        material.SetColor("_CoreColor", core);
        material.SetFloat("_Core", coreWidth);
        material.SetFloat("_Rim", rim);
        material.SetFloat("_Noise", noise);
        material.SetFloat("_Travel", travel);
        material.SetFloat("_Hold", hold);
        material.SetFloat("_Tail", tail);
        material.SetFloat("_Tip", tip);
        material.SetFloat("_Darken", darken);
        material.SetVector("_Tiling", tiling);
        material.SetFloat("_ZTest", through ? 8 : 4);
        material.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/VFX/CelestialSword/Noise34.png"));
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material Flare()
    {
        string path = Art + "Mat_PierceFlare.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(spark);
            AssetDatabase.CreateAsset(material, path);
        }
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/VFX/EchoBomb/Flare.png");
        material.SetTexture("_BaseMap", texture);
        material.SetTexture("_MainTex", texture);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Mesh Save(string name, Mesh mesh)
    {
        string path = Art + name + ".asset";
        mesh.name = name;
        mesh.RecalculateBounds();
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, saved);
        AssetDatabase.SaveAssetIfDirty(saved);
        return saved;
    }

    // A profile turned around the thrust: from z 0 (its tail) to z -1 (its tip), its radius given by the profile
    private static Mesh Lathe(int sides, int rings, System.Func<float, float> radius)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        for (int r = 0; r <= rings; r++)
            for (int s = 0; s <= sides; s++)
            {
                float t = r / (float)rings, angle = s / (float)sides * Mathf.PI * 2;
                var around = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                vertices.Add(around * radius(t) + Vector3.back * t);
                normals.Add(around);
                uv.Add(new Vector2(t, s / (float)sides));
            }
        Grid(triangles, 0, rings, sides);
        return Make(vertices, normals, uv, triangles);
    }

    // Ribbons winding around the thrust, closing on it at the tip
    private static Mesh Helix(int ribbons, float turns, int steps)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        for (int n = 0; n < ribbons; n++)
        {
            int first = vertices.Count;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, angle = (t * turns + n / (float)ribbons) * Mathf.PI * 2;
                var around = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                float radius = Mathf.Lerp(1, 0.12f, t * t), width = 0.045f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.08f, 1, t));
                for (int side = 0; side <= 2; side++)
                {
                    // The middle faces out, the edges sideways: the shader's core runs along the middle
                    vertices.Add(around * radius + Vector3.back * (t + (side - 1) * width));
                    normals.Add(side == 1 ? around : (around + Vector3.back * (side - 1) * 3).normalized);
                    uv.Add(new Vector2(t, n * 0.5f + side * 0.1f));
                }
            }
            Grid(triangles, first, steps, 2);
        }
        return Make(vertices, normals, uv, triangles);
    }

    // A long crystal pointing along z, its faces flat
    private static Mesh Shard()
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        Vector3 tip = Vector3.forward * 0.7f, tail = Vector3.back * 0.3f;
        for (int i = 0; i < 4; i++)
        {
            Vector3 Around(int k) => new Vector3(Mathf.Cos(k * Mathf.PI / 2), Mathf.Sin(k * Mathf.PI / 2), 0) * 0.11f;
            foreach ((Vector3 end, float along) in new[] { (tip, 0.9f), (tail, 0.2f) })
            {
                Vector3 a = Around(i), b = Around(i + 1), normal = Vector3.Cross(b - a, end - a).normalized;
                foreach (Vector3 v in new[] { a, b, end })
                {
                    triangles.Add(vertices.Count);
                    vertices.Add(v);
                    normals.Add(normal);
                    uv.Add(new Vector2(v == end ? along : 0.5f, i * 0.25f));
                }
            }
        }
        return Make(vertices, normals, uv, triangles);
    }

    private static void Grid(List<int> triangles, int first, int rows, int columns)
    {
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                int a = first + r * (columns + 1) + c, b = a + columns + 1;
                triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
    }

    private static Mesh Make(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uv, List<int> triangles)
    {
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }
}
