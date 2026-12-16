using System;
using Gum.Forms.Controls;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using MonoGameGum.GueDeriving;
using RenderingLibrary.Graphics;

namespace LightsOut.Scripts.Screens.File_menu;

// a button in the file menu
//   bar = flat button, centered text, white when selected
//   row = line of text, shows ">" when selected
public class MenuButton
{
    // retro pip sounds made in code
    // MakePips(duty, amplitude, notes): amplitude is how loud the pip is (32767 = max)
    private static readonly SoundEffect TickSound = MakePips(0.25f, 22000, (1319f, 0.035f));                // hover: one tiny pip, louder than the music
    private static readonly SoundEffect BlipSound = MakePips(0.5f, 7000, (659f, 0.05f), (988f, 0.09f));     // press: two notes going up

    private readonly bool _isBar;
    private readonly ContainerRuntime _root;
    private readonly ColoredRectangleRuntime _back;
    private readonly TextRuntime _label;
    private readonly TextRuntime _arrow; // rows only
    private readonly Rectangle _area;
    private readonly Action _onClick;
    private float _hover; // 0 = mouse away, 1 = mouse on it
    private bool _wasOver;

    public float Opacity = 1;
    public bool Over => _wasOver;

    public string Text { set => _label.Text = value; }
    public bool Visible { get => _root.Visible; set => _root.Visible = value; }

    public MenuButton(ContainerRuntime layer, Rectangle area, string text, bool isBar, Action onClick)
    {
        _isBar = isBar;
        _area = area;
        _onClick = onClick;

        _root = MenuUI.Box(area.X, area.Y, area.Width, area.Height);
        _back = MenuUI.AddRect(_root, 0, 0, area.Width, area.Height, Color.Black);

        if (isBar)
        {
            _label = MenuUI.AddText(_root, text, 0, -2);
            CenterTheLabel(area.Width);
        }
        else
        {
            _label = MenuUI.AddText(_root, text, 6, 0);
            _arrow = MenuUI.AddText(_root, ">", -3, 0);
        }

        _root.Click += (_, _) => Press();
        layer.Children.Add(_root);
    }

    private void CenterTheLabel(int width)
    {
        _label.WidthUnits = Gum.DataTypes.DimensionUnitType.Absolute;
        _label.Width = width;
        _label.HorizontalAlignment = HorizontalAlignment.Center;
    }

    // sounds, only play if SFX is on
    public static void PlayBlip() { if (GameSession.SfxEnabled) BlipSound?.Play(0.5f, 0, 0); }
    public static void PlayTick() { if (GameSession.SfxEnabled) TickSound?.Play(1f, 0, 0); }

    public void Press()
    {
        PlayBlip();
        _onClick();
    }

    // runs every frame, returns true if the mouse is on the button
    public bool Animate(float seconds, MenuUI ui, bool selected)
    {
        bool over = Visible && _area.Contains(ui.MousePoint);
        if (over && !_wasOver) PlayTick();
        _wasOver = over;
        _hover = MathHelper.Clamp(_hover + (over ? 10 : -10) * seconds, 0, 1);

        if (_isBar) StyleBar(over, selected, ui);
        else StyleRow(selected);

        ApplyOpacity();
        return over;
    }

    private void StyleBar(bool over, bool selected, MenuUI ui)
    {
        int grow = (int)MathF.Round(_hover * 3);  // gets wider on hover
        _back.X = -grow;
        _back.Y = over && ui.MouseDown ? 1 : 0;   // pushed down while clicking
        _back.Width = _area.Width + grow * 2;
        _back.Color = selected ? Color.White : Color.Lerp(MenuUI.Grey, new Color(90, 90, 90), _hover);
        _label.Y = _back.Y - 2;
        _label.Color = selected ? Color.Black : Color.White;
    }

    private void StyleRow(bool selected)
    {
        _arrow.Visible = selected;
        _back.Color = Color.Lerp(Color.Black, MenuUI.Grey, _hover);
    }

    // keep this last, setting a color resets alpha
    private void ApplyOpacity()
    {
        int alpha = (int)(255 * MathHelper.Clamp(Opacity, 0, 1));
        _back.Alpha = alpha;
        _label.Alpha = alpha;
        if (!_isBar) _arrow.Alpha = alpha;
    }

    // builds a short beep from notes: pulse wave + quick fade + a bit of smoothing
    private static SoundEffect MakePips(float duty, float amplitude, params (float Frequency, float Seconds)[] notes)
    {
        const int rate = 44100;
        int total = 0;
        foreach (var note in notes) total += (int)(rate * note.Seconds);

        byte[] data = new byte[total * 2];
        int position = 0;
        float phase = 0, soft = 0;

        foreach (var (frequency, seconds) in notes)
        {
            int count = (int)(rate * seconds);
            for (int i = 0; i < count; i++, position++)
            {
                float t = i / (float)rate;
                float envelope = MathF.Min(t / 0.002f, 1f) * MathF.Exp(-4f * i / count);

                phase = (phase + frequency / rate) % 1f;
                float wave = phase < duty ? 1f : -1f;
                soft += 0.35f * (wave - soft); // low-pass so it's less harsh

                short sample = (short)(soft * envelope * amplitude);
                BitConverter.GetBytes(sample).CopyTo(data, position * 2);
            }
        }

        try { return new SoundEffect(data, rate, AudioChannels.Mono); }
        catch (Exception) { return null; }
    }
}