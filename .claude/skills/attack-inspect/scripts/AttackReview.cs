using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Films an attack from close, for a before / after review: two cameras of its own, the game's angle framed on the caster and
/// its target (no HUD, no shake) and a side view across the line of the shot (the heights), rendered at a fixed game step into
/// game-000.jpg and side-000.jpg. Frames of a hit stop are kept 4 at most: it lasts in real time, which the film doesn't keep.
/// Run through the unity CLI (script run) in Play mode; review.sh places the entities and encodes the videos
/// </summary>
public static class AttackReview
{
    private const int Width = 960, Height = 720;

    /// <param name="ability">An artifact (Data/Artifacts), or an enemy pattern (Data/EnemyPatterns) cast by the nearest enemy</param>
    /// <param name="folder">An absolute folder, emptied of its frames first</param>
    /// <param name="step">Game seconds between two frames</param>
    /// <param name="seconds">Game seconds filmed from the cast</param>
    /// <param name="size">Half the height framed, in meters</param>
    public static string Shoot(string ability, string folder, float step, float seconds, float size)
    {
#if UNITY_EDITOR
        PlayerTurn player = GameScene.Player;
        if (player == null) return "not in a game";
        if (ActionManager.IsBusy) return "the queue is busy";
        System.IO.Directory.CreateDirectory(folder);
        foreach (string file in System.IO.Directory.GetFiles(folder, "*.jpg")) System.IO.File.Delete(file);
        System.IO.File.Delete(folder + "/frames.txt");

        EnemyStats enemy = Object.FindObjectsByType<EnemyStats>(FindObjectsInactive.Exclude)
            .OrderBy(e => (e.transform.position - player.transform.position).sqrMagnitude).First();
        Tile playerTile = player.GetComponent<TacticsMove>().CurrentTile, enemyTile = enemy.GetComponent<TacticsMove>().CurrentTile;
        var artifact = UnityEditor.AssetDatabase.LoadAssetAtPath<ArtifactData>($"Assets/Data/Artifacts/{ability}.asset");
        var pattern = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyPatternData>($"Assets/Data/EnemyPatterns/{ability}.asset");
        if (artifact == null && pattern == null) return "no ability " + ability;
        bool self = artifact != null ? artifact.target == EntityType.PLAYER || artifact.range.max == 0 : pattern.target == EntityType.ENEMY;
        Transform caster = artifact != null ? player.transform : enemy.transform;

        Vector3 line = enemy.transform.position - player.transform.position;
        Vector3 middle = self && (artifact == null || artifact.target == EntityType.PLAYER) ? caster.position : player.transform.position + line / 2;
        Random.InitState(1);
        Camera game = View("ReviewGame", Camera.main.transform.rotation, middle + Vector3.up * 0.55f, size, -30);
        Vector3 across = Vector3.Cross(line.normalized, Vector3.up);
        // The side the game's camera looks from, so that the left stays on the left
        if (Vector3.Dot(across, Camera.main.transform.forward) < 0) across = -across;
        Camera side = View("ReviewSide", Quaternion.LookRotation(across + Vector3.down * 0.1f), middle + Vector3.up * 0.7f, size * 0.85f, -0.55f);

        // The player's own cast hides the tiles in reach
        Tile.ResetTiles();
        Time.captureDeltaTime = step;
        if (artifact != null)
            typeof(PlayerAttack).GetMethod("Cast", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(Artifact), typeof(Tile) }, null)
                .Invoke(player.playerAttack, new object[] { new Artifact(artifact), self ? playerTile : enemyTile });
        else new EnemyPattern(pattern).Cast(enemy, self ? enemyTile : playerTile);
        ActionManager.Run(Film(folder, step, seconds, game, side));
        return $"filming {ability}, {(self ? "on itself" : "at " + line.magnitude.ToString("0.#"))}";
#else
        return "editor only";
#endif
    }

    /// <summary>
    /// Sets the scene of a film: the player and the enemy on their tiles (as Combat.Place of unity-playtest takes them), facing each
    /// other, without status nor armor. Another enemy than the CombatSandbox's dummy is made from its prefab, the dummy put away
    /// </summary>
    public static string Stage(string enemyName, int px, int pz, int ex, int ez)
    {
#if UNITY_EDITOR
        PlayerTurn player = GameScene.Player;
        foreach (EnemyStats old in Object.FindObjectsByType<EnemyStats>(FindObjectsInactive.Exclude).Where(e => e.name.StartsWith("Review ")))
        {
            old.GetComponent<TacticsMove>().CurrentTile?.SetEntity(null);
            Object.DestroyImmediate(old.gameObject);
        }
        EnemyStats enemy = Object.FindObjectsByType<EnemyStats>(FindObjectsInactive.Exclude).First(e => e.name.StartsWith("TrainingDummy"));
        if (enemyName != "TrainingDummy")
        {
            Put(enemy, 1, -4);
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Entities/Enemies/{enemyName}.prefab");
            if (prefab == null) return "no enemy " + enemyName;
            GameObject made = Object.Instantiate(prefab, enemy.transform.parent);
            made.name = "Review " + enemyName;
            enemy = made.GetComponent<EnemyStats>();
        }
        Put(player.Stats, px, pz);
        Put(enemy, ex, ez);
        foreach (EntityStats entity in new EntityStats[] { player.Stats, enemy })
        {
            Vector3 look = (entity == enemy ? player.transform : enemy.transform).position - entity.transform.position;
            look.y = 0;
            entity.transform.rotation = Quaternion.LookRotation(look);
            typeof(EntityStats).GetField("armor", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(entity, 0);
            entity.Heal(9999);
            ((IDictionary)typeof(EntityStats).GetField("statusEffects", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(entity)).Clear();
            typeof(EntityStats).GetMethod("NotifyStatsChanged", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(entity, null);
        }
        return $"player {player.transform.position}, {enemy.name} {enemy.transform.position}";
#else
        return "editor only";
#endif
    }

    private static void Put(EntityStats entity, int x, int z)
    {
        Tile tile = Object.FindObjectsByType<Tile>(FindObjectsInactive.Exclude)
            .First(t => Mathf.RoundToInt(t.transform.position.x + 0.5f * Mathf.Sign(t.transform.position.x)) == x
                && Mathf.RoundToInt(t.transform.position.z + 0.5f * Mathf.Sign(t.transform.position.z)) == z);
        entity.transform.position = new Vector3(tile.transform.position.x, 0, tile.transform.position.z);
        entity.GetComponent<TacticsMove>().SetCurrentTileFromRaycast();
    }

    private static Camera View(string name, Quaternion rotation, Vector3 center, float size, float near)
    {
        Camera main = Camera.main;
        var camera = new GameObject(name).AddComponent<Camera>();
        camera.CopyFrom(main);
        camera.tag = "Untagged";
        camera.transform.SetPositionAndRotation(center, rotation);
        camera.orthographic = true;
        camera.orthographicSize = size;
        camera.nearClipPlane = near;
        camera.farClipPlane = 60;
        camera.depth = main.depth - 1;
        camera.targetTexture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        UniversalAdditionalCameraData from = main.GetUniversalAdditionalCameraData(), to = camera.GetUniversalAdditionalCameraData();
        to.renderPostProcessing = from.renderPostProcessing;
        to.volumeLayerMask = from.volumeLayerMask;
        to.volumeTrigger = main.transform;
        to.renderShadows = from.renderShadows;
        to.requiresColorOption = from.requiresColorOption;
        to.requiresDepthOption = from.requiresDepthOption;
        return camera;
    }

    private static IEnumerator Film(string folder, float step, float seconds, Camera game, Camera side)
    {
        var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        var log = new System.Text.StringBuilder();
        int saved = 0, frozen = 0;
        for (float time = 0; time <= seconds;)
        {
            yield return new WaitForEndOfFrame();
            frozen = Time.timeScale < 0.05f ? frozen + 1 : 0;
            if (frozen <= 4)
            {
                Save(game, image, $"{folder}/game-{saved:000}.jpg");
                Save(side, image, $"{folder}/side-{saved:000}.jpg");
                log.AppendLine(System.FormattableString.Invariant($"{saved} {time:0.000} {Time.timeScale:0.00}"));
                saved++;
            }
            time += step * Time.timeScale;
        }
        Time.captureDeltaTime = 0;
        foreach (Camera camera in new[] { game, side })
        {
            RenderTexture texture = camera.targetTexture;
            camera.targetTexture = null;
            Object.Destroy(texture);
            Object.Destroy(camera.gameObject);
        }
        Object.Destroy(image);
        System.IO.File.WriteAllText(folder + "/frames.txt", log.ToString());
    }

    private static void Save(Camera camera, Texture2D image, string path)
    {
        RenderTexture active = RenderTexture.active;
        RenderTexture.active = camera.targetTexture;
        image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        RenderTexture.active = active;
        System.IO.File.WriteAllBytes(path, image.EncodeToJPG(92));
    }
}
