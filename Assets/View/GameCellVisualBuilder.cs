using System;
using System.Collections.Generic;

/// <summary>
/// Визуал клетки для сцены игрового процесса.
/// Отличия от CellVisualBuilder:
///  - номера порталов/ключей не рисуются;
///  - направление реки не рисуется;
///  - выход/резинка/болото скрыты по правилам осведомлённости;
///  - резинка может быть показана эфемерно (revealRubberOnExit);
///  - и/у рисуются в левом нижнем углу (LabelCorner).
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

            // Номер в игровой сцене не передаём — только метку и/у.
            result.Add(new CellLayer(f.Fill, f.Sprite, LayerMode.Full,
                0,
                CellVisualCommon.LabelOf(f.Fill)));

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

        // Предметы в углах — только верхние углы (максимум 2).
        var corners = CellVisualCommon.ItemCornerCycle;

        if (hasBlocker)
        {
            // Все предметы — в верхних углах, начиная с верхнего правого.
            for (int i = 0; i < items.Count; i++)
                result.Add(new CellLayer(items[i].Fill, items[i].Sprite,
                    corners[i % corners.Length],
                    0,
                    CellVisualCommon.LabelOf(items[i].Fill)));
        }
        else
        {
            // Первый предмет — на всю клетку, остальные (макс. 2) — в верхних углах.
            result.Add(new CellLayer(items[0].Fill, items[0].Sprite, LayerMode.Full,
                0,
                CellVisualCommon.LabelOf(items[0].Fill)));

            for (int i = 1; i < items.Count; i++)
                result.Add(new CellLayer(items[i].Fill, items[i].Sprite,
                    corners[(i - 1) % corners.Length],
                    0,
                    CellVisualCommon.LabelOf(items[i].Fill)));
        }

        return result;
    }
}