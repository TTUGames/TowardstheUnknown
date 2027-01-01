using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Laconiq.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

// Play mode probes, run by playtest.sh through the unity CLI (script run, compiled in memory against the live game).
// Each public static method returns a line describing what it did or saw.

/// <summary>
/// The state of the run: combat, turns, player, room, run stats, enemies
/// </summary>
public static class Probe
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    public static string Status()
    {
        TurnSystem turns = TurnSystem.Instance;
        PlayerTurn player = GameScene.Player;
        Room room = Object.FindAnyObjectByType<Room>();
        FieldInfo vfx = typeof(TransitionTile).GetField("vfx", Private);
        string exits = room == null ? "-" : string.Join(",", room.Exits.Select(e => e.direction + ":" + ((vfx.GetValue(e) as GameObject)?.activeSelf.ToString() ?? "novfx")));
        string playerState = player == null ? "dead" : $"{player.Stats.CurrentHealth}/{player.Stats.MaxHealth} armor {player.Stats.Armor} energy {player.Stats.CurrentEnergy}";
        RunStats run = GameScene.Run;
        return $"combat={turns.IsCombat} turns={turns.Turns.Count} playerTurn={(turns.IsCombat ? turns.IsPlayerTurn.ToString() : "-")} busy={ActionManager.IsBusy} " +
            $"player={playerState} room={(room != null ? room.name + " " + room.type : "none")} exitsOpen={exits} " +
            $"collectables={Object.FindObjectsByType<Collectable>(FindObjectsInactive.Exclude).Length} score={run?.Score} rooms={run?.VisitedRoomCount} " +
            $"enemies={string.Join(",", Object.FindObjectsByType<EnemyStats>(FindObjectsInactive.Exclude).Select(e => e.ID + ":" + e.CurrentHealth))}";
    }

    /// <summary>
    /// The combat readability layer: the grid (shown, fade, tiles) and each entity's ring (<see cref="Rings"/>)
    /// </summary>
    public static string Overlays()
    {
        CombatGrid grid = Object.FindAnyObjectByType<CombatGrid>();
        string gridState = "none";
        if (grid != null)
        {
            var filter = (MeshFilter)typeof(CombatGrid).GetField("meshFilter", Private).GetValue(grid);
            var renderer = (MeshRenderer)typeof(CombatGrid).GetField("meshRenderer", Private).GetValue(grid);
            int tiles = filter.sharedMesh == null ? 0 : filter.sharedMesh.vertexCount / 4;
            gridState = $"shown={typeof(CombatGrid).GetField("shown", Private).GetValue(grid)} fade={(float)typeof(CombatGrid).GetField("fade", Private).GetValue(grid):0.00} " +
                $"rendered={renderer.enabled} tiles={tiles}";
        }
        return $"grid: {gridState} || rings: {Rings()}";
    }

    // Each entity's ring: whether it renders, its fade, and its turn (active), hover and target states as aimed, with their
    // current value
    static string Rings()
    {
        FieldInfo target = typeof(EntityRing).GetField("target", Private), current = typeof(EntityRing).GetField("current", Private);
        FieldInfo ringRenderer = typeof(EntityRing).GetField("ringRenderer", Private);
        return string.Join(" | ", Object.FindObjectsByType<EntityRing>(FindObjectsInactive.Exclude).Select(r => {
            float[] t = (float[])target.GetValue(r), c = (float[])current.GetValue(r);
            return $"{r.name}: rendered={((MeshRenderer)ringRenderer.GetValue(r)).enabled} fade={c[0]:0.00} active={t[1]:0}({c[1]:0.00}) hover={t[2]:0}({c[2]:0.00}) target={t[3]:0}({c[3]:0.00})";
        }));
    }

    /// <summary>
    /// The player's tile, mode and the tiles shown on the board
    /// </summary>
    public static string Player()
    {
        PlayerTurn player = GameScene.Player;
        var shown = Object.FindObjectsByType<Tile>(FindObjectsInactive.Exclude).GroupBy(t => t.Selection).Where(g => g.Key != Tile.SelectionType.NONE)
            .Select(g => g.Key + "=" + g.Count());
        return $"tile={Pointer.Describe(player.GetComponent<TacticsMove>().CurrentTile)} attacking={player.IsAttacking} energy={player.Stats.CurrentEnergy} " +
            $"statuses=[{string.Join(",", player.Stats.StatusEffects.Select(s => s.Data.name + ":" + s.Duration))}] shown=[{string.Join(",", shown)}]";
    }

    /// <summary>
    /// The hover state: hovered tile and entity, target and threat tiles, the enemy info panel, the damage previews, the
    /// rings' hover and target, whether a UI element is under the pointer, and the outlined entities
    /// </summary>
    public static string Hover()
    {
        Tile[] tiles = Object.FindObjectsByType<Tile>(FindObjectsInactive.Exclude);
        VisualElement root = Pointer.HudRoot();
        VisualElement info = root.Q("EntityInfo");
        string infoState = info.ClassListContains("shown") ? "shown " + root.Q<Label>("EntityName").text : "hidden";
        var previews = root.Query<Label>(className: "damage-preview").ToList()
            .Where(l => l.style.display == DisplayStyle.Flex).Select(l => l.text.Replace('\n', ' '));
        return $"tile={Pointer.Describe(BoardPointer.HoveredTile)} entity={(BoardPointer.HoveredEntity != null ? BoardPointer.HoveredEntity.name : "none")} " +
            $"attacking={GameScene.Player.IsAttacking} targetTiles={tiles.Count(t => t.IsTarget)} threatTiles={tiles.Count(t => t.IsThreat)} " +
            $"attackTiles={tiles.Count(t => t.Selection == Tile.SelectionType.ATTACK)} info={infoState} previews=[{string.Join(",", previews)}] " +
            $"outlined=[{string.Join(",", EntityOutline.Shown.Select(o => o.name))}] rings: {Rings()}";
    }
}

/// <summary>
/// The texts of the shown UI documents wider than the room they have: one line (no white-space normal) measured against
/// its parent's content box. Run it in each state to check (a language, a menu, a confirmation)
/// </summary>
public static class Texts
{
    public static string Overflow()
    {
        var found = new List<string>();
        foreach (PanelRenderer document in Object.FindObjectsByType<PanelRenderer>(FindObjectsInactive.Exclude).Where(d => Laconiq.UITK.PanelRoot.Get(d) != null))
            foreach (TextElement text in Laconiq.UITK.PanelRoot.Get(document).Query<TextElement>().ToList())
            {
                if (string.IsNullOrEmpty(text.text) || text.resolvedStyle.whiteSpace == WhiteSpace.Normal || !Shown(text)) continue;
                float room = text.parent != null ? text.parent.contentRect.width : text.layout.width;
                if (room <= 1) continue;
                Vector2 size = text.MeasureTextSize(text.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                if (size.x > room + 1) found.Add($"{document.name}/{text.name}.{string.Join(".", text.GetClasses().Take(2))} '{text.text}' {size.x:0} > {room:0}");
            }
        return found.Count == 0 ? "no text overflows" : string.Join(" | ", found);
    }

    private static bool Shown(VisualElement element)
    {
        for (VisualElement e = element; e != null; e = e.parent)
            if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden || e.resolvedStyle.opacity < 0.05f) return false;
        return true;
    }
}

/// <summary>
/// The HUD tooltips (HudTooltip): shown or not, classes, text, position in the HUD and whether they fit on screen
/// </summary>
public static class Tooltips
{
    public static string Show()
    {
        VisualElement root = Pointer.HudRoot();
        Rect screen = root.worldBound;
        return string.Join(" || ", root.Query<HudTooltip>().ToList().Select(t => {
            Rect r = t.worldBound;
            bool inside = r.xMin >= screen.xMin - 0.5f && r.yMin >= screen.yMin - 0.5f && r.xMax <= screen.xMax + 0.5f && r.yMax <= screen.yMax + 0.5f;
            return $"{t.name}: shown={t.ClassListContains("shown")} opacity={t.resolvedStyle.opacity:0.00} classes=[{string.Join(" ", t.GetClasses())}] " +
                $"rect=({r.xMin:0},{r.yMin:0},{r.width:0}x{r.height:0}) of ({screen.width:0}x{screen.height:0}) onScreen={inside} text=\"{t.text.Replace("\n", " / ")}\"";
        }));
    }
}

/// <summary>
/// The keyboard as the game reads it
/// </summary>
public static class Keys
{
    /// <summary>
    /// Holds (true) or releases (false) a key, by its <see cref="Key"/> name ("LeftAlt", "Space"), written on the game's next
    /// frame as the pointer probes do; the keys held before stay held
    /// </summary>
    public static string Hold(string key, bool down)
    {
        Key k = (Key)System.Enum.Parse(typeof(Key), key, true);
        Pointer.Host.StartCoroutine(WriteNextFrame(k, down));
        return (down ? "holding " : "released ") + k;
    }

    static IEnumerator WriteNextFrame(Key key, bool down)
    {
        yield return null;
        Keyboard keyboard = Keyboard.current;
        var state = new KeyboardState();
        foreach (KeyControl control in keyboard.allKeys)
            if (control.isPressed && control.keyCode != key) state.Set(control.keyCode, true);
        if (down) state.Set(key, true);
        InputState.Change(keyboard, state, InputUpdateType.Dynamic);
    }
}

/// <summary>
/// A virtual gamepad as the game reads it: added on the first call, its buttons and stick written on the game's next frame
/// </summary>
public static class Pad
{
    const string DeviceName = "TTU Virtual Pad";

    static Gamepad Device => InputSystem.devices.FirstOrDefault(d => d.name == DeviceName) as Gamepad ?? InputSystem.AddDevice<Gamepad>(DeviceName);

    // The buttons and the stick held, kept across the calls (each compiles the probes again)
    static uint Buttons { get => (uint)(System.AppDomain.CurrentDomain.GetData("ttu.pad.buttons") ?? 0u); set => System.AppDomain.CurrentDomain.SetData("ttu.pad.buttons", value); }
    static Vector2 Held { get => (Vector2)(System.AppDomain.CurrentDomain.GetData("ttu.pad.stick") ?? Vector2.zero); set => System.AppDomain.CurrentDomain.SetData("ttu.pad.stick", value); }

    // Written at the end of the game's next input update, as a device's own events are: what asks whether a button was
    // pressed this frame (the UI's input module) sees it, which a write between two updates misses
    static void Write()
    {
        Gamepad device = Device;
        System.Action write = null;
        write = () =>
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            InputSystem.onAfterUpdate -= write;
            // The package tells the device played with from the input events, which a state written here doesn't raise
            if (Buttons != 0 || Held != Vector2.zero) Laconiq.Input.InputDevices.Set(Laconiq.Input.InputScheme.Gamepad, Laconiq.Input.GamepadFamily.Xbox);
            // The triggers are axes, not bits of the buttons
            uint buttons = Buttons;
            InputState.Change(device, new GamepadState {
                buttons = buttons, leftStick = Held,
                leftTrigger = (buttons & 1u << (int)GamepadButton.LeftTrigger) != 0 ? 1f : 0f,
                rightTrigger = (buttons & 1u << (int)GamepadButton.RightTrigger) != 0 ? 1f : 0f,
            }, InputUpdateType.Dynamic);
        };
        InputSystem.onAfterUpdate += write;
    }

    /// <summary>
    /// Pushes the left stick (x and y from -1 to 1) for real seconds, then lets it go; 0 seconds holds it until the next call
    /// </summary>
    public static string Stick(float x, float y, float seconds)
    {
        Pointer.Host.StartCoroutine(Push(new Vector2(x, y), seconds));
        return $"stick {x} {y} for {seconds} s";
    }

    static IEnumerator Push(Vector2 stick, float seconds)
    {
        yield return null;
        Held = stick;
        Write();
        if (seconds <= 0f) yield break;
        yield return new WaitForSecondsRealtime(seconds);
        Held = Vector2.zero;
        Write();
    }

    /// <summary>
    /// Presses then releases a button, by its <see cref="GamepadButton"/> name ("South" is A, "East" B, "North" Y,
    /// "LeftShoulder", "RightShoulder", "LeftTrigger", "Start", "Select", "DpadUp")
    /// </summary>
    public static string Tap(string button)
    {
        GamepadButton b = (GamepadButton)System.Enum.Parse(typeof(GamepadButton), button, true);
        Pointer.Host.StartCoroutine(TapNextFrame(b));
        return "tapped " + b;
    }

    static IEnumerator TapNextFrame(GamepadButton button)
    {
        yield return null;
        Buttons |= 1u << (int)button;
        Write();
        yield return new WaitForSecondsRealtime(0.1f);
        Buttons &= ~(1u << (int)button);
        Write();
    }

    /// <summary>
    /// Holds (true) or releases (false) a button, the other held ones kept
    /// </summary>
    public static string Hold(string button, bool down)
    {
        GamepadButton b = (GamepadButton)System.Enum.Parse(typeof(GamepadButton), button, true);
        Pointer.Host.StartCoroutine(HoldNextFrame(b, down));
        return (down ? "holding " : "released ") + b;
    }

    static IEnumerator HoldNextFrame(GamepadButton button, bool down)
    {
        yield return null;
        Buttons = down ? Buttons | 1u << (int)button : Buttons & ~(1u << (int)button);
        Write();
    }

    /// <summary>
    /// The input mode, the tile under the board's pointer (the gamepad's cursor in the Pad mode) and the player's
    /// </summary>
    public static string Show()
    {
        Tile tile = BoardPointer.HoveredTile;
        PlayerTurn player = GameScene.Player;
        string At(Tile t) => t == null ? "none" : $"({t.transform.position.x:0.#},{t.transform.position.z:0.#}) {t.Selection}";
        return $"mode={GameInput.Mode} cursorVisible={UnityEngine.Cursor.visible} hovered={At(tile)} entity={(BoardPointer.HoveredEntity != null ? BoardPointer.HoveredEntity.name : "none")} " +
            $"player={At(player != null ? player.playerMove.CurrentTile : null)} attacking={player != null && player.IsAttacking} " +
            $"artifact={(player != null && player.IsAttacking ? player.playerAttack.currentArtifact.Title : "-")} cameraYaw={Camera.main.transform.eulerAngles.y:0}";
    }
}

/// <summary>
/// The menus covering the game
/// </summary>
public static class Menus
{
    /// <summary>
    /// Opens (true) or closes (false) the pause menu, as the Back key does
    /// </summary>
    public static string Pause(bool open)
    {
        GameScene.UI.uIPause.ToggleOptions(open);
        return $"paused={GameScene.UI.uIPause.IsPaused} blocked={GameScene.IsGameplayBlocked}";
    }

    /// <summary>
    /// Opens the pause menu on its options, at a page (0 Game, 1 Video, 2 Quality, 3 Audio, 4 Controls)
    /// </summary>
    public static string Options(int page)
    {
        UIPause pause = GameScene.UI.uIPause;
        if (!pause.IsPaused) pause.ToggleOptions(true);
        typeof(UIPause).GetMethod("OpenOptions", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(pause, null);
        object view = typeof(UIPause).GetField("options", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(pause);
        view.GetType().GetMethod("ShowPage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(view, new object[] { page });
        return $"options page {page}, paused={pause.IsPaused}";
    }

    /// <summary>
    /// Shows the results screen as at the end of a run (victory or defeat), without ending the run
    /// </summary>
    public static string Results(bool victory)
    {
        Results results = GameScene.UI.GetComponent<Results>();
        typeof(Results).GetMethod("DisplayResultCanvas", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(results, new object[] { victory });
        return $"results shown={results.IsShown}";
    }
}

/// <summary>
/// The settings file (Prefs), which the editor reads once per launch and keeps across Play modes
/// </summary>
public static class Settings
{
    const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;

    /// <summary>
    /// Forgets the settings in memory: the next read loads the file again, as a new launch does. Call it out of Play mode,
    /// after editing, replacing or deleting the file (the editor's is settings-editor.json in the persistent data folder)
    /// </summary>
    public static string Reload()
    {
        foreach (string name in new[] { "ints", "floats", "strings" })
            ((IDictionary)typeof(Prefs).GetField(name, Static).GetValue(null)).Clear();
        typeof(Prefs).GetField("loaded", Static).SetValue(null, false);
        typeof(Prefs).GetField("dirty", Static).SetValue(null, false);
        return "settings forgotten: read again from " + Application.persistentDataPath;
    }

    /// <summary>
    /// Marks the hints as never seen (false) or all seen (true), in memory and in the file at the next save: a first-time
    /// player's hints without touching the other settings
    /// </summary>
    public static string Hints(bool seen)
    {
        string[] ids = { "Deploy", "Turn", "EndTurn", "Chest" };
        foreach (string id in ids)
            if (seen) Prefs.SetInt(GamePrefs.HintPrefix + id, 1);
            else Prefs.DeleteKey(GamePrefs.HintPrefix + id);
        return string.Join(" ", ids.Select(id => id + "=" + (HintCard.IsSeen(id) ? "seen" : "new")));
    }
}

/// <summary>
/// The edition shown: Anniversary or Classic
/// </summary>
public static class Editions
{
    /// <summary>
    /// Sets the edition at once, without the wipe of the options ("Anniversary" or "Classic")
    /// </summary>
    public static string Set(string edition)
    {
        Edition.Set((GameEdition)System.Enum.Parse(typeof(GameEdition), edition, true));
        return Show();
    }

    /// <summary>
    /// Switches the edition behind the wipe and names it once revealed, as the SwitchEdition key does (Edition.Toggle): the
    /// wipe, its loading diamond and percentage, then the toast. Ignored while a transition plays
    /// </summary>
    public static string Switch()
    {
        Edition.Toggle();
        return $"switching from {Edition.Current} (transition playing={Laconiq.UITK.ScreenTransition.IsPlaying})";
    }

    /// <summary>
    /// The edition, its render pipeline and the classic class of the HUD
    /// </summary>
    public static string Show()
    {
        VisualElement hud = GameScene.UI != null ? Pointer.HudRoot() : null;
        return $"edition={Edition.Current} pipeline={(QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "none")} hudClassic={(hud != null ? hud.ClassListContains(MenuScreen.ClassicClassName).ToString() : "no hud")}";
    }

    /// <summary>
    /// Switches the edition <paramref name="times"/> times at once. An even count must give every renderer back the materials
    /// it had (inactive ones included): the differences are listed; then reads <see cref="Leaks"/>
    /// </summary>
    public static string Flip(int times)
    {
        Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
        var before = renderers.ToDictionary(r => r, r => r.sharedMaterials);
        for (int i = 0; i < times; i++)
            Edition.Set(Edition.IsClassic ? GameEdition.Anniversary : GameEdition.Classic);
        if (times % 2 != 0) return Leaks();
        var changed = before.Where(kv => kv.Key != null && !kv.Value.SequenceEqual(kv.Key.sharedMaterials)).Select(kv => kv.Key.name).ToList();
        return $"back={changed.Count == 0} changed={changed.Count} {string.Join(", ", changed.Take(15))} | {Leaks()}";
    }

    /// <summary>
    /// In the Classic, the shown renderers still wearing an Anniversary material that ClassicSkin pairs. Expected: none
    /// </summary>
    public static string Leaks()
    {
        if (!Edition.IsClassic) return "edition=Anniversary";
        EditionSkin skin = GameAssets.Instance.classicSkin;
        var leaks = new List<string>();
        int checkedCount = 0;
        foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (!renderer.enabled) continue;
            checkedCount++;
            foreach (Material material in renderer.sharedMaterials)
                if (material != null && skin.Classic(material) != material) leaks.Add($"{renderer.name}:{material.name}");
        }
        return $"edition=Classic renderers={checkedCount} leaks={leaks.Count} {string.Join(", ", leaks.Distinct().Take(15))}";
    }
}

/// <summary>
/// Turns and combat
/// </summary>
public static class Combat
{
    /// <summary>
    /// Ends the deploy phase of a combat room
    /// </summary>
    public static string Deploy()
    {
        var deploy = Object.FindAnyObjectByType<PlayerDeploy>();
        if (deploy == null) return "no deploy phase";
        deploy.EndDeployPhase();
        return "deployed";
    }

    public static string EndTurn()
    {
        TurnSystem.Instance.EndPlayerTurn();
        return "turn ended";
    }

    /// <summary>
    /// Queues damage from the player on every enemy (999 kills them all)
    /// </summary>
    public static string HitAll(int damage)
    {
        foreach (EnemyStats enemy in Object.FindObjectsByType<EnemyStats>(FindObjectsInactive.Exclude))
        {
            EnemyStats target = enemy;
            ActionManager.AddToBottom(() => target.TakeDamage(GameScene.Player.Stats.DamageTo(target, damage)));
        }
        return "queued";
    }

    public static string Artifacts() =>
        string.Join(" ", GameScene.Player.Inventory.GetPlayerArtifacts().Select((a, i) => $"{i}:{a.ID}(cost {a.Data.cost}, usable {a.CanUse(GameScene.Player.Stats)})"));

    /// <summary>
    /// Selects the artifact and casts it on the first valid tile of its range
    /// </summary>
    public static string Cast(int index)
    {
        PlayerTurn player = GameScene.Player;
        player.Aim(index);
        Artifact artifact = player.playerAttack.currentArtifact;
        if (!player.IsAttacking) return "cannot use " + artifact?.ID;
        Tile tile = Object.FindObjectsByType<Tile>(FindObjectsInactive.Exclude).FirstOrDefault(t => t.Selection == Tile.SelectionType.ATTACK && artifact.CanTarget(t));
        if (tile == null) return "no valid tile in range for " + artifact.ID;
        player.playerAttack.Attack(tile);
        return $"cast {artifact.ID} on {tile.GetEntity()?.name ?? "empty tile"}";
    }

    /// <summary>
    /// Replaces the player's artifacts with the named ones (asset names of Data/Artifacts, comma-separated: "Push,Rush"), in order
    /// </summary>
    public static string Give(string names) => TryGive(names) ? Artifacts() : "unknown artifact in " + names;

    // The artifacts come from the player's catalog (InventoryManager.Create), which holds every ArtifactData by asset name
    internal static bool TryGive(string names)
    {
        InventoryManager inventory = GameScene.Player.Inventory;
        List<Artifact> artifacts = names.Split(',').Select(n => inventory.Create(n.Trim())).ToList();
        if (artifacts.Any(a => a == null)) return false;
        inventory.Data.Replace(artifacts);
        return true;
    }

    /// <summary>
    /// Teleports an entity ("Player", or the first whose name starts with the text) onto the tile at (x, z), as Describe prints it
    /// </summary>
    public static string Place(string id, int x, int z)
    {
        EntityStats entity = Object.FindObjectsByType<EntityStats>(FindObjectsInactive.Exclude).FirstOrDefault(e => e.name.StartsWith(id));
        Tile tile = Pointer.TileAt(x, z);
        if (entity == null || tile == null) return $"no {(entity == null ? "entity " + id : $"tile ({x},{z})")}";
        TacticsMove move = entity.GetComponent<TacticsMove>();
        if (move == null) return entity.name + " has no TacticsMove";
        entity.transform.position = new Vector3(tile.transform.position.x, entity.transform.position.y, tile.transform.position.z);
        move.SetCurrentTileFromRaycast();
        return Entities();
    }

    /// <summary>
    /// Copies an enemy (the first whose name starts with the text, the CombatSandbox's dummy included) onto a free walkable tile, as
    /// <see cref="Place"/> prints it, and adds it to the turns: several targets for a zone attack
    /// </summary>
    public static string Clone(string id, int x, int z)
    {
        EnemyStats source = Object.FindObjectsByType<EnemyStats>(FindObjectsInactive.Exclude).FirstOrDefault(e => e.name.StartsWith(id));
        Tile tile = Pointer.TileAt(x, z);
        if (source == null || tile == null) return $"no {(source == null ? "enemy " + id : $"tile ({x},{z})")}";
        if (!tile.isWalkable || tile.GetEntity() != null) return $"tile ({x},{z}) is {(tile.isWalkable ? "taken" : "not walkable")}";
        GameObject copy = Object.Instantiate(source.gameObject, source.transform.parent);
        copy.name = source.name.Split(new[] { " (copy" }, System.StringSplitOptions.None)[0] + $" (copy {Object.FindObjectsByType<EnemyStats>(FindObjectsInactive.Exclude).Length})";
        copy.transform.position = new Vector3(tile.transform.position.x, source.transform.position.y, tile.transform.position.z);
        TacticsMove move = copy.GetComponent<TacticsMove>();
        // The copy holds its source's tile, which SetCurrentTileFromRaycast would free
        typeof(TacticsMove).GetField("currentTile", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(move, null);
        move.SetCurrentTileFromRaycast();
        TurnSystem.Instance.RegisterEnemy(copy.GetComponent<EntityTurn>());
        TurnSystem.Instance.NotifyTurnOrderChanged();
        return Entities();
    }

    /// <summary>
    /// Makes an enemy (the first whose name starts with the text) cast one of its patterns (by asset name) on the player now,
    /// whatever its range: place them first so that the result makes sense
    /// </summary>
    public static string EnemyCast(string id, string pattern)
    {
        EnemyAttack enemy = Object.FindObjectsByType<EnemyAttack>(FindObjectsInactive.Exclude).FirstOrDefault(e => e.name.StartsWith(id));
        if (enemy == null) return "no enemy " + id;
        var patterns = (List<EnemyPattern>)typeof(EnemyAttack).GetField("patterns", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(enemy);
        FieldInfo data = typeof(Ability).GetField("data", BindingFlags.NonPublic | BindingFlags.Instance);
        string Name(EnemyPattern p) => ((Object)data.GetValue(p)).name;
        EnemyPattern found = patterns.FirstOrDefault(p => Name(p) == pattern);
        // A pattern out of the current set (Drareg's ultimate, his other phase's): from all the enemy's patterns
        EnemyPatternData other = found == null && enemy.TryGetComponent(out EnemyAI ai) ? ai.AllPatterns.FirstOrDefault(d => d != null && d.name == pattern) : null;
        if (other != null) found = new EnemyPattern(other);
        if (found == null) return $"{enemy.name} has no {pattern}: {string.Join(", ", patterns.Select(Name))}";
        enemy.UsePattern(found, GameScene.Player.Stats);
        return $"{enemy.name} casts {pattern}";
    }

    /// <summary>
    /// Each entity's tile, facing and health
    /// </summary>
    public static string Entities() =>
        string.Join(" ", Object.FindObjectsByType<EntityStats>(FindObjectsInactive.Exclude).Select(e =>
            $"{e.name}:{Pointer.Describe(e.GetComponent<TacticsMove>()?.CurrentTile)} at ({e.transform.position.x:0.0},{e.transform.position.z:0.0}) yaw={e.transform.eulerAngles.y:0} hp={e.CurrentHealth}"));

    /// <summary>
    /// Queues a status effect on the player, by asset name (AttackUp, DefenseDown...)
    /// </summary>
    public static string ApplyStatus(string status, int duration)
    {
#if UNITY_EDITOR
        var data = UnityEditor.AssetDatabase.LoadAssetAtPath<StatusEffectData>($"Assets/Data/StatusEffects/{status}.asset");
        ActionManager.AddToBottom(() => GameScene.Player.Stats.AddStatusEffect(data, duration));
        return "queued " + status;
#else
        return "editor only";
#endif
    }
}

/// <summary>
/// The pointer on the board, raised through the room's tile events
/// </summary>
public static class Pointer
{
    internal static void Raise(string eventName, Tile tile)
    {
        var field = typeof(BoardPointer).GetField(eventName, BindingFlags.NonPublic | BindingFlags.Static);
        (field.GetValue(null) as System.Action<Tile>)?.Invoke(tile);
    }

    public static string Describe(Tile tile) => tile == null ? "none" : $"({tile.transform.position.x:0},{tile.transform.position.z:0})";

    // The tile at (x, z), as Describe prints it
    internal static Tile TileAt(int x, int z) =>
        Object.FindObjectsByType<Tile>(FindObjectsInactive.Exclude).FirstOrDefault(t => Describe(t) == $"({x},{z})");

    // The tiles of a selection, the nearest to the player first
    internal static List<Tile> Tiles(Tile.SelectionType type)
    {
        Vector3 player = GameScene.Player.transform.position;
        return Object.FindObjectsByType<Tile>(FindObjectsInactive.Exclude).Where(t => t.Selection == type)
            .OrderBy(t => Vector3.Distance(t.transform.position, player)).ToList();
    }

    // The center of a tile's top
    internal static Vector3 TileTop(Tile tile)
    {
        Vector3 top = tile.transform.position;
        top.y = tile.GetComponent<Collider>().bounds.max.y;
        return top;
    }

    internal static Vector2 TileScreen(Tile tile) => Camera.main.WorldToScreenPoint(TileTop(tile));

    // An exit of the current room by its direction (NORTH, EAST, SOUTH, WEST), or any of them ("ANY")
    internal static TransitionTile Exit(string direction) =>
        Object.FindObjectsByType<TransitionTile>(FindObjectsInactive.Exclude).FirstOrDefault(e => direction == "ANY" || e.direction.ToString() == direction);

    internal static VisualElement HudRoot() =>
        Laconiq.UITK.PanelRoot.Get((PanelRenderer)typeof(Hud).GetField("document", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(GameScene.UI.Hud));

    // The elements under a root matching a query: an element name, ".class" or a type name such as "HealthBar"
    internal static List<VisualElement> Find(VisualElement root, string query) =>
        query.StartsWith(".") ? root.Query(className: query.Substring(1)).ToList()
            : root.Query().Where(e => e.name == query || e.GetType().Name == query).ToList();

    // The mouse is written on the game's next frame, as if the real mouse moved there: the game and the UI Toolkit panels
    // (pointer enter and leave) see it on that frame. The probes run in the editor's input update, where
    // GameInput.PointerPosition doesn't read the game's mouse, and events queued from there land in the editor's buffer
    // while the Game view is unfocused: the state changes from a coroutine of the map, in the Dynamic update
    static void MoveMouse(Vector2 screen) => Write(screen, ButtonDown);

    // The map runs the probes' coroutines in the game; a UI document in the menus' scenes, which have no map
    internal static MonoBehaviour Host => GameScene.Map != null ? GameScene.Map : Object.FindAnyObjectByType<MainMenu>();

    // The last position and button the probes gave the mouse, kept across the probes' assemblies
    internal static Vector2 CursorPosition
    {
        get => System.AppDomain.CurrentDomain.GetData("ttu.cursor") is Vector2 v ? v : new Vector2(Screen.width / 2f, Screen.height / 2f);
        set => System.AppDomain.CurrentDomain.SetData("ttu.cursor", value);
    }

    internal static bool ButtonDown
    {
        get => System.AppDomain.CurrentDomain.GetData("ttu.button") is bool b && b;
        set => System.AppDomain.CurrentDomain.SetData("ttu.button", value);
    }

    // The right button, kept as the left one
    static bool RightDown
    {
        get => System.AppDomain.CurrentDomain.GetData("ttu.rbutton") is bool b && b;
        set => System.AppDomain.CurrentDomain.SetData("ttu.rbutton", value);
    }

    // From a probe (the editor's update): the mouse state is written on the game's next frame
    static void Write(Vector2 screen, bool down)
    {
        CursorPosition = screen;
        ButtonDown = down;
        Host.StartCoroutine(WriteNextFrame(screen, down, RightDown));
    }

    static IEnumerator WriteNextFrame(Vector2 screen, bool down, bool right)
    {
        yield return null;
        Change(screen, down, right);
    }

    // From a coroutine of the game (Studio's mouse steps), already on one of its frames: the mouse state is written at once
    internal static void WriteNow(Vector2 screen, bool down)
    {
        CursorPosition = screen;
        ButtonDown = down;
        Change(screen, down, RightDown);
    }

    // The whole mouse state (the buttons are bits, which a single control can't change)
    static void Change(Vector2 screen, bool down, bool right)
    {
        var state = new MouseState { position = screen };
        if (down) state = state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left);
        if (right) state = state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right);
        InputState.Change(Mouse.current, state, InputUpdateType.Dynamic);
    }

    /// <summary>
    /// Moves the mouse over an entity's model, <paramref name="height"/> meters above its feet: "Player", or the nth enemy
    /// (by x position) whose ID starts with <paramref name="id"/> ("" for any). Read the result with <c>Probe.Hover</c> on the next call
    /// </summary>
    public static string HoverEntity(string id, int n, float height)
    {
        Transform entity = id == "Player" ? GameScene.Player.transform
            : Object.FindObjectsByType<EnemyStats>(FindObjectsInactive.Exclude).Where(e => e.ID.StartsWith(id))
                .OrderBy(e => e.transform.position.x).Select(e => e.transform).ElementAtOrDefault(n);
        if (entity == null) return "no entity " + id + " " + n;
        Vector3 screen = Camera.main.WorldToScreenPoint(entity.position + Vector3.up * height);
        MoveMouse(screen);
        return $"mouse on {entity.name} at {height} m, screen ({screen.x:0},{screen.y:0}), its tile {Describe(entity.GetComponent<TacticsMove>().CurrentTile)}";
    }

    /// <summary>
    /// Moves the mouse over the center of a tile's top, by its position as <c>Describe</c> prints it
    /// </summary>
    public static string HoverTile(int x, int z)
    {
        Tile tile = TileAt(x, z);
        if (tile == null) return "no tile " + x + "," + z;
        MoveMouse(TileScreen(tile));
        return "mouse on tile " + Describe(tile);
    }

    /// <summary>
    /// Moves the mouse over the nth collectable of the current room (by x), <paramref name="height"/> meters above its center
    /// (0: on its orb, which picks its tile), or off it to the side by <paramref name="aside"/> meters; prints its tile and screen position
    /// </summary>
    public static string HoverCollectable(int n, float height, float aside)
    {
        Collectable collectable = Object.FindObjectsByType<Collectable>(FindObjectsInactive.Exclude).OrderBy(c => c.transform.position.x).ElementAtOrDefault(n);
        if (collectable == null) return "no collectable " + n;
        Vector3 screen = Camera.main.WorldToScreenPoint(collectable.transform.position + Vector3.up * height + Camera.main.transform.right * aside);
        MoveMouse(screen);
        return $"mouse on collectable {n} at {height} m, {aside} m aside, screen ({screen.x:0},{screen.y:0}) of {Screen.width}x{Screen.height}";
    }

    /// <summary>
    /// Moves the mouse over an exit of the current room (or "ANY"): its portal and its room on the minimap light up
    /// </summary>
    public static string HoverExit(string direction)
    {
        TransitionTile exit = Exit(direction);
        if (exit == null) return "no exit " + direction;
        Tile tile = exit.GetComponent<Tile>();
        MoveMouse(TileScreen(tile));
        return $"mouse on exit {exit.direction} {Describe(tile)}";
    }

    /// <summary>
    /// Moves the mouse over the nth item of the HUD's timeline (the turn order, player included)
    /// </summary>
    public static string HoverTimeline(int n)
    {
        VisualElement item = HudRoot().Q("Timeline").Query(className: "timeline-item").AtIndex(n);
        if (item == null) return "no timeline item " + n;
        Vector2 screen = MoveMouseTo(item, 0.5f);
        return $"mouse on timeline item {n} ({TurnSystem.Instance.Turns[n].name}) at screen ({screen.x:0},{screen.y:0})";
    }

    /// <summary>
    /// Moves the mouse over the nth HUD element matching <paramref name="query"/> (an element name, ".class" or a type
    /// name such as "HealthBar"), at <paramref name="x"/> (0 to 1) of its width, mid height; "none" moves it to the
    /// middle of the screen. Read the tooltips with <c>Tooltips.Show</c> after the tooltip delay
    /// </summary>
    public static string HoverHud(string query, int n, float x)
    {
        if (query == "none")
        {
            MoveMouse(new Vector2(Screen.width / 2f, Screen.height / 2f));
            return "mouse in the middle of the screen";
        }
        VisualElement element = Find(HudRoot(), query).ElementAtOrDefault(n);
        if (element == null) return "no HUD element " + query + " " + n;
        Vector2 screen = MoveMouseTo(element, x);
        return $"mouse on {query} {n} at {x:0.00} of its width, screen ({screen.x:0},{screen.y:0}), picked {HudRoot().panel.Pick(new Vector2(element.worldBound.xMin + element.worldBound.width * x, element.worldBound.center.y))?.GetType().Name}";
    }

    /// <summary>
    /// As <see cref="HoverHud"/>, over the nth shown element matching a name, a .class or a type name in any open UI document
    /// (the inventory, the menus), the higher sorted documents first
    /// </summary>
    public static string HoverUI(string query, int n, float x)
    {
        var matches = Object.FindObjectsByType<PanelRenderer>(FindObjectsInactive.Exclude).OrderByDescending(d => d.sortingOrder)
            .Select(d => Laconiq.UITK.PanelRoot.Get(d)).Where(root => root != null)
            .SelectMany(root => Find(root, query).Where(e => e.resolvedStyle.display == DisplayStyle.Flex && e.resolvedStyle.visibility == Visibility.Visible && e.worldBound.width > 0))
            .ToList();
        VisualElement element = matches.ElementAtOrDefault(n);
        if (element == null) return $"no shown element {query} {n} ({matches.Count} found)";
        Vector2 screen = MoveMouseTo(element, x);
        return $"mouse on {query} {n} of {matches.Count} at {x:0.00} of its width, screen ({screen.x:0},{screen.y:0})";
    }

    // Moves the mouse over a UI Toolkit element, at x (0 to 1) of its width and mid height
    static Vector2 MoveMouseTo(VisualElement element, float x)
    {
        Vector2 screen = ElementScreen(element, x, 0.5f);
        MoveMouse(screen);
        return screen;
    }

    // The screen position of a point of a UI Toolkit element, at x and y (0 to 1, y from its top) of its size
    internal static Vector2 ElementScreen(VisualElement element, float x, float y)
    {
        IPanel panel = element.panel;
        // ScreenToPanel is affine (y from the top): invert it from two points
        Vector2 origin = RuntimePanelUtils.ScreenToPanel(panel, Vector2.zero);
        Vector2 scale = RuntimePanelUtils.ScreenToPanel(panel, Vector2.one) - origin;
        Rect bound = element.worldBound;
        var point = new Vector2(bound.xMin + bound.width * x, bound.yMin + bound.height * y);
        // The game's screen height, from the panel (it covers the screen): the editor's Screen.height, read from a probe, is
        // the editor window's, not the Game view's on a high density display
        float height = panel.visualTree.worldBound.height / scale.y;
        return new Vector2((point.x - origin.x) / scale.x, height - (point.y - origin.y) / scale.y);
    }

    /// <summary>
    /// Presses (true) or releases (false) the left mouse button where the mouse is: a press is a click for the game (Select)
    /// </summary>
    public static string Press(bool down)
    {
        Write(CursorPosition, down);
        return (down ? "pressed" : "released") + " on " + Describe(BoardPointer.HoveredTile);
    }

    /// <summary>
    /// Presses or releases the right button where the mouse is (the left one kept): the inventory's rotation
    /// </summary>
    public static string PressRight(bool down)
    {
        RightDown = down;
        Write(CursorPosition, ButtonDown);
        return "right " + (down ? "pressed" : "released");
    }

    /// <summary>
    /// Hovers and clicks the nth tile of a selection (MOVEMENT, ATTACK, DEPLOY) by distance to the player, counted from the farthest if negative
    /// </summary>
    public static string Click(string selection, int n)
    {
        var type = (Tile.SelectionType)System.Enum.Parse(typeof(Tile.SelectionType), selection);
        List<Tile> tiles = Tiles(type);
        if (tiles.Count == 0) return "no " + selection + " tile";
        Tile tile = n >= 0 ? tiles[Mathf.Min(n, tiles.Count - 1)] : tiles[Mathf.Max(0, tiles.Count + n)];
        Raise("TileHovered", tile);
        Raise("TileClicked", tile);
        return $"clicked {Describe(tile)} among {tiles.Count} {selection}";
    }

    /// <summary>
    /// Clicks an exit of the room (NORTH, EAST, SOUTH, WEST, or ANY): the player walks to it and changes room out of combat
    /// </summary>
    public static string ClickExit(string direction)
    {
        TransitionTile exit = Exit(direction);
        if (exit == null) return "no exit " + direction;
        Tile tile = exit.GetComponent<Tile>();
        Raise("TileHovered", tile);
        Raise("TileClicked", tile);
        return $"clicked exit {exit.direction} ({tile.Selection})";
    }
}

/// <summary>
/// The inventory screen and the chests
/// </summary>
public static class Bag
{
    static string Grid(TetrisInventoryData data) => $"{data.Items.Count} items [{string.Join(",", data.Items.Select(i => i.itemData.ID + "@" + i.slot))}]";

    public static string Show()
    {
        InventoryScreen screen = GameScene.UI.Inventory;
        return $"open={screen.IsOpen} player: {Grid(screen.PlayerInventory.Data)} chest: {Grid(screen.Chest.Data)}";
    }

    public static string Toggle()
    {
        GameScene.UI.Inventory.Toggle();
        return Show();
    }

    /// <summary>
    /// Picks up the room's collectable, opening its chest grid
    /// </summary>
    public static string PickUp()
    {
        var collectable = Object.FindAnyObjectByType<Collectable>();
        if (collectable == null) return "no collectable";
        Open(collectable);
        return Show();
    }

    internal static void Open(Collectable collectable) =>
        typeof(Collectable).GetMethod("TryPickUp", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(collectable, null);

    /// <summary>
    /// Moves the first item of the chest that fits to the first free slot of the player's grid, as a drag and drop would
    /// </summary>
    public static string TakeFromChest()
    {
        TetrisInventoryData chest = GameScene.UI.Inventory.Chest.Data;
        if (chest == null || chest.Items.Count == 0) return "empty chest";
        return Take() != null ? Show() : "no room for " + string.Join(",", chest.Items.Select(i => i.itemData.ID));
    }

    // The item moved, null when the chest is empty or nothing of it fits
    internal static TetrisInventoryItem Take()
    {
        InventoryScreen screen = GameScene.UI.Inventory;
        if (screen.Chest.Data == null) return null;
        foreach (TetrisInventoryItem item in screen.Chest.Data.Items.ToList())
            if (GameScene.Player.Inventory.Data.FindSlotForItem(item, out Vector2Int slot))
            {
                screen.Chest.Data.RemoveItem(item);
                screen.PlayerInventory.AddItem(slot, item);
                return item;
            }
        return null;
    }
}

/// <summary>
/// Rooms
/// </summary>
public static class World
{
    /// <summary>
    /// Moves to the adjacent room at once (NORTH, EAST, SOUTH, WEST)
    /// </summary>
    public static string Move(string direction)
    {
        Direction to = (Direction)System.Enum.Parse(typeof(Direction), direction);
        Room room = Object.FindAnyObjectByType<Room>();
        // Moving where the room has no exit would load no room and throw in Map.EnterRoom
        if (room != null && !room.Exits.Any(e => e.direction == to))
            return $"no {direction} exit in {room.name}: {string.Join(",", room.Exits.Select(e => e.direction))}";
        GameScene.Map.MoveToAdjacentRoom(to);
        return "moving " + direction;
    }
}

/// <summary>
/// The game feel of the hits: time scale and hit stops, camera shake, hit flashes
/// </summary>
public static class Feel
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    static string Camera(out float offset)
    {
        var impact = Object.FindAnyObjectByType<ImpactFeedback>();
        offset = 0;
        if (impact == null) return "no ImpactFeedback";
        var camera = (Transform)typeof(ImpactFeedback).GetField("shakenCamera", Private).GetValue(impact);
        var start = (Vector3)typeof(ImpactFeedback).GetField("startPosition", Private).GetValue(impact);
        var startRotation = (Quaternion)typeof(ImpactFeedback).GetField("startRotation", Private).GetValue(impact);
        float trauma = (float)typeof(ImpactFeedback).GetField("trauma", Private).GetValue(impact);
        Vector3 focus = FocusOffset();
        // The rest framed higher by the edition (EditionProfile.cameraLift), as ImpactFeedback places it
        var zoomed = (UnityEngine.Camera)typeof(ImpactFeedback).GetField("zoomedCamera", Private).GetValue(impact);
        if (zoomed != null) start += startRotation * Vector3.down * (Edition.Profile.cameraLift * 2 * (float)typeof(ImpactFeedback).GetField("restSize", Private).GetValue(impact));
        // The shake's offset, around the rest moved by the turn focus
        offset = Vector3.Distance(camera.localPosition, start + focus);
        return $"camera offset {offset * 100:0.00}cm roll {Quaternion.Angle(camera.localRotation, startRotation):0.00}deg trauma {trauma:0.00} shakeSetting {Laconiq.Settings.ComfortSettings.ShakeScale:0.00} " +
            $"turnFocus {focus.magnitude * 100:0.00}cm fromRest {Vector3.Distance(camera.localPosition, start) * 100:0.000}cm";
    }

    static Vector3 FocusOffset()
    {
        var focus = Object.FindAnyObjectByType<TurnCameraFocus>();
        return focus != null ? focus.Offset : Vector3.zero;
    }

    static string Flashes() => $"flashes shown {HitFlash.Shown.Count} [{string.Join(",", HitFlash.Shown.Select(f => f.Amount.ToString("0.00")))}]";

    /// <summary>
    /// The time scale, the camera against its rest and the hit flashes shown
    /// </summary>
    public static string Show() =>
        $"timeScale {Time.timeScale:0.00} paused {GameTime.IsPaused} {Camera(out _)} {Flashes()}";

    /// <summary>
    /// Watches for real seconds and logs, as "[feel] ...", each hit (health lost, weight) and death, each hit stop (frozen real time),
    /// the strongest flash and camera offset until all is back to rest, then the state at the end. Read them with
    /// <c>unity --json command console get --level log</c>
    /// </summary>
    public static string Watch(float seconds)
    {
        float start = Time.unscaledTime;
        void Log(string message) => Debug.Log($"[feel] +{Time.unscaledTime - start:0.000}s {message}");
        float maxFlash = 0, maxOffset = 0;
        bool reported = true;
        System.Action<EntityStats, int, int> onDamage = (entity, amount, healthLost) =>
        {
            if (!reported) Log($"  strongest flash {maxFlash:0.00} camera offset {maxOffset * 100:0.00}cm");
            Log($"hit {entity.name} damage {amount} health lost {healthLost}");
            maxFlash = maxOffset = 0;
            reported = false;
        };
        System.Action<EntityStats, float> onWeighed = (entity, weight) => Log($"  weight {weight:0.00}");
        System.Action<EntityStats> onDied = entity =>
        {
            Log($"died {entity.name}");
            reported = false;
        };
        GameEvents.DamageTaken += onDamage;
        GameEvents.EntityDied += onDied;
        ImpactFeedback.HitWeighed += onWeighed;
        ActionManager.Run(Run());
        return $"watching {seconds}s";

        System.Collections.IEnumerator Run()
        {
            float frozenSince = -1;
            while (Time.unscaledTime - start < seconds)
            {
                bool frozen = Time.timeScale == 0 && !GameTime.IsPaused;
                if (frozen && frozenSince < 0) frozenSince = Time.unscaledTime;
                else if (!frozen && frozenSince >= 0)
                {
                    Log($"  hit stop {Time.unscaledTime - frozenSince:0.000}s, then timeScale {Time.timeScale:0.00}");
                    frozenSince = -1;
                }
                foreach (HitFlash flash in HitFlash.Shown) maxFlash = Mathf.Max(maxFlash, flash.Amount);
                Camera(out float offset);
                maxOffset = Mathf.Max(maxOffset, offset);
                if (!reported && HitFlash.Shown.Count == 0 && offset < 1e-5f && Time.timeScale == 1)
                {
                    Log($"  strongest flash {maxFlash:0.00} camera offset {maxOffset * 100:0.00}cm, back to rest");
                    reported = true;
                }
                yield return null;
            }
            GameEvents.DamageTaken -= onDamage;
            GameEvents.EntityDied -= onDied;
            ImpactFeedback.HitWeighed -= onWeighed;
            if (!reported) Log($"  strongest flash {maxFlash:0.00} camera offset {maxOffset * 100:0.00}cm");
            Log("end: " + Show());
        }
    }
}

/// <summary>
/// The room transition: the HUD's SlantedWipe (Hud.Fade, com.laconiq.uitk's)
/// </summary>
public static class Transition
{
    static Laconiq.UITK.SlantedWipe Wipe => GameScene.UI.Fade;

    static string State(Laconiq.UITK.SlantedWipe wipe)
    {
        if (wipe == null) return "no wipe";
        Rect rect = wipe.worldBound;
        return $"wipe {wipe.Current} {wipe.Progress:0.00} plain {wipe.Plain} display {wipe.resolvedStyle.display} picking {wipe.pickingMode} " +
            $"duration {wipe.Duration:0.00}s fill #{ColorUtility.ToHtmlStringRGBA(wipe.FillColor)} rect {rect.width:0}x{rect.height:0}";
    }

    // The element the pointer would pick at the middle of the HUD
    static string PickedAtCenter(Laconiq.UITK.SlantedWipe wipe)
    {
        if (wipe?.panel == null) return "no panel";
        VisualElement root = wipe.parent;
        VisualElement picked = wipe.panel.Pick(root.worldBound.center);
        return picked == null ? "nothing (the game gets the pointer)" : $"{picked.GetType().Name} '{picked.name}'";
    }

    /// <summary>
    /// The wipe's phase, progress, display, picking mode, duration, colors, and what the pointer picks at the middle of the screen
    /// </summary>
    public static string Show() => $"{State(Wipe)}; picked at center: {PickedAtCenter(Wipe)}";
}

/// <summary>
/// The run's seed and randomness (GameRandom): a new run on a given seed, and where its streams are
/// </summary>
public static class Seeds
{
    /// <summary>
    /// Starts a new run (the game scene, through the wipe) on the seed, from any scene; 0 draws one
    /// </summary>
    public static string Start(int seed)
    {
        GameFlow.StartRun(seed);
        return "new run on seed " + (seed == 0 ? "drawn" : seed.ToString());
    }

    /// <summary>
    /// Goes on with the suspended run, as the main menu's Continue
    /// </summary>
    public static string Continue()
    {
        GameFlow.ContinueRun();
        return RunSave.Resumed != null ? $"continuing seed {RunSave.Resumed.seed} room {RunSave.Resumed.room}" : "no run to continue";
    }

    /// <summary>
    /// The seed, each stream's state, the player's name and the map: each room's prefab and layout by position
    /// </summary>
    public static string Show()
    {
        string streams = string.Join(",", GameRandom.Save().Select(stream => stream.name + ":" + ((ulong)stream.state).ToString("x16")));
        Map map = GameScene.Map;
        string rooms = map == null ? "" : string.Concat(map.AllRooms.Select(r => $" ({r.position.x},{r.position.y}){r.room.PrefabName}#{r.room.GetLayoutIndex()}"));
        return $"seed={GameRandom.Seed} streams={streams} name={GameScene.Run?.PlayerName} rooms:{rooms}";
    }
}

/// <summary>
/// The run's command journal (CommandLog) and its replay (CommandReplay)
/// </summary>
public static class Replay
{
    /// <summary>
    /// Replays a journal: "current" (commands.json), "previous", "replay", or a path; copied aside first, the replay's own
    /// new run rotating the files
    /// </summary>
    public static string Start(string which)
    {
        string path = which switch
        {
            "current" => CommandLog.CurrentPath,
            "previous" => CommandLog.PreviousPath,
            "replay" => CommandLog.ReplayPath,
            _ => which,
        };
        string copy = System.IO.Path.Combine(Application.temporaryCachePath, "replayed-commands.json");
        System.IO.File.Copy(path, copy, true);
        return CommandReplay.Play(copy) ? "replaying " + path : CommandReplay.Status;
    }

    public static string Status() => CommandReplay.Status;

    public static string Stop()
    {
        CommandReplay.Stop();
        return CommandReplay.Status;
    }

    /// <summary>
    /// The live journal: seed, count, player turn and its last commands
    /// </summary>
    public static string Journal(int last)
    {
        CommandJournal journal = CommandLog.Journal;
        if (journal == null) return "no journal";
        return $"seed={journal.seed} edition={journal.edition} commands={journal.commands.Count} playerTurn={CommandLog.PlayerTurn} replaying={CommandLog.Replaying} | "
            + string.Join(" | ", journal.commands.Skip(Mathf.Max(0, journal.commands.Count - last)).Select(c => c.ToString()));
    }
}

/// <summary>
/// The game's logical state (StateSnapshot): its fingerprint, its dump, the journal's recorded states
/// </summary>
public static class State
{
    public static string Hash() => StateSnapshot.Capture().Hash();

    public static string Dump() => StateSnapshot.Capture().Dump();

    /// <summary>
    /// The live journal's last recorded states
    /// </summary>
    public static string Checkpoints(int last)
    {
        CommandJournal journal = CommandLog.Journal;
        if (journal == null) return "no journal";
        return $"{journal.checkpoints.Count} states | " + string.Join(" | ", journal.checkpoints.Skip(Mathf.Max(0, journal.checkpoints.Count - last)).Select(c => c.ToString()));
    }
}

/// <summary>
/// To film the game (the sound-brief skill): a visible cursor drawn over everything, a mouse that glides and clicks like a
/// hand would, inventory drags, a relic of a given rarity
/// </summary>
public static class Studio
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    // ---------- Mouse
    // Its steps run in a coroutine of the game, on its frames: each one writes the mouse state at once (Pointer.WriteNow)

    static IEnumerator Glide(Vector2 to, float seconds)
    {
        Vector2 from = Pointer.CursorPosition;
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
        {
            Pointer.WriteNow(Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, t / seconds)), Pointer.ButtonDown);
            yield return null;
        }
        Pointer.WriteNow(to, Pointer.ButtonDown);
        yield return null;
    }

    static void Button(bool down) => Pointer.WriteNow(Pointer.CursorPosition, down);

    static IEnumerator ClickHere()
    {
        Button(true);
        yield return null;
        yield return null;
        Button(false);
        yield return null;
    }

    /// <summary>
    /// A sequence of mouse steps run on the game's frames: "tile x z seconds", "hud query n x seconds", "exit direction seconds",
    /// "piece n seconds", "slot x y seconds", "screen x y seconds" (fractions of the screen), "click", "down", "up",
    /// "wait seconds", separated by ';'
    /// </summary>
    public static string Mouse_(string steps)
    {
        Pointer.Host.StartCoroutine(Run(steps));
        return "running " + steps;
    }

    static IEnumerator Run(string steps)
    {
        foreach (string raw in steps.Split(';'))
        {
            string[] p = raw.Trim().Split(' ');
            switch (p[0])
            {
                case "tile":
                    Tile tile = Pointer.TileAt(int.Parse(p[1]), int.Parse(p[2]));
                    if (tile != null) yield return Glide(Pointer.TileScreen(tile), F(p[3]));
                    break;
                case "hud":
                    VisualElement element = Pointer.Find(Pointer.HudRoot(), p[1]).ElementAtOrDefault(int.Parse(p[2]));
                    if (element != null) yield return Glide(Pointer.ElementScreen(element, F(p[3]), 0.5f), F(p[4]));
                    break;
                case "exit":
                    // exit <NORTH|EAST|SOUTH|WEST|ANY> <seconds>: an exit of the room
                    TransitionTile exit = Pointer.Exit(p[1]);
                    if (exit != null) yield return Glide(Pointer.TileScreen(exit.GetComponent<Tile>()), F(p[2]));
                    break;
                case "screen":
                    yield return Glide(new Vector2(Screen.width * F(p[1]), Screen.height * F(p[2])), F(p[3]));
                    break;
                case "piece":
                    // piece <n> <seconds>: the nth piece of the player's grid
                    VisualElement piece = PlayerPieces().Select(pair => pair.piece).ElementAtOrDefault(int.Parse(p[1]));
                    if (piece != null) yield return Glide(Pointer.ElementScreen(piece, 0.3f, 0.5f), F(p[2]));
                    break;
                case "slot":
                    // slot <x> <y> <seconds>: a slot of the player's grid, by its column and row
                    yield return Glide(Pointer.ElementScreen(Slots()[int.Parse(p[1]), int.Parse(p[2])], 0.5f, 0.5f), F(p[3]));
                    break;
                case "click": yield return ClickHere(); break;
                case "down": Button(true); yield return null; break;
                case "up": Button(false); yield return null; break;
                case "wait": yield return new WaitForSecondsRealtime(F(p[1])); break;
            }
        }
    }

    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    // The pieces of the player's grid with their items, row by row. Read as a plain dictionary: its values are the
    // inventory's own element type
    static List<(TetrisInventoryItem item, VisualElement piece)> PlayerPieces()
    {
        var images = (IDictionary)typeof(TetrisInventory).GetField("itemImages", Private).GetValue(GameScene.UI.Inventory.PlayerInventory);
        return images.Keys.Cast<TetrisInventoryItem>().OrderBy(item => item.slot.y).ThenBy(item => item.slot.x)
            .Select(item => (item, piece: (VisualElement)images[item])).ToList();
    }

    static VisualElement[,] Slots() =>
        (VisualElement[,])typeof(TetrisInventory).GetField("slots", Private).GetValue(GameScene.UI.Inventory.PlayerInventory);

    public static string Pieces()
    {
        VisualElement[,] slots = Slots();
        return $"grid {slots.GetLength(0)}x{slots.GetLength(1)}: " + string.Join(" ", PlayerPieces().Select(pair => $"{pair.item.itemData.ID}@{pair.item.slot}"));
    }

    // ---------- Cursor drawn over every panel, following the probes' mouse
    public static string Cursor(bool on)
    {
        GameObject existing = GameObject.Find("StudioCursor");
        if (existing != null) Object.Destroy(existing);
        if (!on) return "cursor off";
        var go = new GameObject("StudioCursor");
        go.SetActive(false);
        Component panel = Laconiq.UITK.PanelRoot.Add(go, GameAssets.Instance.panelSettings, 2000);
        go.SetActive(true);
        var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
        arrow.style.position = Position.Absolute;
        arrow.style.width = 40;
        arrow.style.height = 40;
        arrow.generateVisualContent += context =>
        {
            Painter2D p = context.painter2D;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(0, 0)); p.LineTo(new Vector2(0, 26)); p.LineTo(new Vector2(7, 20)); p.LineTo(new Vector2(12, 31));
            p.LineTo(new Vector2(17, 29)); p.LineTo(new Vector2(12, 18)); p.LineTo(new Vector2(21, 18)); p.ClosePath();
            p.fillColor = Color.white; p.Fill();
            p.strokeColor = Color.black; p.lineWidth = 2; p.Stroke();
        };
        PanelScreen.OnBuilt(panel, root => { root.pickingMode = PickingMode.Ignore; root.Add(arrow); });
        go.AddComponent<CursorFollower>().Init(arrow);
        return "cursor on";
    }

    class CursorFollower : MonoBehaviour
    {
        VisualElement arrow;
        public void Init(VisualElement arrow) => this.arrow = arrow;
        void LateUpdate()
        {
            if (arrow?.panel == null) return;
            Vector2 screen = Pointer.CursorPosition;
            Vector2 panel = RuntimePanelUtils.ScreenToPanel(arrow.panel, new Vector2(screen.x, Screen.height - screen.y));
            arrow.style.left = panel.x;
            arrow.style.top = panel.y;
        }
    }

    // ---------- Game state
    public static string Tiles(string selection)
    {
        var type = (Tile.SelectionType)System.Enum.Parse(typeof(Tile.SelectionType), selection);
        return string.Join(" ", Pointer.Tiles(type).Select(Pointer.Describe)) + " | player on " + Pointer.Describe(GameScene.Player.GetComponent<TacticsMove>().CurrentTile);
    }

    /// <summary>
    /// Spawns a relic holding one artifact of the rarity (COMMON, RARE, EPIC, LEGENDARY) on a tile of the room
    /// </summary>
    public static string SpawnOrb(string rarity, int x, int z)
    {
#if UNITY_EDITOR
        var r = (ArtifactRarity)System.Enum.Parse(typeof(ArtifactRarity), rarity);
        ArtifactData data = UnityEditor.AssetDatabase.FindAssets("t:ArtifactData", new[] { "Assets/Data/Artifacts" })
            .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<ArtifactData>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)))
            .FirstOrDefault(d => d.rarity == r);
        Tile tile = Pointer.TileAt(x, z);
        if (data == null || tile == null) return "no artifact or tile";
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<Collectable>("Assets/Prefabs/Collectables/Collectable.prefab");
        Collectable collectable = Object.Instantiate(prefab);
        collectable.SetArtifacts(new List<Artifact> { new Artifact(data) });
        collectable.transform.SetParent(GameScene.Map.CurrentRoom.transform);
        collectable.transform.position = Pointer.TileTop(tile);
        return $"{data.name} ({r}) on {Pointer.Describe(tile)}";
#else
        return "editor only";
#endif
    }

    public static string Orbs() => string.Join(" ", Object.FindObjectsByType<Collectable>(FindObjectsInactive.Exclude)
        .Select(c => $"{typeof(Collectable).GetField("bestRarity", Private).GetValue(c)}@({c.transform.position.x:0},{c.transform.position.z:0})"));

    public static string ClearOrbs()
    {
        foreach (Collectable c in Object.FindObjectsByType<Collectable>(FindObjectsInactive.Exclude)) Object.Destroy(c.gameObject);
        return "cleared";
    }

    /// <summary>
    /// The type of the room behind each exit of the current room (and whether it was visited): to pick the exit a shot needs
    /// </summary>
    public static string Neighbours()
    {
        Map map = GameScene.Map;
        var result = new List<string>();
        foreach (Direction d in new[] { Direction.NORTH, Direction.EAST, Direction.SOUTH, Direction.WEST })
        {
            Vector2Int p = map.CurrentRoomPosition + DirectionConverter.DirToVect(d);
            if (p.x < 0 || p.y < 0 || p.x >= map.Rooms.Count || p.y >= map.Rooms[p.x].Count || map.Rooms[p.x][p.y] == null) continue;
            RoomInfo room = map.Rooms[p.x][p.y];
            result.Add($"{d}:{room.GetRoomType()}{(room.IsAlreadyVisited() ? "(visited)" : "")}");
        }
        return string.Join(" ", result);
    }

    public static string EnemyHealth(int health)
    {
        FieldInfo field = typeof(EntityStats).GetField("currentHealth", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
        EnemyStats[] enemies = Object.FindObjectsByType<EnemyStats>(FindObjectsInactive.Exclude);
        foreach (EnemyStats enemy in enemies) field.SetValue(enemy, health);
        return string.Join(" ", enemies.Select(e => $"{e.name}:{e.CurrentHealth}"));
    }
}

/// <summary>
/// Plays a run by itself through the game's own entry points, so that every decision lands in the command journal and the
/// run replays (CommandReplay): deploys, casts the first artifact that reaches an enemy, shields itself (Shield, Bastion,
/// Barrier) when an enemy is close, keeps about 4 m from the nearest enemy, ends its turn, empties the chests into the grid,
/// takes exits, then F8's jump to Drareg (Map.JumpTo). Ticks in EditorApplication.update; its state lives in the AppDomain,
/// each script run being a new assembly. Start(rooms, goBoss, give) ; Status ; Stop. "give" replaces the grid at the start
/// (asset names, recorded as an Inventory command): a weak kit dies before Drareg
/// </summary>
public static class Bot
{
    static System.AppDomain D => System.AppDomain.CurrentDomain;

    class Memory
    {
        public int roomsWanted; public bool goBoss; public string give;
        public int roomsDone; public bool given; public bool jumped;
        public double waitUntil; public int movedTurn = -1; public int castsThisTurn; public int turnSeen = -1;
        public Direction cameFrom = Direction.NULL; public string lastRoom = "";
        public HashSet<string> looted = new HashSet<string>();
        public List<string> log = new List<string>(); public string status = "starting"; public bool done;
        public System.Random rng = new System.Random(7);
        public double started;
    }

    public static string Start(int rooms, bool goBoss, string give)
    {
        Stop();
        var s = new Memory { roomsWanted = rooms, goBoss = goBoss, give = give, started = Now };
        UnityEditor.EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            if (!UnityEditor.EditorApplication.isPlaying || s.done) { UnityEditor.EditorApplication.update -= tick; if (!s.done) { s.status = "stopped: play mode left"; s.done = true; } return; }
            try { Tick(s); } catch (System.Exception e) { s.log.Add("exception " + e.GetType().Name + ": " + e.Message); s.waitUntil = Now + 1; }
        };
        D.SetData("bot.state", s); D.SetData("bot.tick", tick);
        UnityEditor.EditorApplication.update += tick;
        return "bot started";
    }

    // The state is read by its fields' names: it belongs to the assembly of the run that started the bot
    public static string Status()
    {
        if (!(D.GetData("bot.state") is object o)) return "no bot";
        var t = o.GetType();
        var log = (List<string>)t.GetField("log").GetValue(o);
        return $"{t.GetField("status").GetValue(o)} | rooms {t.GetField("roomsDone").GetValue(o)} | {(Now - (double)t.GetField("started").GetValue(o)):F0}s | last: {string.Join(" / ", log.Skip(Mathf.Max(0, log.Count - 6)))}";
    }

    public static string Stop()
    {
        if (D.GetData("bot.tick") is UnityEditor.EditorApplication.CallbackFunction tick) UnityEditor.EditorApplication.update -= tick;
        if (D.GetData("bot.state") is object o) o.GetType().GetField("done").SetValue(o, true);
        D.SetData("bot.tick", null);
        return "stopped";
    }

    static double Now => UnityEditor.EditorApplication.timeSinceStartup;

    static void Log(Memory s, string line) { s.log.Add(line); if (s.log.Count > 200) s.log.RemoveAt(0); }

    static void Tick(Memory s)
    {
        if (Now < s.waitUntil) return;
        s.waitUntil = Now + 0.3;
        Map map = GameScene.Map; PlayerTurn player = GameScene.Player; TurnSystem turns = TurnSystem.Instance;
        if (map == null || turns == null || map.CurrentRoom == null) { s.status = "waiting for the game"; return; }
        if (player == null || player.Stats.CurrentHealth <= 0) { Finish(s, "player dead"); return; }
        if (ActionManager.IsBusy) return;
        Room room = map.CurrentRoom;
        if (room.name != s.lastRoom) { s.lastRoom = room.name; Log(s, "room " + room.name + " " + room.type); s.waitUntil = Now + 3; return; }
        var enemies = Object.FindObjectsByType<EnemyStats>(FindObjectsInactive.Exclude).Where(e => e.CurrentHealth > 0).ToList();

        if (!s.given && !string.IsNullOrEmpty(s.give) && !turns.IsCombat)
        {
            Log(s, (Combat.TryGive(s.give) ? "given " : "unknown artifact in ") + s.give);
            s.given = true;
            return;
        }

        if (!turns.IsCombat)
        {
            if (enemies.Count > 0)
            {
                var deploy = Object.FindAnyObjectByType<PlayerDeploy>();
                if (deploy != null) { deploy.EndDeployPhase(); Log(s, "deployed"); s.waitUntil = Now + 2; }
                s.status = "deploy";
                return;
            }
            if (room.type == RoomType.BOSS && s.jumped) { Finish(s, "victory: Drareg dead"); return; }
            if (GameScene.UI.Inventory.IsOpen) { GameScene.UI.Inventory.Toggle(); s.waitUntil = Now + 1; return; }
            var collectable = Object.FindAnyObjectByType<Collectable>();
            if (collectable != null && s.looted.Add(room.name + collectable.transform.position.GetHashCode()))
            {
                Bag.Open(collectable);
                s.waitUntil = Now + 1.5; Log(s, "chest opened");
                return;
            }
            if (GameScene.UI.Inventory.IsOpen && Bag.Take() is TetrisInventoryItem taken) { Log(s, "took " + taken.itemData.ID); s.waitUntil = Now + 0.5; return; }
            if (s.roomsDone < s.roomsWanted)
            {
                var exits = room.Exits.Select(e => e.direction).ToList();
                if (exits.Count == 0) { Finish(s, "no exit"); return; }
                var forward = exits.Where(d => d != s.cameFrom).ToList();
                if (forward.Count == 0) forward = exits;
                Direction to = forward[s.rng.Next(forward.Count)];
                s.cameFrom = DirectionConverter.GetOppositeDirection(to); s.roomsDone++;
                map.MoveToAdjacentRoom(to); Log(s, "exit " + to); s.waitUntil = Now + 8; s.status = "moving";
                return;
            }
            if (s.goBoss && !s.jumped)
            {
                if (!map.TryFindRoom(RoomType.BOSS, out Vector2Int boss)) { Finish(s, "no boss room"); return; }
                s.jumped = true; map.JumpTo(boss); Log(s, $"JumpTo boss ({boss.x},{boss.y})"); s.waitUntil = Now + 10; s.status = "to the boss";
                return;
            }
            Finish(s, "rooms done");
            return;
        }

        if (!turns.IsPlayerTurn) { s.status = "enemy turn"; return; }
        int turn = CommandLog.PlayerTurn;
        if (turn != s.turnSeen) { s.turnSeen = turn; s.castsThisTurn = 0; s.waitUntil = Now + 0.8; return; }
        s.status = $"player turn {turn}";
        if (player.playerMove != null && player.playerMove.IsMoving) return;

        // A cast on an enemy, the first artifact that can
        var artifacts = player.Inventory.GetPlayerArtifacts();
        if (s.castsThisTurn < 6)
            for (int i = 0; i < artifacts.Count; i++)
            {
                if (!artifacts[i].CanUse(player.Stats)) continue;
                player.Aim(i);
                if (!player.IsAttacking) continue;
                Artifact artifact = player.playerAttack.currentArtifact;
                Tile tile = Object.FindObjectsByType<Tile>(FindObjectsInactive.Exclude)
                    .Where(t => t.Selection == Tile.SelectionType.ATTACK && artifact.CanTarget(t) && t.GetEntity() != null && t.GetEntity().GetComponent<EnemyStats>() != null)
                    .FirstOrDefault();
                if (tile == null) continue;
                player.playerAttack.Attack(tile);
                s.castsThisTurn++; Log(s, $"t{turn} cast {artifact.ID} on {tile.GetEntity()?.name}"); s.waitUntil = Now + 1;
                return;
            }

        // A shield on itself when an enemy is close
        for (int i = 0; i < artifacts.Count; i++)
        {
            if (!(artifacts[i].ID.Contains("Shield") || artifacts[i].ID.Contains("Bastion") || artifacts[i].ID.Contains("Barrier")) || !artifacts[i].CanUse(player.Stats)) continue;
            if (!enemies.Any(e => Vector3.Distance(e.transform.position, player.transform.position) < 3.5f)) break;
            player.Aim(i);
            if (!player.IsAttacking) break;
            Artifact shield = player.playerAttack.currentArtifact;
            Tile self = Object.FindObjectsByType<Tile>(FindObjectsInactive.Exclude)
                .FirstOrDefault(t => t.Selection == Tile.SelectionType.ATTACK && shield.CanTarget(t) && t.GetEntity() == (TacticsMove)player.playerMove);
            if (self == null) break;
            player.playerAttack.Attack(self); s.castsThisTurn++; Log(s, $"t{turn} shield"); s.waitUntil = Now + 1;
            return;
        }

        // Once a turn, to the tile about 4 m from the nearest enemy: in range of the shots, out of the melee
        if (s.movedTurn != turn && enemies.Count > 0)
        {
            s.movedTurn = turn;
            player.Move();
            Vector3 p = player.transform.position;
            float Score(Vector3 at) => Mathf.Abs(enemies.Min(e => Vector3.Distance(e.transform.position, at)) - 4f);
            Tile best = Object.FindObjectsByType<Tile>(FindObjectsInactive.Exclude).Where(t => t.Selection == Tile.SelectionType.MOVEMENT)
                .OrderBy(t => Score(t.transform.position)).FirstOrDefault();
            if (best != null && Score(best.transform.position) < Score(p) - 0.5f)
            {
                Pointer.Raise("TileHovered", best); Pointer.Raise("TileClicked", best);
                Log(s, $"t{turn} move to keep 4 m"); s.waitUntil = Now + 2;
                return;
            }
        }

        turns.EndPlayerTurn(); Log(s, $"t{turn} end turn"); s.waitUntil = Now + 2;
    }

    static void Finish(Memory s, string why) { s.status = "done: " + why; s.done = true; Log(s, why); }
}
