using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace LightsOut.Scripts.Screens;

// A torch sound made with code, so no audio file is needed
public class TorchSound
{
    private const int SampleRate = 22050;
    private const float Length = 0.6f;

    private readonly Random _random = new Random();
    private readonly SoundEffect _sound;

    public TorchSound()
    {
        _sound = CreateSound();
    }

    public void Play()
    {
        // change the pitch so each torch sounds a bit different
        float pitch = (float)(_random.NextDouble() * 0.3 - 0.15);
        _sound.Play(0.8f, pitch, 0f);
    }

    // soft noise (the "whoosh") plus random pops (the crackles)
    private SoundEffect CreateSound()
    {
        int sampleCount = (int)(SampleRate * Length);
        byte[] data = new byte[sampleCount * 2]; // 2 bytes per sample
        Random random = new Random(7);
        float smooth = 0;
        float crackle = 0;

        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)SampleRate;
            float noise = (float)(random.NextDouble() * 2 - 1);

            float attack = Math.Min(time / 0.06f, 1f);
            float decay = MathF.Exp(-6f * time);
            float open = 0.04f + 0.25f * attack * decay;
            smooth += open * (noise - smooth);

            if (random.NextDouble() < 0.0012)
            {
                crackle = 0.7f;
            }
            crackle *= 0.97f;

            float fadeOut = Math.Min((sampleCount - i) / (SampleRate * 0.05f), 1f);
            float whoosh = smooth * 1.8f * attack * decay;
            float pop = noise * crackle * (1f - time);
            float value = (whoosh + pop) * fadeOut;

            short sample = (short)(MathHelper.Clamp(value, -1f, 1f) * short.MaxValue);
            data[i * 2] = (byte)sample;
            data[i * 2 + 1] = (byte)(sample >> 8);
        }

        return new SoundEffect(data, SampleRate, AudioChannels.Mono);
    }
}
