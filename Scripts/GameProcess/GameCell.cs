using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Визуал текущей клетки игрока. Без drag&drop и без номеров, только метки и/у.
/// </summary>
public class GameCell : MonoBehaviour
{
    [SerializeField] private RectTransform layersRoot;
    [SerializeField] private FillPalette palette;

    [Header("Corner layout")]
    [SerializeField] private float cornerScale = 0.45f;
    [SerializeField] private float cornerPadding = 2f;

    [Header("River end label")]
    [SerializeField] private TMP_FontAsset labelFont;
    [SerializeField] private Color labelColor = new Color(0.95f, 0.15f, 0.15f);
    [SerializeField] private float labelScale = 0.55f;
    [SerializeField] private Vector2 labelPadding = new(4f, 4f);
    [SerializeField] private float labelOutlineWidth = 0.3f;
    [SerializeField] private Color labelOutlineColor = Color.black;

    public void Render(CellContainer cell, GameContext ctx, int row, int col, bool revealRubberOnExit)
    {
        ClearVisual();
        if (cell == null) return;

        // Логические fills + подобранные в этом ходу (для отрисовки «момента подбора»).
        var allFills = new List<ICellFill>(cell.Fills.Count + ctx.PickedUpThisTurn.Count);
        allFills.AddRange(cell.Fills);
        foreach (var (r, c, fill) in ctx.PickedUpThisTurn)
            if (r == row && c == col)
                allFills.Add(fill);

        var fills = new List<FillWithSprite>(allFills.Count);
        foreach (var f in allFills)
            fills.Add(new FillWithSprite(f, palette.ResolveSprite(f, ignoreRiverDirection: true)));

        var layers = GameCellVisualBuilder.Build(fills, ctx, revealRubberOnExit);

        foreach (var layer in layers)
            SpawnLayer(layer);
    }

    private void SpawnLayer(CellLayer layer)
    {
        var go = new GameObject($"Layer_{layer.Fill.FillType.Name}",
            typeof(RectTransform), typeof(Image));
        go.transform.SetParent(layersRoot, false);

        var img = go.GetComponent<Image>();
        img.sprite = layer.Sprite;
        img.raycastTarget = false;
        img.preserveAspect = true;

        var rt = go.GetComponent<RectTransform>();
        ApplyLayout(rt, layer.Mode);

        // В игровой сцене номер не рисуем — только метку и/у (левый нижний угол).
        if (!string.IsNullOrEmpty(layer.Label))
            BuildLabel(rt, layer.Label);
    }

    private void ApplyLayout(RectTransform rt, LayerMode mode)
    {
        switch (mode)
        {
            case LayerMode.Full:
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                break;
            case LayerMode.CornerTopRight: SetupCorner(rt, new Vector2(1, 1)); break;
            case LayerMode.CornerTopLeft: SetupCorner(rt, new Vector2(0, 1)); break;
            case LayerMode.CornerBottomRight: SetupCorner(rt, new Vector2(1, 0)); break;
            case LayerMode.CornerBottomLeft: SetupCorner(rt, new Vector2(0, 0)); break;
        }
    }

    private void SetupCorner(RectTransform rt, Vector2 anchor)
    {
        var size = layersRoot.rect.size * cornerScale;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.sizeDelta = size;
        var dir = new Vector2(anchor.x == 1 ? -1 : 1, anchor.y == 1 ? -1 : 1);
        rt.anchoredPosition = dir * cornerPadding;
    }

    private void BuildLabel(RectTransform parent, string label)
    {
        var go = new GameObject("RiverEndLabel", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0, 0);   // левый нижний
        rt.pivot = new Vector2(0, 0);
        rt.sizeDelta = new Vector2(parent.rect.width * 0.5f, parent.rect.width * 0.5f);
        rt.anchoredPosition = new Vector2(labelPadding.x, labelPadding.y);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.alignment = TextAlignmentOptions.BottomLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = labelColor;
        tmp.fontSize = parent.rect.width * labelScale;
        tmp.outlineWidth = labelOutlineWidth;
        tmp.outlineColor = labelOutlineColor;
        if (labelFont != null) tmp.font = labelFont;
    }

    private void ClearVisual()
    {
        for (int i = layersRoot.childCount - 1; i >= 0; i--)
        {
            var child = layersRoot.GetChild(i).gameObject;
            child.transform.SetParent(null, false);
            Destroy(child);
        }
    }
}