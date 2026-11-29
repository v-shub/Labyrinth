using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Внешний сервис оверлеев над клетками. НЕ трогает Cell.
/// Создаёт дочерний объект "ToolsRoot" внутри transform клетки,
/// поверх layersRoot (SetAsLastSibling).
/// </summary>
public static class CellOverlay
{
    private const string RootName = "ToolsRoot";
    private static readonly Dictionary<Cell, RectTransform> _roots = new();

    public static RectTransform GetRoot(Cell cell)
    {
        if (cell == null) return null;
        if (_roots.TryGetValue(cell, out var rt) && rt != null) return rt;

        // Ищем уже существующий (на случай пересоздания сцены).
        var existing = cell.transform.Find(RootName) as RectTransform;
        if (existing != null)
        {
            _roots[cell] = existing;
            return existing;
        }

        var go = new GameObject(RootName, typeof(RectTransform));
        go.transform.SetParent(cell.transform, false);

        rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.SetAsLastSibling();

        var cg = go.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable = false;

        _roots[cell] = rt;
        return rt;
    }

    /// <summary>Снести все оверлеи клетки (например, при полной очистке карты).</summary>
    public static void Clear(Cell cell)
    {
        if (cell == null) return;
        var existing = cell.transform.Find(RootName);
        if (existing != null) Object.Destroy(existing.gameObject);
        _roots.Remove(cell);
    }

    public static void ClearAll(IEnumerable<Cell> cells)
    {
        foreach (var c in cells) Clear(c);
    }
}