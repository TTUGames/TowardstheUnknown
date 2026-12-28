using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The settings of an edition (Assets/Data/Editions), read through <see cref="Edition.Profile"/> by the systems that differ
/// between the editions without being turned off as a whole. Only settings: a system that needs more is an
/// <see cref="EditionOnly"/> or a pair of the <see cref="EditionSkin"/>
/// </summary>
[CreateAssetMenu(fileName = "EditionProfile", menuName = "TTU/Edition Profile")]
public class EditionProfile : ScriptableObject
{
    [Tooltip("Set on the quality level while the edition is shown; none keeps the quality level's own")]
    public RenderPipelineAsset renderPipeline;
    [Tooltip("The shader variants the edition shows, warmed during the splash and as the game switches to it (ShaderWarmup); recorded by the unity-playtest skill's record_shaders.sh")]
    public ShaderVariantCollection shaderVariants;

    [BoxGroup("Entities"), Min(-1), Tooltip("Seconds of blend into an attack; negative keeps EntityAnimator's (the original cut straight in: 0)")]
    public float attackBlendIn = -1;
    [BoxGroup("Entities"), Tooltip("The attacks play their clip through the phases of their AttackTiming (anticipation, held poses, fast swing); otherwise at a constant speed, as the original's")]
    public bool attackTiming = true;
    [BoxGroup("Entities"), Tooltip("An attack's sound waits its ability's soundDelay; otherwise it plays as the attack starts, as the original's")]
    public bool attackSoundDelay = true;
    [BoxGroup("Entities"), Tooltip("An entity cries out when a hit hurts it and when it dies (EntityData.hurtSound, deathSound); the original's were silent")]
    public bool entityVoices = true;
    [BoxGroup("Entities"), Tooltip("A humanoid's attacks blend their legs with the stance's as their ability sets (AbilityData.legs); otherwise they play the whole body, as the original's")]
    public bool attackLegs = true;
    [BoxGroup("Entities"), Min(0), Tooltip("Dissolve units per second of a weapon appearing for an attack (the blade grows over about 5.5 units); 0 keeps Dissolving's (the original's 3: whole after about 2 s)")]
    public float weaponAppearSpeed;
    [BoxGroup("Entities"), Min(0), Tooltip("Dissolve units per second of a weapon taken away for the other, which appears once it is gone: the player never holds both but for an artifact wielding both; 0 shows them together, as the original's")]
    public float weaponSwapSpeed;
    [BoxGroup("Entities"), Min(-1), Tooltip("Seconds of blend into a hit; negative keeps EntityAnimator's (the original's 0.25)")]
    public float hitBlendIn = -1;
    [BoxGroup("Entities"), Tooltip("Pushes, pulls and dashes glide without walking; otherwise they are a walk, as the original's")]
    public bool slideMoves = true;
    [BoxGroup("Entities"), Min(0), Tooltip("Degrees per second an entity turns to face where it walks or dashes (900: a quarter turn in 0.1 s); 0 faces it at once, as the original")]
    public float turnSpeed = 900;
    [BoxGroup("Entities"), Min(0), SuffixLabel("m"), Tooltip("Meters over which a walk speeds up from its start and slows down to its end; 0 walks at a constant speed, as the original")]
    public float moveRamp = 0.6f;
    [BoxGroup("Entities"), Tooltip("An enemy out of reach of its target turns towards it at the end of its turn; otherwise it keeps facing where its last step led, as the original's")]
    public bool faceTargetAfterMove = true;
    [BoxGroup("Entities"), Tooltip("While an artifact is aimed, the player turns towards the tile aimed at; otherwise it turns only as it casts, as the original")]
    public bool aimFacing = true;
    [BoxGroup("Entities"), Min(0), Tooltip("Seconds an attacker takes to turn towards its target as its attack starts, without delaying it; 0 snaps it at once, as the original")]
    public float attackPivot = 0.15f;
    [BoxGroup("Entities"), Tooltip("A room's enemies spawn facing the deploy tiles, where the player comes in; otherwise they keep their prefab's rotation, as the original's")]
    public bool spawnFacing = true;
    [BoxGroup("Entities"), Tooltip("On a combat's deploy tiles the player faces the middle of the enemies; otherwise it faces west, as the original")]
    public bool deployFacing = true;
    [BoxGroup("Entities"), Tooltip("Entering a room without enemies, the player shows on the exit's tile and walks one step in as the room is revealed; otherwise it is placed beside the exit at once, as the original")]
    public bool entryStep = true;
    [BoxGroup("Entities"), Tooltip("Each entity starts its idle at a random point of the clip, so that those spawned together don't breathe in step; otherwise all start together, as the original's")]
    public bool idleOffset = true;
    [BoxGroup("Entities"), Min(0.05f), Tooltip("Multiplies the walk clip's speed (the Anniversary's walk plays faster than the original's)")]
    public float walkClipSpeed = 1;
    [BoxGroup("Entities"), Tooltip("The enemies' walk and run clips play at their EntityData's stride speeds, matching their moves; otherwise at the prefab's, as the original")]
    public bool calibratedStrides = true;
    [BoxGroup("Entities"), Tooltip("A hit flashes the entity white and pushes its model back")]
    public bool hitReactions = true;
    [BoxGroup("Entities"), Tooltip("A dead entity plays its death and shrinks into the ground before it is removed; otherwise it goes at once")]
    public bool deathAnimation = true;
    [BoxGroup("Entities"), Tooltip("The boss makes its entrance before the first turn of its combat: the camera turns to it, its name shows and it plays a gesture; the original had none")]
    public bool bossIntro = true;
    [BoxGroup("Entities"), Tooltip("The boss's ultimate shows its countdown as soon as its second phase begins, a turn more to see it come; otherwise from the end of its next turn, as the original")]
    public bool earlyBossCountdown = true;
    [BoxGroup("Entities"), Tooltip("During the last turn before the boss's ultimate, the tiles close enough for it to miss are marked as a refuge (Tile.IsRefuge)")]
    public bool ultimateRefuge = true;
    [BoxGroup("Entities"), Tooltip("An entity whose hit reactions share one clip (the wolves, the bears, the Golem) reacts with its weight: a scratch is a start, a heavy blow the whole flinch; otherwise always the whole clip, as the original")]
    public bool weightedHits = true;
    [BoxGroup("Entities"), Tooltip("An attack plays one of its clips at random (AbilityData.animationVariants); otherwise always its first, as the original")]
    public bool variedAttacks = true;
    [BoxGroup("Entities"), Tooltip("The hit sparks start at the entity's own height (EntityData.hitHeight), a Great one higher than the prefab it shares; otherwise at the prefab's (EntityFeedback.hitVFXHeight), as the original")]
    public bool sizedHitHeight = true;
    [BoxGroup("Entities"), Min(0), SuffixLabel("s"), Tooltip("Real seconds between the player's death and the results: a slow motion, the camera closing in on the body and the colors fading, the body staying; 0 shows the results at once, as the original")]
    public float defeatBeat = 2.2f;
    [BoxGroup("Entities"), Tooltip("A dying entity plays one of its deaths at random (EntityData.deathVariants); otherwise always its own, as the original")]
    public bool variedDeaths = true;
    [BoxGroup("Entities"), Tooltip("A hit plays the reaction of the side the blow comes from (EntityData.directionalHits); otherwise always the same, as the original")]
    public bool directionalHits = true;
    [BoxGroup("Entities"), Tooltip("The property of the player's outfit materials holding its glow color")]
    public string outfitColorProperty = "_GlowColor";
    [BoxGroup("Entities"), Min(0), Tooltip("Multiplies the neons' color, the outfit's and the weapons' (the original's 3.5); 0 keeps the outfit's as is and the weapons' PlayerGlow intensity")]
    public float neonIntensity;
    [BoxGroup("Entities"), Tooltip("The neons' color at rest, before the intensity; a zero alpha takes the outfit material's")]
    public Color neonRestColor = Color.clear;
    [BoxGroup("Entities"), Tooltip("The outfit's glow follows the energy and the turns, and flashes on a cast")]
    public bool outfitGlowLevel = true;
    [BoxGroup("Entities"), Tooltip("The weapon's glow rises through an attack's anticipation, peaks on its strike and fades after it")]
    public bool weaponCharge = true;
    [BoxGroup("Entities"), Tooltip("Casting tints the outfit and the weapons in the artifact's color; otherwise they keep their own and only flash")]
    public bool castTint;
    [BoxGroup("Entities"), Tooltip("The outfit's color goes on instances of its materials, as the original's ChangeColor did, instead of a property block (the original's glow shader renders a block's HDR color much brighter)")]
    public bool outfitColorOnMaterials;

    [BoxGroup("Camera"), Range(0, 0.2f), Tooltip("Share of the screen's height the board is framed higher, so that its south edge clears the HUD's bottom row; 0 keeps the original's framing")]
    public float cameraLift;
    [BoxGroup("Camera"), Range(0, 0.2f), Tooltip("Share of the view the camera holds closer while a room's wipe covers the screen, easing back to rest as it reveals the room: an arrival; 0 for a cut, as the original's")]
    public float arrivalZoom = 0.05f;
    [BoxGroup("Camera"), Min(0.01f), Tooltip("Seconds the camera takes back to rest after a room's wipe starts revealing it")]
    public float arrivalDuration = 0.6f;
    [BoxGroup("Camera"), Tooltip("Damage an entity deals itself (HitBuff, ExplosiveSacrifice) reads as a cost: a light shake, no hit stop, blood, hit spark, flinch nor muffled music, its number in the pale health color; otherwise a hit like any other, as the original")]
    public bool lightSelfDamage = true;
    [BoxGroup("Camera"), Tooltip("The hits and kills shake the camera and jolt it along the hit (scaled by the screen shake setting)")]
    public bool impactShake = true;
    [BoxGroup("Camera"), Tooltip("The hits and kills freeze the time an instant")]
    public bool hitStop = true;
    [BoxGroup("Camera"), Tooltip("The last kill of a fight slows the time down (unless the ReduceImpact setting is on)")]
    public bool finisherSlowMotion = true;
    [BoxGroup("Camera"), Tooltip("The last kill of a fight zooms in on it (unless the ReduceImpact setting is on)")]
    public bool finisherZoom = true;
    [BoxGroup("Camera"), Tooltip("The last kill of a fight plays the Finisher sound")]
    public bool finisherSound = true;
    [BoxGroup("Camera"), Tooltip("A hit taking the player's health plays the original's short sideways shake")]
    public bool playerHitShake;
    [BoxGroup("Camera"), Tooltip("A scene load (menu, game) plays the wipe; otherwise it is a cut, as the original's. The room changes' look is USS (--wipe-plain)")]
    public bool sceneWipe = true;
    [BoxGroup("Camera"), Min(0), Tooltip("Seconds of the victory's beat once a combat ends, before its reward appears and the player moves again; the original's reward was there at once")]
    public float victoryBeat = 1.2f;
    [BoxGroup("Camera"), Min(0), Tooltip("Seconds between an enemy's turn and the next enemy's, so that each reads apart; the original's followed at once")]
    public float enemyTurnGap = 0.18f;
    [BoxGroup("Camera"), Tooltip("A combat's reward grows out of its tile; otherwise it is there at once, as the original's")]
    public bool rewardPopIn = true;

    [BoxGroup("Map"), Tooltip("The plants made of several meshes bend as one in the wind (WindAnchor); the Classic's materials have no wind, and the anchor's property block would only keep the plants out of the SRP Batcher")]
    public bool plantWind = true;

    [BoxGroup("Audio"), Tooltip("Each place has its ambience loop (AmbienceDirector), with a water layer in the rooms with pools; otherwise the original's single ambience plays everywhere")]
    public bool placeAmbience = true;
    [BoxGroup("Audio"), Tooltip("The torches, lanterns and crystals play their own loop where they stand (SoundEmitter); the original's scenery was silent")]
    public bool placedSounds = true;

    [BoxGroup("Board"), Tooltip("Hovering a reachable tile lights the whole path to it, not only the tile")]
    public bool pathPreview = true;
    [BoxGroup("Board"), Tooltip("Hovering an enemy marks the tiles it can hit this turn")]
    public bool threatTiles = true;
    [BoxGroup("Board"), Tooltip("Holding ShowThreats (Alt) in combat shows the tiles every enemy can hit this turn; otherwise nothing, as the original")]
    public bool allThreats = true;
    [BoxGroup("Board"), Tooltip("The damage the selected artifact would deal, over each target")]
    public bool damagePreview = true;
    [BoxGroup("Board"), Tooltip("While aiming a push or a dash, the tile each moved entity would stop on shows in the deploy color; otherwise nothing, as the original")]
    public bool movePreview = true;
    [BoxGroup("Board"), Tooltip("While aiming, the tiles in range that an obstacle hides show in grey; otherwise they are not shown, as the original")]
    public bool outOfSightTiles = true;
    [BoxGroup("Board"), Tooltip("While aiming, the armor and health the cast would give the player show over it; otherwise nothing, as the original")]
    public bool gainPreview = true;
    [BoxGroup("Board"), Min(0), Tooltip("Real seconds an enemy's attack shows the tiles it hits in red at least, as it starts and until its strike; 0 for none, as the original")]
    public float attackTelegraph = 0.3f;
    [BoxGroup("Board"), Tooltip("The pointer picks a tile through an entity's model; otherwise the tiles only, as the original")]
    public bool modelPicking = true;
    [BoxGroup("Board"), Tooltip("Hovering an entity of the timeline points the board at it: its tile, and a click casts on it")]
    public bool timelinePointsBoard = true;
    [BoxGroup("Board"), Tooltip("Hovering an entity's model shows its info even when the pointer picks the tiles only (modelPicking off), as the original's")]
    public bool infoOnModelHover;

    [BoxGroup("Input"), Tooltip("Casts clicked during another one are paid and queued; otherwise the input waits for the cast to end")]
    public bool castQueue = true;
    [BoxGroup("Input"), Tooltip("A refused action blinks the tile, shakes the skill or the energy and plays the refusal sound")]
    public bool refusalFeedback = true;
    [BoxGroup("Input"), Tooltip("Ending the turn with a castable artifact, leaving the run from the pause or the results, resetting an options page and closing a chest not emptied ask for a second click")]
    public bool confirmations = true;
    [BoxGroup("Input"), Tooltip("The end turn key presses the action button; a gamepad's button always does")]
    public bool endTurnKey = true;

    [BoxGroup("HUD"), Tooltip("Hovering an inventory artifact shows its info; otherwise a press does, as the original")]
    public bool hoverArtifactInfo = true;
    [BoxGroup("HUD"), Tooltip("Opening the inventory shows the first artifact's details; otherwise they stay empty until a piece is pressed, as the original's")]
    public bool prefillArtifactInfo = true;
    [BoxGroup("HUD"), Tooltip("A grabbed inventory piece keeps the point pressed under the pointer; otherwise its origin cell jumps to the pointer, as the original's")]
    public bool grabWhereClicked = true;
    [BoxGroup("HUD"), Min(0), Tooltip("Points the pointer moves on an inventory piece before it is dragged (the original's EventSystem: 10)")]
    public float inventoryDragThreshold = 6;
    [BoxGroup("HUD"), Tooltip("The HUD's, results' and skills' buttons play the button sounds, and the sliders tick")]
    public bool extraUISounds = true;
    [BoxGroup("HUD"), Tooltip("A relic bursts in its rarity's color as it opens, then its pieces come into the chest one by one, the rarest last, each in a flash of its rarity; otherwise the chest opens at once, full, as the original's")]
    public bool chestReveal = true;
    [BoxGroup("HUD"), Tooltip("A turned inventory piece swings to its new orientation")]
    public bool pieceTurnAnimation = true;
    [BoxGroup("Inventory"), Tooltip("A piece dropped on a single other one takes its place, the other one coming in hand; otherwise the drop is refused")]
    public bool pieceSwap = true;
    [BoxGroup("HUD"), Tooltip("The right mouse button turns the piece in hand as it is pressed; otherwise as it is released, as the original's (R turns it at once in both)")]
    public bool rotateOnRightPress = true;
    [BoxGroup("HUD"), Tooltip("Only a press on an artifact of the inventory clicks; otherwise every left press with the inventory open, as the original's")]
    public bool clickOnArtifactsOnly = true;
    [BoxGroup("HUD"), Tooltip("The texts take the original's case: the elements with caps--original in capitals (the results' buttons), those with caps--new not (the credits' title); otherwise the reverse")]
    public bool originalCase;
    [BoxGroup("HUD"), Tooltip("The end turn button beats once the energy is spent")]
    public bool endTurnBeat = true;
    [BoxGroup("HUD"), Tooltip("Hints shown once ever to a first-time player: the first deploy, turn, spent energy and chest (HintCard); the original had none")]
    public bool hints = true;
    [BoxGroup("HUD"), Tooltip("A card names an enemy met or an artifact held for the first time, new in the journal (DiscoveryToast); the original had no journal")]
    public bool discoveryToasts = true;
    [BoxGroup("Audio"), Tooltip("The combat music's pulse and bass ease as a fight's enemies fall and come back whole at low health (MusicDirector, CombatIntensity); otherwise the full mix, as the original's")]
    public bool combatMusicLayers = true;
    [BoxGroup("Audio"), Tooltip("A lost run drops the combat music for the exploration music under the results; otherwise the combat music plays on, as the original's")]
    public bool calmMusicOnDefeat = true;
    [BoxGroup("Audio"), Tooltip("A stinger marks a won combat and a jingle the run's end, victory or defeat, before the calm music (MusicDirector); the original had none")]
    public bool musicStingers = true;
    [BoxGroup("Audio"), Tooltip("The pause muffles the music and the ambience (TimeAudio, the Pause game parameter); the original's played on whole behind it")]
    public bool pauseMuffle = true;
    [BoxGroup("HUD"), Tooltip("Tooltips on the stats, the status effects and the timeline with the armor, movement and statuses; the skills' with their range and cooldown")]
    public bool detailedTooltips = true;
    [BoxGroup("HUD"), Tooltip("The skills' tooltip shows the damage the player deals now, its attack's statuses counted, in the buff or debuff color when it differs; otherwise the artifact's base damage, as the original's")]
    public bool liveDamageTooltip = true;
    [BoxGroup("HUD"), Min(0), Tooltip("Milliseconds between the pointer entering a skill and its tooltip showing (the original's 500)")]
    public int skillTooltipDelay = 400;
    [BoxGroup("HUD"), Min(0), Tooltip("Milliseconds between the pointer entering a timeline entity and its tooltip showing (the original's at once)")]
    public int timelineTooltipDelay = 400;
    [BoxGroup("HUD"), Tooltip("The hovered enemy's info writes its name in capitals, as the original's")]
    public bool entityInfoCaps;
    [BoxGroup("HUD"), Min(0), Tooltip("The enemy info's center below the enemy's feet near the top of the screen, in screen heights")]
    public float entityInfoBelow = 0.07f;
    [BoxGroup("HUD"), Tooltip("The enemy info above an enemy takes the enemy's own height (EntityData.classicInfoOffset) and the original's small shift right; otherwise one height for all")]
    public bool entityInfoOriginalAbove;
    [BoxGroup("HUD"), Tooltip("A hit enemy shows its info until the hover changes away from it or it dies, as the original's")]
    public bool infoOnHit;
    [BoxGroup("HUD"), Tooltip("The minimap slides to keep the current room at its center; otherwise the rooms keep the original's fixed 30 point grid")]
    public bool minimapCentered = true;
    [BoxGroup("HUD"), Tooltip("The character sheet writes the health out of the maximum with the armor apart and the scores with their thousands grouped; otherwise the original's \"PV : 100 (0) /100\" and six digit score")]
    public bool readableStats = true;
    [BoxGroup("HUD"), Tooltip("Popups for the armor taking a hit, heals, armor, status effects and the score, the hits adding up and growing with the damage; otherwise one plain number per hit, before the armor")]
    public bool detailedPopups = true;
    [BoxGroup("HUD"), Range(0, 1.01f), Tooltip("A damage rolled at least this high in its range (0 its lowest, 1 its highest) shows its number in gold with a jolt; over 1 for never, as the original")]
    public float highRollPopup = 0.8f;
    [BoxGroup("HUD"), Min(0), Tooltip("Seconds the results' score takes to count up from 0, ticking, before the best score shows; 0 for the score at once, as the original's")]
    public float scoreCount = 1.2f;
}
