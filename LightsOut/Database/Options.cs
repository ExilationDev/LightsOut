using System;
using Gum.Forms.Controls;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;

namespace LightsOut.Scripts.Screens.File_menu;

// Music and SFX volume, using a Gum Forms Slider for each.
//   Up / Down = choose a row.   Left / Right = change the volume.
public class OptionsDialog : Dialog
{
    public Action Back; // the "Back" button (and Backspace)

    private const int MusicRow = 0, SfxRow = 1, RowCount = 2;

    private readonly Slider[] _sliders = new Slider[RowCount];
    private readonly MenuButton[] _rows = new MenuButton[RowCount]; // the "Music : 50%" and "SFX : 100%" labels

    public OptionsDialog(MenuUI ui) : base(ui)
    {
        Message = "Options";

        // Buttons: 0 = Music row, 1 = SFX row, 2 = Back
        for (int row = 0; row < RowCount; row++)
        {
            int y = 34 + row * 28;
            _rows[row] = Add(new MenuButton(Layer, new Rectangle(10, y, 130, 20), "", false, () => { }));
            _sliders[row] = MakeSlider(y, row);
        }
        AddBar("Back", 16, 100, 120, () => Back?.Invoke());
    }

    private Slider MakeSlider(int y, int row)
    {
        var slider = new Slider { Minimum = 0, Maximum = 1, SmallChange = 0.1, LargeChange = 0.2, X = 150, Y = y, Width = 130 };

        // Runs on every change (also while dragging), so it makes no sound.
        slider.ValueChanged += (_, _) => ApplyVolume(row, (float)slider.Value);

        // Runs once when the change is finished: play the sound here.
        slider.ValueChangeCompleted += (_, _) => MenuButton.PlayBlip();

        // Hovering the slider selects its row.
        slider.Visual.RollOn += (_, _) => { Field = row; Active = true; };

        Layer.Children.Add(slider.Visual);
        return slider;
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
        if (letter == '\b') Back?.Invoke();
    }

    // Left / Right change the volume of the selected row.
    protected override bool Side(int direction)
    {
        if (Field >= RowCount) return false; // the Back button has no volume

        Slider slider = _sliders[Field];
        slider.Value = Math.Clamp(slider.Value + direction * slider.SmallChange, slider.Minimum, slider.Maximum);
        MenuButton.PlayBlip();
        return true;
    }

    protected override void Show()
    {
        for (int row = 0; row < RowCount; row++)
        {
            string name = row == MusicRow ? "Music : " : "SFX : ";
            int percent = (int)Math.Round(_sliders[row].Value * 100);
            _rows[row].Text = name + percent + "%";

            bool isSelected = Active && Field == row; // the selected slider looks "focused"
            if (_sliders[row].IsFocused != isSelected) _sliders[row].IsFocused = isSelected;
        }
    }
}