using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Подсвечивает наружные границы клетки. Внутри ничего не меняет.
/// </summary>
public class BorderHighlighter : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private GridGenerator gridGenerator;

    [Header("Вид")]
    [SerializeField] private Color borderColor = new(1f, 0.6f, 0f, 0.9f);
    [SerializeField] private float borderThickness = 3f;
    [SerializeField] private Sprite borderSprite;

    [Header("Режим")]
    [SerializeField] private bool startActive = false;

    public bool IsActive { get; private set; }

    private readonly Dictionary<Cell, GameObject> _borders = new();
    private Sprite _white;

    private void Awake()
    {
        if (gridGenerator == null) gridGenerator = FindFirstObjectByType<GridGenerator>();
        _white = borderSprite != null ? borderSprite : CreateWhiteSprite();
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
        if (!IsActive) return;
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

        var cell = RaycastCellUI(mouse.position.ReadValue());
        if (cell != null) ToggleBorder(cell);
    }

    private void ToggleBorder(Cell cell)
    {
        if (_borders.TryGetValue(cell, out var old) && old != null)
        {
            Destroy(old);
            _borders.Remove(cell);
            return;
        }
        _borders[cell] = CreateBorderVisual(cell);
    }

    private GameObject CreateBorderVisual(Cell cell)
    {
        var root = CellOverlay.GetRoot(cell);
        var go = new GameObject("Border", typeof(RectTransform));
        go.transform.SetParent(root, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // 4 полосы
        Strip(rt, "Top", new Vector2(0, 1), new Vector2(1, 1),
              new Vector2(0, -borderThickness), new Vector2(0, 0));
        Strip(rt, "Bottom", new Vector2(0, 0), new Vector2(1, 0),
              new Vector2(0, 0), new Vector2(0, borderThickness));
        Strip(rt, "Left", new Vector2(0, 0), new Vector2(0, 1),
              new Vector2(0, 0), new Vector2(borderThickness, 0));
        Strip(rt, "Right", new Vector2(1, 0), new Vector2(1, 1),
              new Vector2(-borderThickness, 0), new Vector2(0, 0));

        return go;
    }

    private void Strip(RectTransform parent, string name,
        Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = oMin; rt.offsetMax = oMax;

        var img = go.GetComponent<Image>();
        img.sprite = _white;
        img.color = borderColor;
        img.raycastTarget = false;
    }

    private static Sprite CreateWhiteSprite()
    {
        var tex = Texture2D.whiteTexture;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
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