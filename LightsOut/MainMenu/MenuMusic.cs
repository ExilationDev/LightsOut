using System;
using System.Diagnostics;
using System.Threading.Tasks;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace LightsOut.Scripts;

// sad cave music for the menus, made in code (no sound files), like the menu beeps
// slow piano + soft pad in D minor with a long echo, loops seamlessly
// call Update() every frame: wanted = true fades in, false fades out
public static class MenuMusic
{
    private const int SampleRate = 44100;
    private const int LoopSeconds = 32;
    private const float FadeSeconds = 2f;
    private const float Loudness = 0.8f;
    private const double Tau = Math.PI * 2;

    private static Task<byte[]> _pending;
    private static SoundEffect _effect;
    private static SoundEffectInstance _instance;
    private static float _fade; // 0 = silent, 1 = full
    private static bool _failed;

    public static void Update(float seconds, bool wanted)
    {
        if (_failed) return;

        if (_instance == null)
        {
            if (!wanted) return;
            _pending ??= Task.Run(Compose);          // composed in the background so no lag
            if (!_pending.IsCompleted) return;
            if (_pending.IsFaulted) {  }
            MakeInstance(_pending.Result);
            if (_instance == null) return;
        }

        _fade = MathHelper.Clamp(_fade + (wanted ? 1 : -1) * seconds / FadeSeconds, 0, 1);

        // sfx volume is the master volume for all sounds so divide it out of the music
        float master = Math.Max(SoundEffect.MasterVolume, 0.01f);
        _instance.Volume = MathHelper.Clamp((GameSession.MusicEnabled ? GameSession.MusicVolume : 0f) * _fade * Loudness / master, 0, 1);

        if (!wanted && _fade <= 0f) _instance.Stop();
        else if (wanted && _instance.State != SoundState.Playing) _instance.Play();
    }

    private static void MakeInstance(byte[] data)
    {
        try
        {
            _effect = new SoundEffect(data, SampleRate, AudioChannels.Mono);
            _instance = _effect.CreateInstance();
            _instance.IsLooped = true;
            _instance.Volume = 0;
            _instance.Play();
            
        }
        catch (Exception e) {  }
    }

    // ------------------------------------------------------------ the music
    // Dm - Bb - Gm - Am, 8 seconds each chord
    private static byte[] Compose()
    {
        int length = SampleRate * LoopSeconds;
        float[] dry = new float[length];
        const double ChordSeconds = LoopSeconds / 4.0;

        // bass note + 3 higher notes per chord
        double[][] chords =
        {
            new[] { 73.42, 146.83, 174.61, 220.00 },   // Dm
            new[] { 116.54, 174.61, 233.08, 293.66 },  // Bb
            new[] { 98.00, 146.83, 196.00, 233.08 },   // Gm
            new[] { 110.00, 164.81, 220.00, 261.63 },  // Am
        };
        int[] arpeggio = { 1, 2, 3, 2, 1, 2, 3, 2 };

        for (int bar = 0; bar < chords.Length; bar++)
        {
            double start = bar * ChordSeconds;
            double[] chord = chords[bar];

            // pad starts early so chords blend
            for (int note = 0; note < chord.Length; note++)
                AddPad(dry, start - 2, ChordSeconds + 4, chord[note], note == 0 ? 0.10 : 0.05);

            // quiet broken chord, 1 note per second
            for (int step = 0; step < arpeggio.Length; step++)
                AddPiano(dry, start + step, chord[arpeggio[step]] * 2, 0.05);
        }

        // lonely melody on top
        (double Time, double Frequency)[] melody =
        {
            (0.5, 440.00),  (2.5, 349.23),  (4.5, 293.66),  (6.0, 329.63),
            (8.5, 587.33),  (10.5, 523.25), (12.5, 466.16), (14.5, 440.00),
            (16.5, 466.16), (18.5, 440.00), (20.5, 392.00), (22.5, 293.66),
            (24.5, 523.25), (26.5, 440.00), (28.5, 329.63), (30.0, 293.66),
        };
        foreach (var (time, frequency) in melody) AddPiano(dry, time, frequency, 0.16);

        return ToBytes(AddEcho(dry));
    }

    // soft long note, swells in and out, wraps around the loop
    private static void AddPad(float[] buffer, double startSeconds, double lengthSeconds, double frequency, double volume)
    {
        int start = (int)(startSeconds * SampleRate);
        int count = (int)(lengthSeconds * SampleRate);
        for (int n = 0; n < count; n++)
        {
            double t = n / (double)SampleRate;
            double swell = Math.Sin(Math.PI * n / count);
            swell *= swell;
            double tone = Math.Sin(Tau * frequency * t)
                        + 0.6 * Math.Sin(Tau * frequency * 1.004 * t)   // tiny detune = warm
                        + 0.2 * Math.Sin(Tau * frequency * 2 * t);
            int index = ((start + n) % buffer.Length + buffer.Length) % buffer.Length;
            buffer[index] += (float)(tone * swell * volume);
        }
    }

    // soft piano note, quick attack and slow fade, tail wraps around the loop
    private static void AddPiano(float[] buffer, double startSeconds, double frequency, double volume)
    {
        int start = (int)(startSeconds * SampleRate);
        for (int n = 0; n < SampleRate * 5; n++)
        {
            double t = n / (double)SampleRate;
            double attack = Math.Min(t / 0.008, 1);
            double decay = Math.Exp(-t * 0.9);
            double tone = Math.Sin(Tau * frequency * t)
                        + 0.45 * Math.Sin(Tau * frequency * 2 * t) * Math.Exp(-t * 2.5)
                        + 0.20 * Math.Sin(Tau * frequency * 3 * t) * Math.Exp(-t * 4);
            buffer[(start + n) % buffer.Length] += (float)(tone * attack * decay * volume);
        }
    }

    // long echo = big empty cave, wraps so the loop stays seamless
    private static float[] AddEcho(float[] dry)
    {
        int[] delays = { (int)(0.43 * SampleRate), (int)(0.97 * SampleRate), (int)(1.61 * SampleRate),
                         (int)(2.39 * SampleRate), (int)(3.17 * SampleRate) };
        float[] gains = { 0.50f, 0.38f, 0.28f, 0.20f, 0.14f };

        float[] wet = new float[dry.Length];
        for (int i = 0; i < dry.Length; i++)
        {
            float value = dry[i];
            for (int tap = 0; tap < delays.Length; tap++)
                value += dry[(i - delays[tap] + dry.Length) % dry.Length] * gains[tap];
            wet[i] = value;
        }
        return wet;
    }

    // loudest point = 80% of full scale, then convert to 16-bit
    private static byte[] ToBytes(float[] samples)
    {
        float peak = 0.0001f;
        foreach (float sample in samples) peak = Math.Max(peak, Math.Abs(sample));
        float gain = 0.8f / peak;

        byte[] data = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            short value = (short)(samples[i] * gain * short.MaxValue);
            data[i * 2] = (byte)(value & 0xFF);
            data[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
        }
        return data;
    }
}