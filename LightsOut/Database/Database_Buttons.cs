using System;
using Gum.Forms.Controls;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using MonoGameGum.GueDeriving;
using RenderingLibrary.Graphics;

namespace LightsOut.Scripts.Screens.File_menu;

// One button of the file menu. There are two kinds:
//   "bar" = a flat button with the text in the middle. It turns white when selected.
//   "row" = a line of text. It gets a ">" in front when selected.
public class MenuButton
{
    private static readonly SoundEffect TickSound = MakeBeep(900, 0.03f); // when the mouse arrives
    private static readonly SoundEffect BlipSound = MakeBeep(520, 0.07f); // when the button is pressed

    private readonly bool _isBar;
    private readonly ContainerRuntime _root;        // holds everything of this button
    private readonly ColoredRectangleRuntime _back; // the coloured rectangle behind the text
    private readonly TextRuntime _label;            // the text
    private readonly TextRuntime _arrow;            // the ">" (rows only)
    private readonly Rectangle _area;               // where the button is on the panel
    private readonly Action _onClick;
    private float _hover;                           // 0 = mouse is away, 1 = mouse is on it (changes slowly)
    private bool _wasOver;

    public float Opacity = 1;     // 0 = invisible, 1 = fully visible
    public bool Over => _wasOver; // was the mouse on this button in the last frame?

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

    // ------------------------------------------------------------ sounds
    public static void PlayBlip() => BlipSound?.Play(0.5f, 0, 0);
    public static void PlayTick() => TickSound?.Play(0.25f, 0, 0);

    public void Press()
    {
        PlayBlip();
        _onClick();
    }

    // ------------------------------------------------------------ every frame
    // Fades, grows and moves down when pressed. Returns true if the mouse is on the button.
    public bool Animate(float seconds, MenuUI ui, bool selected)
    {
        bool over = Visible && _area.Contains(ui.MousePoint);
        if (over && !_wasOver) PlayTick(); // a tick when the mouse has just arrived
        _wasOver = over;
        _hover = MathHelper.Clamp(_hover + (over ? 10 : -10) * seconds, 0, 1);

        if (_isBar) StyleBar(over, selected, ui);
        else StyleRow(selected);

        ApplyOpacity();
        return over;
    }

    private void StyleBar(bool over, bool selected, MenuUI ui)
    {
        int grow = (int)MathF.Round(_hover * 3);  // a bit wider while hovered
        _back.X = -grow;
        _back.Y = over && ui.MouseDown ? 1 : 0;   // one pixel down while clicked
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

    // This must come last, because changing a colour resets its alpha.
    private void ApplyOpacity()
    {
        int alpha = (int)(255 * MathHelper.Clamp(Opacity, 0, 1));
        _back.Alpha = alpha;
        _label.Alpha = alpha;
        if (!_isBar) _arrow.Alpha = alpha;
    }

    // ------------------------------------------------------------ a short sound made by code (no sound files needed)
    private static SoundEffect MakeBeep(float frequency, float seconds)
    {
        byte[] data = new byte[(int)(44100 * seconds) * 2];
        for (int i = 0; i < data.Length / 2; i++)
        {
            float fade = 1 - i / (data.Length / 2f);
            short sample = (short)(MathF.Sin(MathF.Tau * frequency * i / 44100) * fade * 9000);
            BitConverter.GetBytes(sample).CopyTo(data, i * 2);
        }

        try { return new SoundEffect(data, 44100, AudioChannels.Mono); }
        catch (Exception) { return null; } // no sound device
    }
}