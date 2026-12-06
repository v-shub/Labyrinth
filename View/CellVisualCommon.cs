using System;
using System.Collections.Generic;
using UnityEngine;

public readonly struct FillWithSprite
{
    public readonly ICellFill Fill;
    public readonly Sprite Sprite;

    public FillWithSprite(ICellFill fill, Sprite sprite)
    {
        Fill = fill;
        Sprite = sprite;
    }
}

public enum LayerMode
{
    Full,
    CornerTopRight,
    CornerTopLeft,
    CornerBottomRight,
    CornerBottomLeft
}

public readonly struct CellLayer
{
    public readonly ICellFill Fill;
    public readonly Sprite Sprite;
    public readonly LayerMode Mode;
    public readonly int Number;
    public readonly string Label;

    public CellLayer(ICellFill fill, Sprite sprite, LayerMode mode, int number = 0, string label = null)
    {
        Fill = fill; Sprite = sprite; Mode = mode; Number = number; Label = label;
    }
}

public static class CellVisualCommon
{
    public static readonly Type[] FullAlwaysOrder =
    {
        typeof(Swamp),
        typeof(River),
        typeof(RubberRoom),
        typeof(Portal),
        typeof(Dragon)
    };

    public static readonly Type[] ItemOrder =
    {
        typeof(Exit),
        typeof(Sword),
        typeof(Key)
    };

    // Возвращён: используется старым CellVisualBuilder (редактор/отладка).
    // Порядок: верхний правый, верхний левый, нижний правый, нижний левый.
    public static readonly LayerMode[] CornerCycle =
    {
        LayerMode.CornerTopRight,
        LayerMode.CornerTopLeft,
        LayerMode.CornerBottomRight,
        LayerMode.CornerBottomLeft
    };

    // Только два верхних угла — для GameCellVisualBuilder, чтобы не занимать
    // зарезервированные нижние углы (номер — правый нижний, метка и/у — левый нижний).
    public static readonly LayerMode[] ItemCornerCycle =
    {
        LayerMode.CornerTopRight,
        LayerMode.CornerTopLeft
    };

    public const LayerMode LabelCorner = LayerMode.CornerBottomLeft;
    public const LayerMode NumberCorner = LayerMode.CornerBottomRight;

    public static int NumberOf(ICellFill fill) => fill switch
    {
        Portal p => p.Num,
        Key k => k.PlayerNum,
        _ => 0
    };

    public static string LabelOf(ICellFill fill) => fill switch
    {
        River r => r.End switch
        {
            RiverEnd.Source => "и",
            RiverEnd.Mouth => "у",
            _ => null
        },
        _ => null
    };

    public static bool IsBlocker(Type t)
        => t == typeof(RubberRoom) || t == typeof(Portal) || t == typeof(Dragon);

    public static Dictionary<Type, FillWithSprite> BuildByType(IReadOnlyList<FillWithSprite> fills)
    {
        var byType = new Dictionary<Type, FillWithSprite>(fills?.Count ?? 0);
        if (fills == null) return byType;

        for (int i = 0; i < fills.Count; i++)
        {
            var f = fills[i];
            if (f.Fill?.FillType == null) continue;
            if (!byType.ContainsKey(f.Fill.FillType)) byType[f.Fill.FillType] = f;
        }
        return byType;
    }
}