using UnityEngine;
using TMPro;

/// <summary>
/// Fills Credits panel with ship-accurate credits + support contact.
/// </summary>
public class CreditsPanelBinder : MonoBehaviour
{
    public const string SupportUrl = "https://github.com/thejoebear/puzzlecardgame/issues";
    public const string SupportHandle = "github.com/thejoebear/puzzlecardgame/issues";

    private static readonly string CreditsBody =
        "Celestial Solitaire\n\n" +
        "Designed & built by Joseph Abraham\n" +
        "Solo systems, content, Unity & UI\n\n" +
        $"Version {Application.version}\n" +
        "Landscape iOS · progress saved on this device\n" +
        "No ads · No tracking · No real-money purchases\n\n" +
        "Support / feedback:\n" +
        SupportHandle + "\n\n" +
        "YouTube: youtube.com/@thebearjoe5304";

    void OnEnable()
    {
        Apply();
    }

    public void Apply()
    {
        TextMeshProUGUI content = FindCreditsContent();
        if (content == null) return;

        content.text = CreditsBody;
        content.enableWordWrapping = true;
        content.alignment = TextAlignmentOptions.Center;
        content.fontSize = 26f;

        RectTransform rt = content.rectTransform;
        if (rt != null)
            rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 820f), Mathf.Max(rt.sizeDelta.y, 320f));
    }

    private TextMeshProUGUI FindCreditsContent()
    {
        Transform t = transform.Find("CreditsContent");
        if (t == null)
        {
            // Prefab nesting: Frame/CreditsContent etc.
            foreach (var tmp in GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp != null && tmp.gameObject.name == "CreditsContent")
                    return tmp;
            }
            return null;
        }
        return t.GetComponent<TextMeshProUGUI>();
    }

    public static void AttachTo(GameObject creditsPanel)
    {
        if (creditsPanel == null) return;
        CreditsPanelBinder binder = creditsPanel.GetComponent<CreditsPanelBinder>();
        if (binder == null) binder = creditsPanel.AddComponent<CreditsPanelBinder>();
        binder.Apply();
    }
}
