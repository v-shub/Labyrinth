using System.Collections.Generic;

public static class CellVisualBuilder
{
    public static List<CellLayer> Build(IReadOnlyList<FillWithSprite> fills)
    {
        var result = new List<CellLayer>(4);
        if (fills == null || fills.Count == 0) return result;

        var byType = CellVisualCommon.BuildByType(fills);

        // --- Группа 1: всегда full, фиксированный порядок снизу вверх ---
        bool hasBlocker = false;
        foreach (var t in CellVisualCommon.FullAlwaysOrder)
        {
            if (byType.TryGetValue(t, out var f))
            {
                result.Add(new CellLayer(f.Fill, f.Sprite, LayerMode.Full,
                    CellVisualCommon.NumberOf(f.Fill), CellVisualCommon.LabelOf(f.Fill)));
                if (CellVisualCommon.IsBlocker(t)) hasBlocker = true;
            }
        }

        // --- Группа 2: Exit / Sword / Key ---
        var items = new List<FillWithSprite>(3);
        foreach (var t in CellVisualCommon.ItemOrder)
            if (byType.TryGetValue(t, out var f))
                items.Add(f);

        if (items.Count == 0) return result;

        if (hasBlocker)
        {
            for (int i = 0; i < items.Count; i++)
                result.Add(new CellLayer(items[i].Fill, items[i].Sprite,
                    CellVisualCommon.CornerCycle[i % CellVisualCommon.CornerCycle.Length],
                    CellVisualCommon.NumberOf(items[i].Fill), CellVisualCommon.LabelOf(items[i].Fill)));
        }
        else
        {
            result.Add(new CellLayer(items[0].Fill, items[0].Sprite, LayerMode.Full,
                CellVisualCommon.NumberOf(items[0].Fill), CellVisualCommon.LabelOf(items[0].Fill)));
            for (int i = 1; i < items.Count; i++)
                result.Add(new CellLayer(items[i].Fill, items[i].Sprite,
                    CellVisualCommon.CornerCycle[i % CellVisualCommon.CornerCycle.Length],
                    CellVisualCommon.NumberOf(items[i].Fill), CellVisualCommon.LabelOf(items[i].Fill)));
        }

        return result;
    }
}