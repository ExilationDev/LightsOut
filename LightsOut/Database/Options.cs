using System;
using Gum.Forms.Controls;
using Microsoft.Xna.Framework;

namespace LightsOut.Scripts.Screens.File_menu;

/// <summary>Music and SFX volume with Gum Forms sliders. Up/Down = row, Left/Right = volume.</summary>
public class OptionsDialog : Dialog
{
    private const int SliderCount = 2; // 0 = Music, 1 = SFX

    public Action Back; // Backspace or the "Back" button

    private readonly Slider[] _sliders = new Slider[SliderCount];

    public OptionsDialog(MenuUI ui) : base(ui)
    {
        Message = "Options";

        // Buttons: 0 Music row | 1 SFX row | 2 Back
        for (int i = 0; i < SliderCount; i++)
        {
            int y = 34 + i * 28;
            Add(new MenuButton(Layer, new Rectangle(10, y, 130, 20), "", false, () => { }));
            _sliders[i] = CreateSlider(y, i);
        }

        AddBar("Back", 16, 100, 120, () => Back?.Invoke());
    }

    private Slider CreateSlider(int y, int row)
    {
        var slider = new Slider
        {
            Minimum = 0,
            Maximum = 1,
            SmallChange = 0.1,
            LargeChange = 0.2,
            X = 150,
            Y = y,
            Width = 130
        };

        // Changes live while dragging. No sound here, it would repeat on every pixel.
        slider.ValueChanged += (_, _) =>
        {
            if (row == 0) GameSession.MusicVolume = (float)slider.Value;
            else GameSession.SfxVolume = (float)slider.Value;
            GameSession.ApplyVolume();
        };

        // Once, when the drag ends: play the confirmation sound.
        slider.ValueChangeCompleted += (_, _) => MenuButton.PlayBlip();

        // Hovering a slider selects its row.
        slider.Visual.RollOn += (_, _) =>
        {
            Selected = row;
            SelectionVisible = true;
        };

        Layer.Children.Add(slider.Visual);
        return slider;
    }

    public override void Open()
    {
        _sliders[0].Value = GameSession.MusicVolume;
        _sliders[1].Value = GameSession.SfxVolume;
        base.Open();
    }

    public override void Typed(char c)
    {
        if (c == '\b') Back?.Invoke();
    }

    // Left / Right change the volume of the selected row.
    protected override bool Side(int direction)
    {
        if (Selected >= SliderCount) return false;

        Slider slider = _sliders[Selected];
        slider.Value = Math.Clamp(slider.Value + direction * slider.SmallChange, slider.Minimum, slider.Maximum);
        MenuButton.PlayBlip();
        return true;
    }

    protected override void UpdateContent()
    {
        for (int i = 0; i < SliderCount; i++)
        {
            Buttons[i].Text = (i == 0 ? "Music : " : "SFX : ") + (int)Math.Round(_sliders[i].Value * 100) + "%";

            bool focused = SelectionVisible && Selected == i; // the selected slider looks focused
            if (_sliders[i].IsFocused != focused) _sliders[i].IsFocused = focused;
        }
    }
}