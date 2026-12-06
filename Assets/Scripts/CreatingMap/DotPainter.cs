using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Рисует точку в центре пустой клетки. Не создаёт ICellFill, не трогает Cell.
/// Повторный клик — убрать точку.
/// </summary>
public class DotPainter : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private GridGenerator gridGenerator;

    [Header("Вид")]
    [SerializeField] private Sprite dotSprite;
    [SerializeField] private Color dotColor = Color.black;
    [SerializeField] private float dotSize = 12f;

    [Header("Режим")]
    [SerializeField] private bool startActive = false;

    [Header("Автоочистка")]
    [Tooltip("Как часто проверять, не появилось ли в клетке с точкой наполнение. 0 = каждый кадр.")]
    [SerializeField] private float autoCleanInterval = 0.1f;

    public bool IsActive { get; private set; }

    private readonly Dictionary<Cell, GameObject> _dots = new();
    private static Sprite _fallbackCircle;

    // Буфер для безопасного удаления во время итерации.
    private readonly List<Cell> _toRemove = new();
    private float _cleanTimer;

    private void Awake()
    {
        if (gridGenerator == null) gridGenerator = FindFirstObjectByType<GridGenerator>();
    }

    private void Start()
    {
        if (gridGenerator.Cells == null) gridGenerator.Generate();
        IsActive = startActive;
    }

    public void SetActive(bool v) => IsActive = v;
    public void ToggleActive() => IsActive = !IsActive;

    private void Update()
    {
        // Автоочистка работает всегда, даже если инструмент выключен:
        // точки не должны висеть на клетках, куда положили наполнение.
        TickAutoClean();

        if (!IsActive) return;
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

        var cell = RaycastCellUI(mouse.position.ReadValue());
        if (cell != null) ToggleDot(cell);
    }

    private void TickAutoClean()
    {
        if (_dots.Count == 0) return;

        if (autoCleanInterval > 0f)
        {
            _cleanTimer += Time.unscaledDeltaTime;
            if (_cleanTimer < autoCleanInterval) return;
            _cleanTimer = 0f;
        }

        _toRemove.Clear();
        foreach (var kv in _dots)
        {
            var cell = kv.Key;
            if (cell == null || kv.Value == null)
            {
                _toRemove.Add(cell);
                continue;
            }
            // В клетке появилось что-то логическое — точка больше не нужна.
            if (cell.Fills.Count > 0)
                _toRemove.Add(cell);
        }

        foreach (var cell in _toRemove)
        {
            if (_dots.TryGetValue(cell, out var go) && go != null)
                Destroy(go);
            _dots.Remove(cell);
        }
    }

    private void ToggleDot(Cell cell)
    {
        if (_dots.TryGetValue(cell, out var old) && old != null)
        {
            Destroy(old);
            _dots.Remove(cell);
            return;
        }

        if (cell.Fills.Count > 0) return;

        _dots[cell] = CreateDotVisual(cell);
    }

 
private GameObject CreateDotVisual(Cell cell)
    {
        var root = CellOverlay.GetRoot(cell);

        var go = new GameObject("Dot", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(root, false);

        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.color = dotColor;
        img.sprite = dotSprite != null ? dotSprite : GetFallbackCircle();
        img.preserveAspect = true;

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(dotSize, dotSize);
        rt.anchoredPosition = Vector2.zero;
        return go;
    }

    private static Sprite GetFallbackCircle()
    {
        if (_fallbackCircle != null) return _fallbackCircle;

        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var center = new Vector2(size / 2f - 0.5f, size / 2f - 0.5f);
        float radius = size / 2f - 1f;

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                float a = Mathf.Clamp01(radius - d + 0.5f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply();
        _fallbackCircle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return _fallbackCircle;
    }

    private static Cell RaycastCellUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return null;
        var ped = new PointerEventData(EventSystem.current) { position = screenPos };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(ped, results);
        foreach (var r in results)
        {
            if (r.gameObject == null) continue;
            var cell = r.gameObject.GetComponentInParent<Cell>();
            if (cell != null) return cell;
        }
        return null;
    }
}