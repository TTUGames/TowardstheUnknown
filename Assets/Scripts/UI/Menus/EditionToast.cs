using Laconiq.UITK;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// A label at the top of the 16:9 area (edition-toast of Common.uss, the Classic's plain rectangle) that fades in, stays,
/// then fades out, in a document of its own above the others: the edition switched by its key, named once the wipe is
/// revealed (<see cref="Edition.SwitchTo"/>). It ignores the pointer
/// </summary>
public class EditionToast : MonoBehaviour
{
    // Above every other document of the panel, as the wipe it follows
    private const float SortingOrder = 1000;
    // How long it stays, then fades out (UssTime), set on it by Common.uss
    private static readonly CustomStyleProperty<string> showDurationProperty = new("--show-duration");
    private static readonly CustomStyleProperty<string> hideDurationProperty = new("--hide-duration");

    public static void Show(string text)
    {
        // Inactive until configured: the UIDocument joins its panel in OnEnable
        var go = new GameObject(nameof(EditionToast));
        go.SetActive(false);
        DontDestroyOnLoad(go);
        UIDocument document = go.AddComponent<UIDocument>();
        document.panelSettings = GameAssets.Instance.panelSettings;
        document.sortingOrder = SortingOrder;
        EditionToast toast = go.AddComponent<EditionToast>();
        go.SetActive(true);
        toast.StartCoroutine(toast.Announce(document.rootVisualElement, text));
    }

    private IEnumerator Announce(VisualElement root, string text)
    {
        root.pickingMode = PickingMode.Ignore;
        var area = new VisualElement { pickingMode = PickingMode.Ignore };
        area.AddToClassList("stretch");
        var toast = new SlantedLabel { text = text, pickingMode = PickingMode.Ignore, corners = Corners.TopLeft | Corners.BottomRight };
        toast.AddToClassList("edition-toast");
        toast.AddToClassList("panel");
        area.Add(toast);
        root.Add(area);
        MenuScreen.Setup(area, gameObject, GameAssets.Instance.uiSounds, originalSounds: false);
        // Once its style is resolved, so that its opacity transitions
        yield return null;
        toast.AddToClassList("edition-toast--shown");
        toast.customStyle.TryGetSeconds(showDurationProperty, out float show);
        yield return new WaitForSecondsRealtime(show);
        toast.RemoveFromClassList("edition-toast--shown");
        toast.customStyle.TryGetSeconds(hideDurationProperty, out float hide);
        yield return new WaitForSecondsRealtime(hide);
        Destroy(gameObject);
    }
}
