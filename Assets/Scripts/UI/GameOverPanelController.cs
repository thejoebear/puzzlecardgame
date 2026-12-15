using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Lose panel UX: actionable guidance + near-miss copy + button wiring.
/// No VFX — juice settle-in lives on GameOverPanelJuice.
/// </summary>
public class GameOverPanelController : MonoBehaviour
{
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI subText;
    private TextMeshProUGUI restartLabel;
    private TextMeshProUGUI menuLabel;
    private Button restartButton;
    private Button menuButton;
    private SolitaireManager boundManager;
    private bool buttonsWired;
    private Coroutine restartGateRoutine;

    private const float RestartGateSeconds = 0.45f;
    private const float TitleMinWidth = 640f;
    private const float TitleMinHeight = 70f;
    private const float SubtextMinWidth = 560f;
    private const float SubtextMinHeight = 90f;
    private const float RestartCtaPreferredWidth = 200f;
    private const float MapCtaPreferredWidth = 140f;
    private const float RestartCtaFlexibleWidth = 1.15f;
    private const float MapCtaFlexibleWidth = 1f;
    private const int NearMissRemainingCards = 8;
    private const int AbilityAffordCoinThreshold = 5;
    private const float TitleFontSizeMin = 26f;
    private const float TitleFontSizeMax = 48f;
    private const float SubtextFontSizeMin = 16f;
    private const float SubtextFontSizeMax = 28f;
    private const float CtaFontSizeMin = 14f;
    private const float CtaFontSizeMax = 28f;
    private const int SubtextMaxVisibleLines = 5;
    private const float CtaRowMinSpacing = 24f;
    private const float CtaMinWidthFactor = 0.75f;
    private const float TitleCharacterSpacing = 4f;
    private const float SubtextLineSpacing = 6f;
    private const float NearMissRestartWidthBump = 28f;
    private static readonly Color CtaPrimaryColor = new Color(1f, 0.92f, 0.78f, 1f);
    private static readonly Color CtaSecondaryColor = new Color(0.75f, 0.8f, 0.9f, 0.9f);
    private static readonly Color CtaNearMissColor = new Color(1f, 0.88f, 0.55f, 1f);
    private static readonly Color TitleDefaultColor = Color.white;

    void Awake()
    {
        CacheTexts();
    }

    void OnDisable()
    {
        if (restartGateRoutine != null)
        {
            StopCoroutine(restartGateRoutine);
            restartGateRoutine = null;
        }
        if (restartButton != null)
            restartButton.interactable = true;
        if (restartLabel != null)
        {
            Color c = restartLabel.color;
            c.a = 1f;
            restartLabel.color = c;
        }
    }

    private void CacheTexts()
    {
        Transform title = FindDeep("TitleText");
        if (title != null)
        {
            titleText = title.GetComponent<TextMeshProUGUI>();
            RectTransform titleRt = title as RectTransform;
            if (titleRt != null)
                titleRt.sizeDelta = new Vector2(Mathf.Max(titleRt.sizeDelta.x, TitleMinWidth), Mathf.Max(titleRt.sizeDelta.y, TitleMinHeight));
            if (titleText != null)
            {
                titleText.enableAutoSizing = true;
                titleText.fontSizeMin = TitleFontSizeMin;
                titleText.fontSizeMax = TitleFontSizeMax;
                titleText.overflowMode = TextOverflowModes.Ellipsis;
                titleText.raycastTarget = false;
                titleText.alignment = TextAlignmentOptions.Center;
                titleText.characterSpacing = TitleCharacterSpacing;
                titleText.enableWordWrapping = false;
            }
        }

        Transform sub = FindDeep("Subtext");
        if (sub != null)
        {
            subText = sub.GetComponent<TextMeshProUGUI>();
            RectTransform rt = sub as RectTransform;
            if (rt != null)
                rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, SubtextMinWidth), Mathf.Max(rt.sizeDelta.y, SubtextMinHeight));
            if (subText != null)
            {
                subText.enableAutoSizing = true;
                subText.fontSizeMin = SubtextFontSizeMin;
                subText.fontSizeMax = SubtextFontSizeMax;
                subText.alignment = TextAlignmentOptions.Center;
                subText.enableWordWrapping = true;
                subText.overflowMode = TextOverflowModes.Ellipsis;
                subText.maxVisibleLines = SubtextMaxVisibleLines;
                subText.raycastTarget = false;
                subText.lineSpacing = SubtextLineSpacing;
            }
        }

        Transform restart = FindDeep("RestartButton", "ButtonContainer/RestartButton");
        if (restart != null)
        {
            restartLabel = restart.GetComponentInChildren<TextMeshProUGUI>(true);
            PrepareCtaLabel(restartLabel);
            restartButton = restart.GetComponent<Button>();
        }

        Transform menu = FindDeep("MenuButton", "ButtonContainer/MenuButton");
        if (menu != null)
        {
            menuLabel = menu.GetComponentInChildren<TextMeshProUGUI>(true);
            PrepareCtaLabel(menuLabel);
            menuButton = menu.GetComponent<Button>();
        }
    }

    private static void PrepareCtaLabel(TextMeshProUGUI label)
    {
        if (label == null) return;
        label.enableAutoSizing = true;
        label.fontSizeMin = CtaFontSizeMin;
        label.fontSizeMax = Mathf.Max(label.fontSizeMax, CtaFontSizeMax);
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
    }

    private Transform FindDeep(params string[] paths)
    {
        foreach (string path in paths)
        {
            if (string.IsNullOrEmpty(path)) continue;
            Transform t = transform.Find(path);
            if (t != null) return t;
        }
        if (paths.Length == 0) return null;
        string leaf = paths[0];
        int slash = leaf.LastIndexOf('/');
        if (slash >= 0) leaf = leaf.Substring(slash + 1);
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == leaf) return t;
        }
        return null;
    }

    public void ShowGuidance(SolitaireManager manager)
    {
        if (titleText == null || subText == null) CacheTexts();
        if (manager != null && manager.victoryPanel != null)
            manager.victoryPanel.SetActive(false);
        if (manager != null && manager.winParticles != null)
            manager.winParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        boundManager = manager;
        WireButtons();

        bool canUndo = manager != null && manager.solitaireHistory != null && manager.solitaireHistory.CanUndo;
        int coins = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetCoins() : 0;
        bool canAbility = coins >= AbilityAffordCoinThreshold;
        int remaining = RemainingCards(manager);
        bool nearMiss = remaining > 0 && remaining <= NearMissRemainingCards;

        if (titleText != null)
        {
            titleText.text = CelebrationCopy.LoseTitle(nearMiss);
            titleText.color = nearMiss ? CtaNearMissColor : TitleDefaultColor;
        }

        if (subText != null)
        {
            int moves = manager != null ? manager.moveCount : 0;
            string starNudge = "";
            if (manager?.activeLevel != null)
                starNudge = CelebrationCopy.LoseStarNudge(moves, manager.activeLevel.threeStarMoves, manager.activeLevel.twoStarMoves);
            subText.text = CelebrationCopy.LoseSubtext(canUndo, canAbility, remaining, nearMiss, moves, starNudge);
        }

        if (restartLabel != null)
            restartLabel.text = CelebrationCopy.LoseRestartLabel(nearMiss);

        if (menuLabel != null)
            menuLabel.text = CelebrationCopy.MapLabel;

        // Restart reads as primary recovery; MAP is secondary egress
        if (restartLabel != null)
            restartLabel.color = nearMiss ? CtaNearMissColor : CtaPrimaryColor;
        if (menuLabel != null) menuLabel.color = CtaSecondaryColor;

        Transform rowParent = restartButton != null ? restartButton.transform.parent
            : (menuButton != null ? menuButton.transform.parent : null);
        HorizontalLayoutGroup row = rowParent != null ? rowParent.GetComponent<HorizontalLayoutGroup>() : null;
        if (row != null)
        {
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.childControlWidth = true;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = Mathf.Max(row.spacing, CtaRowMinSpacing);
        }

        if (restartButton != null)
        {
            restartButton.transform.SetAsLastSibling();
            LayoutElement le = restartButton.GetComponent<LayoutElement>();
            if (le == null) le = restartButton.gameObject.AddComponent<LayoutElement>();
            float restartWidth = RestartCtaPreferredWidth + (nearMiss ? NearMissRestartWidthBump : 0f);
            le.preferredWidth = Mathf.Max(le.preferredWidth, restartWidth);
            le.minWidth = Mathf.Max(le.minWidth, RestartCtaPreferredWidth * CtaMinWidthFactor);
            le.flexibleWidth = RestartCtaFlexibleWidth;
        }

        if (menuButton != null)
        {
            LayoutElement le = menuButton.GetComponent<LayoutElement>();
            if (le == null) le = menuButton.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = Mathf.Max(le.preferredWidth, MapCtaPreferredWidth);
            le.minWidth = Mathf.Max(le.minWidth, MapCtaPreferredWidth * CtaMinWidthFactor);
            le.flexibleWidth = MapCtaFlexibleWidth;
        }

        // Brief beat so SO CLOSE / guidance can be read before tapping Restart
        if (restartButton != null)
        {
            if (restartGateRoutine != null) StopCoroutine(restartGateRoutine);
            restartGateRoutine = StartCoroutine(EnableRestartAfterBeat(restartButton, RestartGateSeconds));
        }
    }

    private IEnumerator EnableRestartAfterBeat(Button btn, float delay)
    {
        btn.interactable = false;
        // MAP stays available during the brief Restart gate for egress
        if (menuButton != null) menuButton.interactable = true;
        Color labelColor = restartLabel != null ? restartLabel.color : Color.white;
        if (restartLabel != null)
        {
            Color dim = labelColor;
            dim.a = CelebrationCopy.GateDimAlpha;
            restartLabel.color = dim;
        }

        yield return new WaitForSeconds(delay);

        if (btn != null) btn.interactable = true;
        if (restartLabel != null) restartLabel.color = labelColor;
        restartGateRoutine = null;
    }

    private void WireButtons()
    {
        if (buttonsWired) return;
        buttonsWired = true;

        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(OnRestartClicked);
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (menuButton != null)
        {
            menuButton.onClick.RemoveListener(OnMapClicked);
            menuButton.onClick.AddListener(OnMapClicked);
        }
    }

    private void OnRestartClicked()
    {
        if (boundManager != null)
            boundManager.RestartRound();
    }

    private void OnMapClicked()
    {
        if (boundManager != null)
            boundManager.ReturnToMap();
        else
            VictoryPanelController.OpenSagaMap(null);
    }

    private static int RemainingCards(SolitaireManager manager)
    {
        if (manager == null || manager.totalCardsInCurrentGame <= 0) return 0;
        return Mathf.Max(0, manager.totalCardsInCurrentGame - manager.completedCardsCount);
    }

    public static void AttachAndShow(GameObject panel, SolitaireManager manager)
    {
        if (panel == null) return;
        GameOverPanelController ctrl = panel.GetComponent<GameOverPanelController>();
        if (ctrl == null) ctrl = panel.AddComponent<GameOverPanelController>();
        ctrl.ShowGuidance(manager);
        panel.SetActive(true);
    }
}
