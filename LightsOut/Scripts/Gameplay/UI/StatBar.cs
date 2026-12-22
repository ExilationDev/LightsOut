using Gum.DataTypes;
using Gum.Forms.Controls;
using Gum.GueDeriving;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Gameplay.UI;

// One bar with a text above it, like "HP: 80 / 100".
// Sizes are in game pixels. GameplayScreen zooms Gum to fit the window.
public class StatBar : StackPanel
{
    private const float BarWidth = 130f;
    private const float BarHeight = 4f;

    private readonly string _name;
    private readonly TextRuntime _label;
    private readonly ColoredRectangleRuntime _fill;
    private float _targetWidth;

    public StatBar(string name, Color color)
    {
        _name = name;
        Spacing = 2f;

        _label = new TextRuntime();
        _label.UseCustomFont = true;
        _label.CustomFontFile = MenuUI.FontPath;
        _label.FontScale = 0.5f;
        Visual.AddChild(_label);

        // dark background of the bar
        ColoredRectangleRuntime track = new ColoredRectangleRuntime();
        track.Width = BarWidth;
        track.Height = BarHeight;
        track.Color = new Color(0, 0, 0, 128);
        Visual.AddChild(track);

        // colored part, drawn on top of the background
        _fill = new ColoredRectangleRuntime();
        _fill.Width = 0f;
        _fill.Height = BarHeight;
        _fill.Color = color;
        track.AddChild(_fill);
    }

    public void SetValue(float current, float max)
    {
        current = MathHelper.Clamp(current, 0f, max);
        _targetWidth = max > 0f ? BarWidth * current / max : 0f;
        _label.Text = $"{_name}: {(int)current} / {(int)max}";
    }

    // moves the bar smoothly toward the new value
    public void Update()
    {
        _fill.Width = MathHelper.Lerp(_fill.Width, _targetWidth, 0.15f);
    }
}