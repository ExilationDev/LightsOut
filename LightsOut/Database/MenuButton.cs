using System;
using Gum.GueDeriving;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using RenderingLibrary.Graphics;

namespace LightsOut.Scripts.Screens.File_menu;

/// <summary>
/// A clickable button. Two kinds:
///   bar = centered text, turns white when selected, grows a little on hover.
///   row = text with a ">" in front when selected (used for "Seed : ..." style rows).
/// </summary>
public class MenuButton
{
    private const float HoverSpeed = 10f;  // how fast the hover animation plays
    private const int HoverGrow = 3;       // pixels a bar grows on each side when hovered
    private const int RowTextIndent = 6;
    private const int BarTextNudge = -2;

    private readonly ContainerRuntime _root;
    private readonly ColoredRectangleRuntime _background;
    private readonly TextRuntime _label;
    private readonly TextRuntime _arrow; // rows only
    private readonly Rectangle _area;
    private readonly Action _onClick;
    private float _hover; // 0 to 1, eases in and out

    /// <summary>0 = invisible, 1 = fully visible.</summary>
    public float Opacity { get; set; } = 1f;

    /// <summary>True when the mouse was over this button last frame.</summary>
    public bool Over { get; private set; }

    public string Text { set => _label.Text = value; }

    public bool Visible
    {
        get => _root.Visible;
        set => _root.Visible = value;
    }

    public MenuButton(ContainerRuntime layer, Rectangle area, string text, bool isBar, Action onClick)
    {
        _area = area;
        _onClick = onClick;

        _root = MenuUI.Box(area.X, area.Y, area.Width, area.Height);
        _background = MenuUI.AddRect(_root, 0, 0, area.Width, area.Height, Color.Black);
        _label = MenuUI.AddText(_root, text, isBar ? 0 : RowTextIndent, isBar ? BarTextNudge : 0);

        if (isBar)
        {
            // Center the text across the whole button.
            _label.WidthUnits = Gum.DataTypes.DimensionUnitType.Absolute;
            _label.Width = area.Width;
            _label.HorizontalAlignment = HorizontalAlignment.Center;
        }
        else
        {
            _arrow = MenuUI.AddText(_root, ">", -3, 0);
        }

        _root.Click += (_, _) => Press();
        layer.Children.Add(_root);
    }

    public static void PlayBlip() => MenuSounds.Blip?.Play(0.5f, 0f, 0f);

    public void Press()
    {
        PlayBlip();
        _onClick?.Invoke();
    }

    /// <summary>
    /// Runs the hover / press / fade animation. Call every frame.
    /// Returns true when the mouse is over the button.
    /// </summary>
    public bool Animate(float seconds, MenuUI ui, bool selected)
    {
        bool over = Visible && _area.Contains(ui.MousePoint);
        if (over && !Over) MenuSounds.Tick?.Play(0.25f, 0f, 0f); // tick once when newly hovered
        Over = over;
        _hover = MathHelper.Clamp(_hover + (over ? HoverSpeed : -HoverSpeed) * seconds, 0f, 1f);

        if (_arrow != null)
        {
            _arrow.Visible = selected;
            _background.Color = Color.Lerp(Color.Black, MenuUI.Grey, _hover);
        }
        else
        {
            int grow = (int)MathF.Round(_hover * HoverGrow);
            _background.X = -grow;
            _background.Y = over && ui.MouseDown ? 1 : 0; // sinks one pixel while pressed
            _background.Width = _area.Width + grow * 2;
            _background.Color = selected ? Color.White : Color.Lerp(MenuUI.Grey, new Color(90, 90, 90), _hover);
            _label.Y = _background.Y + BarTextNudge;
            _label.Color = selected ? Color.Black : Color.White;
        }

        // Alpha goes last: changing a Color resets its alpha.
        int alpha = (int)(255 * MathHelper.Clamp(Opacity, 0f, 1f));
        _background.Alpha = alpha;
        _label.Alpha = alpha;
        if (_arrow != null) _arrow.Alpha = alpha;

        return over;
    }
}

/// <summary>Tiny sounds made in code, so no sound files are needed.</summary>
internal static class MenuSounds
{
    private const int SampleRate = 44100;

    public static readonly SoundEffect Tick = Beep(900f, 0.03f);
    public static readonly SoundEffect Blip = Beep(520f, 0.07f);

    private static SoundEffect Beep(float frequency, float seconds)
    {
        int sampleCount = (int)(SampleRate * seconds);
        byte[] data = new byte[sampleCount * 2]; // 16-bit mono

        for (int i = 0; i < sampleCount; i++)
        {
            float fadeOut = 1f - i / (float)sampleCount;
            short sample = (short)(MathF.Sin(MathF.Tau * frequency * i / SampleRate) * fadeOut * 9000f);
            BitConverter.GetBytes(sample).CopyTo(data, i * 2);
        }

        try
        {
            return new SoundEffect(data, SampleRate, AudioChannels.Mono);
        }
        catch (Exception)
        {
            return null; // no audio device: the menu simply stays silent
        }
    }
}