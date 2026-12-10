using Laconiq.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

/// <summary>
/// The game's tables and texts over com.laconiq.localization (<see cref="Loc"/>), which loads the tables before the first
/// scene, starts in the language saved under <c>Language</c> (then the computer's, then English:
/// <see cref="StartupLanguageSelector"/> first in the Localization Settings) and formats the numbers
/// </summary>
public static class Localization
{
    public const string ArtifactsTable = "Artifacts";
    public const string UITable = "UI";
    public const string EntitiesTable = "Entities";

    // The key the language was saved under before the package, already in the players' settings
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Configure()
    {
        Loc.LanguageKey = "Language";
        Loc.DefaultTable = UITable;
    }

    /// <summary>
    /// The code of the language chosen in the options, empty if the player never chose one
    /// </summary>
    public static string SavedLanguage => Loc.SavedLanguage;

    /// <summary>
    /// Switches the texts to <paramref name="locale"/> and keeps it for the next launches
    /// </summary>
    public static void SelectLanguage(Locale locale) => Loc.SelectLanguage(locale);

    /// <summary>
    /// Gets a text, formatted with the arguments if it is a smart string. Its damage and block tags are colored by the
    /// UI showing it (<see cref="RichText.Highlight"/>). A missing key reads as the key in a development build, as nothing
    /// in a release (<see cref="Loc.HideMissingInRelease"/>)
    /// </summary>
    public static string Get(string table, string key, object arguments = null) =>
        arguments == null ? Loc.From(table, key) : Loc.From(table, key, arguments);

    /// <summary>
    /// Gets a field (Title, Description, Effects, Range, Cooldown) of an artifact's texts
    /// </summary>
    public static string Artifact(string id, string field, object arguments = null) => Get(ArtifactsTable, id + "." + field, arguments);

    public static string UI(string id) => Get(UITable, id);

    /// <summary>
    /// A UI text formatted with an argument: a smart string reads it as {0} (a count agreeing through {0:plural:…|…})
    /// </summary>
    public static string UI(string id, object argument) => Get(UITable, id, argument);

    /// <summary>
    /// A score or a rank as the edition reads it: its thousands grouped (EditionProfile.readableStats), or bare as the original
    /// </summary>
    public static string Stat(int value) => Edition.Profile.readableStats ? Number(value) : value.ToString();

    /// <summary>
    /// Seconds as minutes and seconds: "4:07"
    /// </summary>
    public static string Clock(float seconds) => Loc.Clock(seconds);

    /// <summary>
    /// An integer with its thousands grouped as the selected language writes them: "12,500" in English, "12 500" in French
    /// (a plain space: the fonts may lack the narrow no-break one)
    /// </summary>
    public static string Number(int value) => Loc.Number(value);

    /// <summary>
    /// Gets an entity's name from its <c>EntityData</c> asset name
    /// </summary>
    public static string Entity(string id) => Get(EntitiesTable, id);

    /// <summary>
    /// An entity's title under its name in the boss banner ("Le gardien de la Faille", key {id}Title), null if it has none
    /// </summary>
    public static string EntityTitle(string id) => Loc.TryGet(EntitiesTable, id + "Title", out string title) ? title : null;
}
