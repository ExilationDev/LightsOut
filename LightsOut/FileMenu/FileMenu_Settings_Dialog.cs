using System;
using Gum.Forms.Controls;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;

namespace LightsOut.Scripts.Screens.File_menu;

// Music and SFX volume sliders. Up/Down pick a row, Left/Right change the volume.
// Slider is a ready-made Gum Forms control. Its drawing is slider.Visual, so we add that to our layer.
// Events: ValueChanged (every change), ValueChangeCompleted (when the mouse is released). IsFocused = focus look.
public class OptionsDialog : Dialog
{
    public Action Back;

    private const int MusicRow = 0, SfxRow = 1, RowCount = 2;

    private readonly Slider[] _sliders = new Slider[RowCount];
    private readonly MenuButton[] _rows = new MenuButton[RowCount];

    public OptionsDialog(MenuUI ui) : base(ui)
    {
        Message = "Options";

        // buttons: 0 = Music, 1 = SFX, 2 = Back
        for (int row = 0; row < RowCount; row++)
        {
            int y = 34 + row * 28;
            _rows[row] = Add(new MenuButton(Layer, new Rectangle(10, y, 130, 20), "", false, DoNothing));
            _sliders[row] = MakeSlider(y, row);
        }
        AddBar("Back", 16, 100, 120, GoBack);
    }

    private Slider MakeSlider(int y, int row)
    {
        var slider = new Slider { Minimum = 0, Maximum = 1, SmallChange = 0.1, LargeChange = 0.2, X = 150, Y = y, Width = 130 };

        // every change (also while dragging), no sound
        SliderRow handler = new SliderRow(this, slider, row);
        slider.ValueChanged += handler.OnValueChanged;

        // once when finished: play the sound
        slider.ValueChangeCompleted += handler.OnChangeFinished;

        // hovering selects the row
        slider.Visual.RollOn += handler.OnHover;

        Layer.Children.Add(slider.Visual);
        return slider;
    }

    private void DoNothing()
    {
    }

    private void GoBack()
    {
        if (Back != null) Back();
    }

    // handles the events of one slider
    private class SliderRow
    {
        private readonly OptionsDialog _dialog;
        private readonly Slider _slider;
        private readonly int _row;

        public SliderRow(OptionsDialog dialog, Slider slider, int row)
        {
            _dialog = dialog;
            _slider = slider;
            _row = row;
        }

        public void OnValueChanged(object sender, EventArgs e)
        {
            ApplyVolume(_row, (float)_slider.Value);
        }

        public void OnChangeFinished(object sender, EventArgs e)
        {
            MenuButton.PlayBlip();
        }

        public void OnHover(object sender, EventArgs e)
        {
            _dialog.Field = _row;
            _dialog.Active = true;
        }
    }

    private static void ApplyVolume(int row, float value)
    {
        if (row == MusicRow) GameSession.MusicVolume = value;
        else GameSession.SfxVolume = value;

        MediaPlayer.Volume = GameSession.MusicVolume;
        SoundEffect.MasterVolume = GameSession.SfxVolume;
    }

    public override void Open()
    {
        _sliders[MusicRow].Value = GameSession.MusicVolume;
        _sliders[SfxRow].Value = GameSession.SfxVolume;
        base.Open();
    }

    public override void Typed(char letter)
    {
        if (letter == '\b') if (Back != null) Back();
    }

    protected override bool Side(int direction)
    {
        if (Field >= RowCount) return false; // Back has no volume

        Slider slider = _sliders[Field];
        slider.Value = Math.Clamp(slider.Value + direction * slider.SmallChange, slider.Minimum, slider.Maximum);
        MenuButton.PlayBlip();
        return true;
    }

    protected override void Show()
    {
        for (int row = 0; row < RowCount; row++)
        {
            string name = row == MusicRow ? "Music" : "SFX";
            _rows[row].Text = $"{name} : {Math.Round(_sliders[row].Value * 100)}%";

            bool isSelected = Active && Field == row;
            if (_sliders[row].IsFocused != isSelected) _sliders[row].IsFocused = isSelected;
        }
    }
}