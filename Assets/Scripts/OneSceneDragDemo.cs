using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public class OneSceneDragDemo : MonoBehaviour
{
    [Header("Resources paths (sin extensión)")]
    [SerializeField] private string backgroundPath = "Backgrounds/mario_fondo";
    [SerializeField] private string draggablePath  = "Backgrounds/Mb"; // puedes poner otra imagen

    [Header("Draggable size (px)")]
    [SerializeField] private Vector2 draggableSize = new Vector2(900, 520);

    [Header("Opcional: limitar dentro del Canvas")]
    [SerializeField] private bool clampToCanvas = true;

    private Canvas canvas;
    private RectTransform canvasRT;

    void Awake()
    {
        EnsureEventSystem();
        EnsureCanvas();

        CreateBackgroundCover(backgroundPath);
        CreateDraggableImage(draggablePath);
    }

    // ---------- Infra ----------
    void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;

        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM
        esGO.AddComponent<InputSystemUIInputModule>();
#else
        esGO.AddComponent<StandaloneInputModule>();
#endif
    }

    void EnsureCanvas()
    {
        canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            var canvasGO = new GameObject("Canvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();
        }
        else
        {
            if (canvas.GetComponent<GraphicRaycaster>() == null)
                canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        canvasRT = canvas.transform as RectTransform;
    }

    // ---------- Background ----------
    void CreateBackgroundCover(string resourcePath)
    {
        var bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGO.transform.SetParent(canvas.transform, false);

        var bgRT = bgGO.GetComponent<RectTransform>();
        bgRT.anchorMin = new Vector2(0.5f, 0.5f);
        bgRT.anchorMax = new Vector2(0.5f, 0.5f);
        bgRT.pivot = new Vector2(0.5f, 0.5f);

        var bg = bgGO.GetComponent<Image>();
        bg.raycastTarget = false;

        var sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite == null)
        {
            bg.color = new Color(0.1f, 0.15f, 0.25f, 1f);
            Debug.LogWarning($"No se encontró sprite en Resources/{resourcePath}");
            return;
        }

        bg.sprite = sprite;
        bg.type = Image.Type.Simple;

        bgGO.transform.SetAsFirstSibling();

        // cover
        Canvas.ForceUpdateCanvases();
        Vector2 targetSize = canvasRT.rect.size;

        float sw = sprite.rect.width;
        float sh = sprite.rect.height;
        float scale = Mathf.Max(targetSize.x / sw, targetSize.y / sh);

        bgRT.sizeDelta = new Vector2(sw * scale, sh * scale);
        bgRT.anchoredPosition = Vector2.zero;
    }

    // ---------- Draggable ----------
    void CreateDraggableImage(string resourcePath)
    {
        var dragGO = new GameObject("DraggableImage", typeof(RectTransform), typeof(Image));
        dragGO.transform.SetParent(canvas.transform, false);

        var rt = dragGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = draggableSize;
        rt.anchoredPosition = Vector2.zero;

        var img = dragGO.GetComponent<Image>();
        img.raycastTarget = true;

        var sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite != null) img.sprite = sprite;

        // agrega drag behavior
        var draggable = dragGO.AddComponent<UIDraggableOneScene>();
        draggable.Init(canvasRT, clampToCanvas);

        dragGO.transform.SetAsLastSibling();
    }
}

/// <summary>
/// Drag para UI Image. No requiere nada extra.
/// </summary>
public class UIDraggableOneScene : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
{
    private RectTransform rt;
    private RectTransform parentRT;
    private bool clamp;

    private Vector2 pointerOffsetLocal;

    public void Init(RectTransform parent, bool clampToParent)
    {
        parentRT = parent;
        clamp = clampToParent;
    }

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        if (parentRT == null) parentRT = rt.parent as RectTransform;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        rt.SetAsLastSibling();

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rt, eventData.position, eventData.pressEventCamera, out var localInSelf);

        pointerOffsetLocal = rt.pivot * rt.rect.size - localInSelf;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        rt.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (parentRT == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRT, eventData.position, eventData.pressEventCamera, out var localInParent);

        Vector2 target = localInParent + pointerOffsetLocal;

        if (clamp) target = ClampToParent(target);

        rt.anchoredPosition = target;
    }

    Vector2 ClampToParent(Vector2 anchoredPos)
    {
        Vector2 parentSize = parentRT.rect.size;
        Vector2 mySize = rt.rect.size;

        float minX = -parentSize.x * parentRT.pivot.x + mySize.x * rt.pivot.x;
        float maxX =  parentSize.x * (1f - parentRT.pivot.x) - mySize.x * (1f - rt.pivot.x);

        float minY = -parentSize.y * parentRT.pivot.y + mySize.y * rt.pivot.y;
        float maxY =  parentSize.y * (1f - parentRT.pivot.y) - mySize.y * (1f - rt.pivot.y);

        anchoredPos.x = Mathf.Clamp(anchoredPos.x, minX, maxX);
        anchoredPos.y = Mathf.Clamp(anchoredPos.y, minY, maxY);

        return anchoredPos;
    }
}
