using System;
using LightsOut.Scripts.Screens;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using MonoGameGum.GueDeriving;
using RenderingLibrary.Graphics;

namespace LightsOut.MenuSupport;

// The "LIGHTS OUT" text and its animation
public class EntranceTitle
{
    public static readonly Color FlameColor = new Color(255, 140, 30);
    private static readonly Color LitColor = new Color(255, 236, 200);

    private const string Text = "LIGHTS OUT";
    private const int LetterSpacing = 22;
    private const int LetterY = 66;
    private const int LetterScale = 2;

    private const float StartDelay = 0.5f;  // dark pause before the first letter
    private const float LetterGap = 0.35f;  // time between letters
    private const float FlashTime = 0.45f;  // time to cool from orange to white
    private const float HoldTime = 1.3f;    // time the full title stays

    private readonly TextRuntime[] _letters = new TextRuntime[Text.Length];
    private readonly float[] _litTimes = new float[Text.Length];
    private readonly TorchSound _torchSound = new TorchSound();
    private int _litCount;

    public EntranceTitle(ContainerRuntime parent, int screenWidth)
    {
        int startX = (screenWidth - Text.Length * LetterSpacing) / 2;

        for (int i = 0; i < Text.Length; i++)
        {
            int x = startX + i * LetterSpacing;
            TextRuntime letter = MenuUI.AddText(parent, Text[i].ToString(), x, LetterY);
            letter.WidthUnits = Gum.DataTypes.DimensionUnitType.Absolute;
            letter.Width = LetterSpacing;
            letter.HorizontalAlignment = HorizontalAlignment.Center;
            letter.FontScale = LetterScale;
            _letters[i] = letter;
        }
    }

    // hides all letters so the animation can start again
    public void Reset()
    {
        _litCount = 0;

        for (int i = 0; i < Text.Length; i++)
        {
            _letters[i].Visible = false;
        }
    }

    public void Update(float time)
    {
        LightNextLetter(time);
        UpdateColors(time);
    }

    // the time when the whole animation is over
    public float GetEndTime()
    {
        return StartDelay + (Text.Length - 1) * LetterGap + HoldTime;
    }

    private void LightNextLetter(float time)
    {
        if (_litCount >= Text.Length || time < StartDelay + _litCount * LetterGap)
        {
            return;
        }

        _letters[_litCount].Visible = true;
        _litTimes[_litCount] = time;

        if (Text[_litCount] != ' ')
        {
            _torchSound.Play();
        }

        _litCount++;
    }

    // new letters start orange, turn warm white and flicker a little
    private void UpdateColors(float time)
    {
        for (int i = 0; i < _litCount; i++)
        {
            float heat = MathHelper.Clamp((time - _litTimes[i]) / FlashTime, 0f, 1f);
            float flicker = 0.92f + 0.08f * MathF.Sin(time * 11f + i * 1.7f);
            Color color = Color.Lerp(FlameColor, LitColor, heat);

            int red = (int)(color.R * flicker);
            int green = (int)(color.G * flicker);
            int blue = (int)(color.B * flicker);
            _letters[i].Color = new Color(red, green, blue);
        }
    }
}
