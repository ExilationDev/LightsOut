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
// A custom-styled button built from Gum runtimes (the "customizing Gum UI" idea of the MonoGame tutorial):
// _root (ContainerRuntime) holds a ColoredRectangleRuntime for the background and a TextRuntime for the label.
// Gum sends the mouse click (_root.Click), the hover is checked with the mouse point so keyboard and mouse look the same.
public class MenuButton
{
    private const float HoverSpeed = 10;   // how fast the hover effect fades in and out
    private const int MaxGrow = 3;         // a bar gets this much wider on each side on hover
    private const int PressedOffset = 1;   // a bar moves down this much while clicking
    private const int BarLabelY = -2;
    private const int RowLabelX = 6;
    private const int ArrowX = -3;
    private const int MaxAlpha = 255;

    private static readonly Color HoverGrey = new Color(90, 90, 90);

    private readonly bool _isBar;
    private readonly ContainerRuntime _root;
    private readonly ColoredRectangleRuntime _back;
    private readonly TextRuntime _label;
    private readonly TextRuntime _arrow; // rows only
    private readonly Rectangle _area;
    private readonly Action _onClick;    // can be null = nothing happens
    private float _hover;                // 0 = mouse away, 1 = mouse on it
    private bool _wasOver;

    public float Opacity = 1;

    public bool Over
    {
        get { return _wasOver; }
    }

    public string Text
    {
        set { _label.Text = value; }
    }

    public bool Visible
    {
        get { return _root.Visible; }
        set { _root.Visible = value; }
    }

    public MenuButton(ContainerRuntime layer, Rectangle area, string text, bool isBar, Action onClick)
    {
        _isBar = isBar;
        _area = area;
        _onClick = onClick;

        _root = MenuUI.Box(area.X, area.Y, area.Width, area.Height);
        _back = MenuUI.AddRect(_root, 0, 0, area.Width, area.Height, Color.Black);

        if (isBar)
        {
            _label = MenuUI.AddText(_root, text, 0, BarLabelY);
            CenterTheLabel(area.Width);
        }
        else
        {
            _label = MenuUI.AddText(_root, text, RowLabelX, 0);
            _arrow = MenuUI.AddText(_root, ">", ArrowX, 0);
        }

        _root.Click += OnClick; // Gum calls OnClick when the mouse clicks the button
        layer.Children.Add(_root);
    }

    private void OnClick(object sender, EventArgs e)
    {
        Press();
    }

    private void CenterTheLabel(int width)
    {
        _label.WidthUnits = Gum.DataTypes.DimensionUnitType.Absolute;
        _label.Width = width;
        _label.HorizontalAlignment = HorizontalAlignment.Center;
    }

    // sounds, only play if SFX is on
    public static void PlayBlip()
    {
        PipSounds.PlayBlip();
    }

    public static void PlayTick()
    {
        PipSounds.PlayTick();
    }

    public void Press()
    {
        PlayBlip();
        if (_onClick != null) _onClick();
    }

    // runs every frame, returns true if the mouse is on the button
    public bool Animate(float seconds, MenuUI ui, bool selected)
    {
        bool over = Visible && _area.Contains(ui.MousePoint);
        if (over && !_wasOver) PlayTick();
        _wasOver = over;

        float hoverChange = (over ? HoverSpeed : -HoverSpeed) * seconds;
        _hover = MathHelper.Clamp(_hover + hoverChange, 0, 1);

        if (_isBar) StyleBar(over, selected, ui);
        else StyleRow(selected);

        ApplyOpacity();
        return over;
    }

    private void StyleBar(bool over, bool selected, MenuUI ui)
    {
        int grow = (int)MathF.Round(_hover * MaxGrow);
        bool beingClicked = over && ui.MouseDown;

        _back.X = -grow;
        _back.Y = beingClicked ? PressedOffset : 0;
        _back.Width = _area.Width + grow * 2;
        _back.Color = selected ? Color.White : Color.Lerp(MenuUI.Grey, HoverGrey, _hover);
        _label.Y = _back.Y + BarLabelY;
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
        int alpha = (int)(MaxAlpha * MathHelper.Clamp(Opacity, 0, 1));
        _back.Alpha = alpha;
        _label.Alpha = alpha;
        if (!_isBar) _arrow.Alpha = alpha;
    }
}

// retro pip sounds made in code (no sound files needed)
public static class PipSounds
{
    // sound settings
    private const int SampleRate = 44100;
    private const int BytesPerSample = 2;
    private const float AttackSeconds = 0.002f;   // tiny fade-in so it doesn't click
    private const float DecayStrength = 4f;       // how fast the pip fades out
    private const float Smoothing = 0.35f;        // low-pass so it's less harsh
    private const float NoPitchChange = 0f;
    private const float CenterPan = 0f;

    // loudness (32767 = max)
    private const float LoudAmplitude = 22000;    // hover pip, louder than the music
    private const float SoftAmplitude = 7000;

    // wave shape
    private const float ThinPulse = 0.25f;
    private const float SquarePulse = 0.5f;

    // notes
    private const float NoteE5 = 659f, NoteB5 = 988f, NoteE6 = 1319f;
    private const float ShortNote = 0.035f, MediumNote = 0.05f, LongNote = 0.09f;

    // how loud each one plays
    private const float TickVolume = 1f;
    private const float BlipVolume = 0.5f;

    private static readonly SoundEffect Tick = Make(ThinPulse, LoudAmplitude, (NoteE6, ShortNote));                      // hover: one tiny pip
    private static readonly SoundEffect Blip = Make(SquarePulse, SoftAmplitude, (NoteE5, MediumNote), (NoteB5, LongNote)); // press: two notes going up

    public static void PlayTick()
    {
        Play(Tick, TickVolume);
    }

    public static void PlayBlip()
    {
        Play(Blip, BlipVolume);
    }

    private static void Play(SoundEffect sound, float volume)
    {
        if (sound == null || !GameSession.SfxEnabled) return;
        sound.Play(volume, NoPitchChange, CenterPan);
    }

    private static int SamplesIn(float seconds)
    {
        return (int)(SampleRate * seconds);
    }

    // builds a short beep from notes: pulse wave + quick fade + a bit of smoothing
    private static SoundEffect Make(float pulse, float amplitude, params (float Frequency, float Seconds)[] notes)
    {
        int totalSamples = 0;
        foreach (var note in notes) totalSamples += SamplesIn(note.Seconds);

        byte[] data = new byte[totalSamples * BytesPerSample];
        int position = 0;
        float phase = 0, smooth = 0;

        foreach (var note in notes)
        {
            int count = SamplesIn(note.Seconds);

            for (int i = 0; i < count; i++, position++)
            {
                float time = i / (float)SampleRate;
                float envelope = MathF.Min(time / AttackSeconds, 1f) * MathF.Exp(-DecayStrength * i / count);

                phase = (phase + note.Frequency / SampleRate) % 1f;
                float wave = phase < pulse ? 1f : -1f;
                smooth += Smoothing * (wave - smooth);

                short sample = (short)(smooth * envelope * amplitude);
                BitConverter.GetBytes(sample).CopyTo(data, position * BytesPerSample);
            }
        }

        try { return new SoundEffect(data, SampleRate, AudioChannels.Mono); }
        catch (Exception) { return null; }
    }
}