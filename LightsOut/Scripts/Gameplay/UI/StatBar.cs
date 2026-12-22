using System;
using Gum.DataTypes;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using RenderingLibrary.Graphics;

namespace LightsOut.Scripts.Gameplay.UI;

// A label on top ("HP: 150 / 150") and a bar below it.
// Used for both the HP bar and the XP bar.
public class StatBar : StackPanel
{
    private readonly string _prefix;
    private readonly float _lerpSpeed;
    private readonly TextRuntime _label;
    private readonly ColoredRectangleRuntime _track;   // dark background of the bar
    private readonly ColoredRectangleRuntime _fill;    // colored part that grows/shrinks

    private float _displayedRatio;   // what the player sees (0 to 1)
    private float _targetRatio;      // where the bar is heading (0 to 1)

    public StatBar(string prefix, Color fillColor, HorizontalAlignment labelAlignment,
        float height = 18f, float maxValue = 100f, float initialValue = 50f, float lerpSpeed = 8f)
    {
        _prefix = prefix;
        _lerpSpeed = lerpSpeed;

        Orientation = Orientation.Vertical;
        Spacing = 6f;

        // same width as the parent, as tall as its children
        Visual.WidthUnits = DimensionUnitType.RelativeToParent;
        Visual.Width = 0f;
        Visual.HeightUnits = DimensionUnitType.RelativeToChildren;
        Visual.Height = 0f;

        _label = new TextRuntime();
        _label.WidthUnits = DimensionUnitType.RelativeToParent;
        _label.Width = 0f;
        _label.HeightUnits = DimensionUnitType.Absolute;
        _label.Height = 24f;
        _label.HorizontalAlignment = labelAlignment;
        _label.VerticalAlignment = VerticalAlignment.Bottom;
        _label.Color = Color.White;
        _label.FontSize = 18;

        _track = new ColoredRectangleRuntime();
        _track.WidthUnits = DimensionUnitType.RelativeToParent;
        _track.Width = 0f;
        _track.HeightUnits = DimensionUnitType.Absolute;
        _track.Height = height;
        _track.Color = new Color(0, 0, 0, 0.5f);

        // the fill is a child of the track: its Width is a percent (0-100) of the track
        _fill = new ColoredRectangleRuntime();
        _fill.WidthUnits = DimensionUnitType.PercentageOfParent;
        _fill.HeightUnits = DimensionUnitType.RelativeToParent;
        _fill.Width = 0f;
        _fill.Height = 0f;
        _fill.Color = fillColor;

        _track.AddChild(_fill);
        Visual.AddChild(_label);
        Visual.AddChild(_track);

        SetValue(initialValue, maxValue, true);
    }

    // Call this when the stat changes. instant = true skips the smooth animation.
    public void SetValue(float current, float max, bool instant = false)
    {
        float safeMax = Math.Max(0f, max);
        float clamped = MathHelper.Clamp(current, 0f, safeMax);

        if (safeMax > 0f) _targetRatio = clamped / safeMax;
        else _targetRatio = 0f;

        if (instant)
        {
            _displayedRatio = _targetRatio;
            _fill.Width = _displayedRatio * 100f;
        }

        _label.Text = _prefix + ": " + (int)Math.Round(clamped) + " / " + (int)Math.Round(safeMax);
    }

    // Call every frame so the bar slides smoothly toward the target.
    public void Update(float deltaSeconds)
    {
        if (_displayedRatio == _targetRatio || deltaSeconds <= 0f)
            return;

        if (MathF.Abs(_targetRatio - _displayedRatio) <= 0.001f)
        {
            _displayedRatio = _targetRatio;
        }
        else
        {
            float step = 1f - MathF.Exp(-_lerpSpeed * deltaSeconds);
            _displayedRatio = MathHelper.Lerp(_displayedRatio, _targetRatio, step);
        }

        _fill.Width = _displayedRatio * 100f;
    }
}