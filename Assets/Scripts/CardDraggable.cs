using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class CardDraggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    private Transform originalParent;
    private Canvas canvas;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private CardMotion motion;
    private SolitaireManager cachedManager;

    private bool isDragging = false;
    private Vector2 lastMousePos;
    private float velocityX;
    private List<Transform> stackChildren = new List<Transform>();
    private List<Vector3> childrenOriginalLocalPos = new List<Vector3>();
    private bool _hadValidTargets;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        motion = GetComponent<CardMotion>();
        if (motion == null) motion = gameObject.AddComponent<CardMotion>();
    }

    private Vector3 originalLocalPos;
    private Vector3 originalScale;
    private GameObject shadowObj;

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (motion.IsMoving) return;

        CardDisplay myDisplay = GetComponent<CardDisplay>();
        if (myDisplay == null || !myDisplay.IsFaceUp) return;

        // ... Identify stack logic remains ...
        stackChildren.Clear();
        childrenOriginalLocalPos.Clear();
        originalParent = transform.parent;
        
        List<CardData> sequenceData = new List<CardData>();
        sequenceData.Add(myDisplay.cardData);

        // Only allow stack dragging if parent is a Tableau
        Pile sourcePile = originalParent.GetComponent<Pile>();
        if (sourcePile != null && sourcePile.type == PileType.Tableau)
        {
            int myIndex = transform.GetSiblingIndex();
            for (int i = myIndex + 1; i < originalParent.childCount; i++)
            {
                Transform child = originalParent.GetChild(i);
                CardDisplay childDisplay = child.GetComponent<CardDisplay>();
                if (childDisplay != null)
                {
                    if (!childDisplay.IsFaceUp) return;
                    stackChildren.Add(child);
                    childrenOriginalLocalPos.Add(child.localPosition);
                    sequenceData.Add(childDisplay.cardData);
                }
            }

            if (!SolitaireRules.IsValidSequence(sequenceData))
            {
                stackChildren.Clear();
                childrenOriginalLocalPos.Clear();
                motion?.Shake();
                return;
            }
        }
        else if (transform.GetSiblingIndex() < originalParent.childCount - 1)
        {
            // Mid-waste / buried cards aren't grabable — stay quiet (avoid shake spam)
            return;
        }

        isDragging = true;
        originalLocalPos = transform.localPosition;
        originalScale = transform.localScale;
        
        transform.SetParent(canvas.transform, true);
        
        // Lift Effect — more present in landscape so the grab reads above crowded chrome
        float lift = Screen.width > Screen.height ? 2.88f : 2.82f;
        transform.localScale = originalScale * lift;

        // Shadow Effect
        if (shadowObj == null)
        {
            shadowObj = new GameObject("DragShadow", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            shadowObj.transform.SetParent(transform, false);
            shadowObj.transform.SetAsFirstSibling();
            
            RectTransform sRT = shadowObj.GetComponent<RectTransform>();
            sRT.anchorMin = Vector2.zero;
            sRT.anchorMax = Vector2.one;
            sRT.sizeDelta = Vector2.zero;
            bool landscape = Screen.width > Screen.height;
            sRT.anchoredPosition = landscape ? new Vector2(18, -15) : new Vector2(12, -12);

            UnityEngine.UI.Image sImg = shadowObj.GetComponent<UnityEngine.UI.Image>();
            sImg.color = new Color(0, 0, 0, landscape ? 0.7f : 0.58f);
            sImg.raycastTarget = false;
            
            // Try to match the card sprite if possible, else solid color is fine
            UnityEngine.UI.Image myImg = GetComponent<UnityEngine.UI.Image>();
            if (myImg != null) sImg.sprite = myImg.sprite;
        }
        shadowObj.SetActive(true);
        
        // Parent stack to this card for movement
        foreach (var child in stackChildren)
        {
            child.SetParent(transform, true);
        }

        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 1f; // Stay fully readable while lifted — don't ghost the ranks
        lastMousePos = eventData.position;
        velocityX = 0;

        // Highlight valid targets
        SolitaireManager manager = Object.FindAnyObjectByType<SolitaireManager>();
        _hadValidTargets = false;
        if (manager != null)
        {
            manager.HighlightValidMoves(myDisplay.cardData);
            _hadValidTargets = manager.HasActiveHighlights();
        // Highlight valid targets (include dragged stack size for column capacity)
        SolitaireManager manager = GetManager();
            manager.HighlightValidMoves(myDisplay.cardData, 1 + stackChildren.Count);
        }

        // One clear lift beat — StackLift for multi-card, DragLift for single.
        if (stackChildren.Count >= 1)
            FeelFeedback.Ensure()?.StackLift(transform.position, stackChildren.Count + 1);
        else
            FeelFeedback.Ensure()?.DragLift(transform.position);
    }

    private SolitaireManager GetManager()
    {
        if (cachedManager == null)
            cachedManager = Object.FindAnyObjectByType<SolitaireManager>();
        return cachedManager;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        
        Vector2 currentMousePos = eventData.position;
        Vector2 delta = currentMousePos - lastMousePos;
        rectTransform.anchoredPosition += delta / canvas.scaleFactor;
        
        // Smoothly update velocity for tilt
        velocityX = Mathf.Lerp(velocityX, delta.x / Time.deltaTime, Time.deltaTime * 10f);
        float tiltScale = Screen.width > Screen.height ? 0.02f : 0.016f;
        float tiltMax = Screen.width > Screen.height ? 56f : 48f;
        float tilt = -velocityX * tiltScale;
        transform.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(tilt, -tiltMax, tiltMax));

        // Premium Fanning: readable stagger + horizontal motion accent
        float fanStrength = Mathf.Abs(velocityX) * 0.0028f;
        float baseGap = 40f;
        SolitaireManager dragMgr = GetManager();
        if (dragMgr != null)
            baseGap = Mathf.Max(30f, dragMgr.baseCardSpacing * 0.88f);
        for (int i = 0; i < stackChildren.Count; i++)
        {
            Vector3 targetLocalPos = new Vector3(0, -(i + 1) * (baseGap + fanStrength), 0);
            stackChildren[i].localPosition = Vector3.Lerp(stackChildren[i].localPosition, targetLocalPos, Time.deltaTime * 16f);
        }

        lastMousePos = currentMousePos;
        if (delta.sqrMagnitude > 0.5f)
            FeelFeedback.Ensure()?.DragTrail(transform.position);
        DragTiltWhoosh.MaybePlay(Mathf.Abs(velocityX));

        // Soft spark when hovering near a highlighted valid target.
        var rayGo = eventData.pointerCurrentRaycast.gameObject;
        if (rayGo != null)
        {
            var pile = rayGo.GetComponentInParent<Pile>();
            if (pile != null && pile.highlightImage != null && pile.highlightImage.gameObject.activeSelf)
            {
                FeelFeedback.Ensure()?.DragNearTarget(pile.transform.position);
                ValidDropEnterTick.MaybePlay(pile);
            }
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        isDragging = false;
        
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1.0f;
        transform.localRotation = Quaternion.identity;
        transform.localScale = originalScale;
        if (shadowObj != null) shadowObj.SetActive(false);

        // Clear highlights
        ValidDropEnterTick.Clear();
SolitaireManager manager = Object.FindAnyObjectByType<SolitaireManager>();
        SolitaireManager manager = GetManager();
        if (manager != null) manager.ClearHighlights();

        GameObject dropTarget = eventData.pointerCurrentRaycast.gameObject;
        bool success = false;
        if (dropTarget != null)
        {
            if (manager != null && manager.TryMoveCard(gameObject, dropTarget, originalParent))
            {
                success = true;
            }
        }

        if (!success)
        {
            // Smooth return of the entire stack
            transform.SetParent(originalParent, true);
            motion.MoveTo(originalLocalPos, 0.11f, () => {
                transform.localPosition = originalLocalPos;
                // Re-parent stack back to the original pile
                for (int i = 0; i < stackChildren.Count; i++)
                {
                    stackChildren[i].SetParent(originalParent, true);
                    stackChildren[i].localPosition = childrenOriginalLocalPos[i];
                }
                stackChildren.Clear();
                
                // Shake at home to show rejection
                motion.Shake();
                motion.PopSnap(0.06f);
            });
            
            // One clear reject beat — NearMiss if almost-valid, else InvalidMove (combo break).
            // DragCancelThud is for cancel-without-invalid paths; don't stack here.
            if (_hadValidTargets)
                FeelFeedback.Ensure()?.NearMiss(transform.position);
            else
                FeelFeedback.Ensure()?.InvalidMove(transform.position);
        }
else
{
            // Success is handled by SolitaireManager which re-parents properly
            stackChildren.Clear();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!eventData.dragging && eventData.clickCount == 2)
        {
            FeelFeedback.Ensure()?.DoubleTapCue(transform.position);
            SolitaireManager manager = Object.FindAnyObjectByType<SolitaireManager>();
            if (manager != null)
            {
                manager.TryAutoMove(gameObject, transform.parent);
            }
        }
    }
}
