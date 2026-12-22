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
    private readonly float _lerpSpeed;
    private readonly TextRuntime _label;
    private readonly ColoredRectangleRuntime _track;
    private readonly ColoredRectangleRuntime _fill;

    private float _displayedRatio;
    private float _targetRatio;
    private int _lastDisplayedInt = -1;
    private int _lastMaxInt = -1;

    public StatBar(
        string prefix,
        Color fillColor,
        HorizontalAlignment labelAlignment,
        float height = 18f,
        float maxValue = 100f,
        float initialValue = 50f,
        float lerpSpeed = 8f)
    {
        _prefix = prefix;
        _lerpSpeed = lerpSpeed;

        Orientation = Orientation.Vertical;
        Spacing = 6f;

        Visual.WidthUnits = DimensionUnitType.RelativeToParent;
        Visual.Width = 0f;
        Visual.HeightUnits = DimensionUnitType.RelativeToChildren;
        Visual.Height = 0f;

        _label = new TextRuntime
        {
            WidthUnits = DimensionUnitType.RelativeToParent,
            HeightUnits = DimensionUnitType.Absolute,
            Width = 0f,
            Height = 24f,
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

        SetValue(initialValue, maxValue, instant: true);
    }

    public void SetValue(float current, float max, bool instant = false)
    {
        float safeMax = Math.Max(0f, max);
        float clamped = MathHelper.Clamp(current, 0f, safeMax);
        float ratio = safeMax > 0f ? clamped / safeMax : 0f;

        _targetRatio = ratio;

        if (instant)
        {
            _displayedRatio = ratio;
            _fill.Width = _displayedRatio * 100f;
        }

        int displayedInt = (int)Math.Round(clamped);
        int maxInt = (int)Math.Round(safeMax);
        if (displayedInt != _lastDisplayedInt || maxInt != _lastMaxInt)
        {
            _lastDisplayedInt = displayedInt;
            _lastMaxInt = maxInt;
            _label.Text = $"{_prefix}: {displayedInt} / {maxInt}";
        }
    }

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
            float t = 1f - MathF.Exp(-_lerpSpeed * deltaSeconds);
            _displayedRatio = MathHelper.Lerp(_displayedRatio, _targetRatio, t);
        }

        _fill.Width = _displayedRatio * 100f;
    }
}
