using System;
using Gum.DataTypes;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using RenderingLibrary.Graphics;

namespace LightsOut.Scripts.Gameplay.UI;

// One bar with a text above it, like "HP: 80 / 100".
// Made like the Gum chapters of the MonoGame tutorial: a StackPanel stacks the text on top of the bar.
// Sizes are in game pixels (the game view is 480x270). GameplayScreen zooms Gum to fit the window.
public class StatBar : StackPanel
{
    private const float BarWidth = 130f;
    private const float BarHeight = 4f;
    private const float TextSize = 0.5f;

    private readonly string _prefix;
    private readonly float _lerpSpeed; // how fast the bar moves to the new value
    private readonly TextRuntime _label;
    private readonly ColoredRectangleRuntime _fill;
    private float _targetWidth;

    // "height" is only here so older calls still work, the bar always uses BarHeight
    public StatBar(
        string prefix,
        Color fillColor,
        HorizontalAlignment labelAlignment = HorizontalAlignment.Left,
        float height = BarHeight,
        float maxValue = 100f,
        float initialValue = 50f,
        float lerpSpeed = 8f)
    {
        _prefix = prefix;
        _lerpSpeed = lerpSpeed;
        Spacing = 2f;

        // the text box is as wide as the bar and as tall as the text
        _label = new TextRuntime();
        _label.UseCustomFont = true;
        _label.CustomFontFile = MenuUI.FontPath;
        _label.FontScale = TextSize;
        _label.WidthUnits = DimensionUnitType.Absolute;
        _label.HeightUnits = DimensionUnitType.RelativeToChildren;
        _label.Width = BarWidth;
        _label.Height = 0f;
        _label.HorizontalAlignment = labelAlignment;
        Visual.AddChild(_label);

        // dark background of the bar, with a fixed size
        ColoredRectangleRuntime track = new ColoredRectangleRuntime();
        track.Width = BarWidth;
        track.Height = BarHeight;
        track.Color = new Color(0, 0, 0, 128);
        Visual.AddChild(track);

        // colored part, inside the background
        _fill = new ColoredRectangleRuntime();
        _fill.Width = 0f;
        _fill.Height = BarHeight;
        _fill.Color = fillColor;
        track.AddChild(_fill);

        SetValue(initialValue, maxValue, true);
    }

    public void SetValue(float current, float max, bool instant = false)
    {
        current = MathHelper.Clamp(current, 0f, max);

        _targetWidth = 0f;
        if (max > 0f) _targetWidth = BarWidth * current / max;
        if (instant) _fill.Width = _targetWidth; // jump, no sliding

        _label.Text = _prefix + ": " + (int)current + " / " + (int)max;
    }

    // call every frame
    public void Update(float deltaSeconds = 1f / 60f)
    {
        float amount = 1f - MathF.Exp(-_lerpSpeed * deltaSeconds);
        _fill.Width = MathHelper.Lerp(_fill.Width, _targetWidth, amount);
    }
}