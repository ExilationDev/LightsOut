using System;
using Gum.DataTypes;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using RenderingLibrary.Graphics;

namespace LightsOut.Scripts.Gameplay.UI;

public class StatBar : StackPanel
{
    private readonly string _prefix;
    private readonly TextRuntime _label;
    private readonly ColoredRectangleRuntime _track;
    private readonly ColoredRectangleRuntime _fill;

    public StatBar(
        string prefix,
        Color fillColor,
        HorizontalAlignment labelAlignment,
        float height = 18f,
        float maxValue = 100f,
        float initialValue = 50f)
    {
        _prefix = prefix;

        Orientation = Orientation.Vertical;
        Spacing = 6f;

        Visual.WidthUnits = DimensionUnitType.RelativeToParent;
        Visual.Width = 0f;

        Visual.HeightUnits = DimensionUnitType.RelativeToChildren;
        Visual.Height = 0f;

        _label = new TextRuntime
        {
            WidthUnits = DimensionUnitType.RelativeToParent,
            HeightUnits = DimensionUnitType.RelativeToChildren,
            Width = 0f,
            Height = 0f,
            HorizontalAlignment = labelAlignment,
            VerticalAlignment = VerticalAlignment.Bottom,
            Color = Color.White,
            FontSize = 18
        };

        _track = new ColoredRectangleRuntime
        {
            WidthUnits = DimensionUnitType.RelativeToParent,
            HeightUnits = DimensionUnitType.Absolute,
            Width = 0f,
            Height = height,
            Color = new Color(0, 0, 0, 0.5f)
        };

        _fill = new ColoredRectangleRuntime
        {
            WidthUnits = DimensionUnitType.PercentageOfParent,
            HeightUnits = DimensionUnitType.RelativeToParent,
            Width = 0f,
            Height = 0f,
            X = 0f,
            Y = 0f,
            Color = fillColor
        };

        _track.AddChild(_fill);
        Visual.AddChild(_label);
        Visual.AddChild(_track);

        SetValue(initialValue, maxValue);
    }

    public void SetValue(float current, float max)
    {
        float safeMax = Math.Max(0f, max);
        float clamped = MathHelper.Clamp(current, 0f, safeMax);
        float ratio = safeMax > 0f ? clamped / safeMax : 0f;

        _fill.Width = ratio * 100f;
        _label.Text = $"{_prefix}: {(int)Math.Round(clamped)} / {(int)Math.Round(safeMax)}";
    }
}
