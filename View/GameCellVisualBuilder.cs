using System;
using System.Collections.Generic;

/// <summary>
/// Визуал клетки для сцены игрового процесса.
/// Отличия от CellVisualBuilder:
///  - номера порталов/ключей не рисуются;
///  - направление реки не рисуется;
///  - выход/резинка/болото скрыты по правилам осведомлённости;
///  - резинка может быть показана эфемерно (revealRubberOnExit).
/// </summary>
public static class GameCellVisualBuilder
{
    public static List<CellLayer> Build(
        IReadOnlyList<FillWithSprite> fills,
        GameContext ctx,
        bool revealRubberOnExit)
    {
        var result = new List<CellLayer>(4);
        if (fills == null || fills.Count == 0) return result;

        var byType = CellVisualCommon.BuildByType(fills);

        // Болото-режим: из клетки видно только болото.
        if (ctx.SwampPhase != SwampPhase.None)
        {
            if (byType.TryGetValue(typeof(Swamp), out var sw))
                result.Add(new CellLayer(sw.Fill, sw.Sprite, LayerMode.Full, 0, null));
            return result;
        }

        bool hasBlocker = false;

        foreach (var t in CellVisualCommon.FullAlwaysOrder)
        {
            if (!byType.TryGetValue(t, out var f)) continue;

            bool visible;
            if (t == typeof(RubberRoom))
                visible = revealRubberOnExit;
            else
                visible = CellVisibility.IsVisibleToPlayer(f.Fill, ctx);

            if (!visible) continue;

            result.Add(new CellLayer(f.Fill, f.Sprite, LayerMode.Full, 0, null));

            if (CellVisualCommon.IsBlocker(t))
                hasBlocker = true;
        }

        var items = new List<FillWithSprite>(3);
        foreach (var t in CellVisualCommon.ItemOrder)
        {
            if (!byType.TryGetValue(t, out var f)) continue;
            if (!CellVisibility.IsVisibleToPlayer(f.Fill, ctx)) continue;
            items.Add(f);
        }
        if (items.Count == 0) return result;

        if (hasBlocker)
        {
            for (int i = 0; i < items.Count; i++)
                result.Add(new CellLayer(items[i].Fill, items[i].Sprite,
                    CellVisualCommon.CornerCycle[i % CellVisualCommon.CornerCycle.Length], 0, null));
        }
        else
        {
            result.Add(new CellLayer(items[0].Fill, items[0].Sprite, LayerMode.Full, 0, null));
            for (int i = 1; i < items.Count; i++)
                result.Add(new CellLayer(items[i].Fill, items[i].Sprite,
                    CellVisualCommon.CornerCycle[i % CellVisualCommon.CornerCycle.Length], 0, null));
        }

        return result;
    }
}