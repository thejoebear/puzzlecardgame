using UnityEngine;
using TMPro;

/// <summary>
/// Runtime badge on the main-menu Journal / Atlas button: shows restored leaf counts
/// and a NEW hint when session restores are unread.
/// </summary>
public static class AtlasMenuBadge
{
    public static void Refresh(GameObject mainMenuPanel)
    {
        if (mainMenuPanel == null) return;

        Transform journal = FindDeepChild(mainMenuPanel.transform, "JournalButton");
        if (journal == null) return;

        TextMeshProUGUI label = journal.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label == null) return;

        int collected = 0;
        int total = 0;
        int unread = 0;

        if (CollectionManager.Instance != null)
        {
            CollectionManager.Instance.GetAtlasTotals(out collected, out total);
            unread = CollectionManager.Instance.GetUnreadNewCount();
        }

        if (total <= 0)
        {
            label.text = unread > 0 ? "ATLAS · NEW" : "ATLAS";
            return;
        }

        if (unread > 0)
            label.text = $"ATLAS · {collected}/{total}\n<size=75%>NEW +{unread}</size>";
        else if (collected >= total)
            label.text = $"ATLAS · {collected}/{total}\n<size=75%>COMPLETE</size>";
        else
            label.text = $"ATLAS · {collected}/{total}";

        label.richText = true;
        label.enableWordWrapping = true;
        if (label.fontSize > 20f) label.fontSize = 18f;
    }

    private static Transform FindDeepChild(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeepChild(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }
}
