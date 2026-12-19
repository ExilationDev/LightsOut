using System;
using System.Threading.Tasks;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace LightsOut.Scripts;

// Plays the menu music. The music itself is made by MusicComposer.
// Call Update() every frame: wanted = true fades in, false fades out.
public static class MenuMusic
{
    private const float FadeSeconds = 2f;
    private const float Loudness = 0.8f;

    private static Task<byte[]> _composing;
    private static SoundEffect _effect;
    private static SoundEffectInstance _instance;
    private static float _fade; // 0 = silent, 1 = full
    private static bool _failed;

    public static void Update(float seconds, bool wanted)
    {
        if (_failed)
        {
            return;
        }

        if (_instance == null)
        {
            if (wanted)
            {
                LoadMusic();
            }

            if (_instance == null)
            {
                return;
            }
        }

        UpdateFade(seconds, wanted);
        UpdateVolume();
        UpdatePlayback(wanted);
    }

    // composes in the background so the game doesn't lag
    private static void LoadMusic()
    {
        if (_composing == null)
        {
            MusicComposer composer = new MusicComposer();
            _composing = Task.Run(composer.Compose);
        }

        if (!_composing.IsCompleted)
        {
            return;
        }

        if (_composing.IsFaulted)
        {
            Fail(_composing.Exception);
            return;
        }

        CreateInstance(_composing.Result);
    }

    private static void CreateInstance(byte[] data)
    {
        try
        {
            _effect = new SoundEffect(data, MusicComposer.SampleRate, AudioChannels.Mono);
            _instance = _effect.CreateInstance();
            _instance.IsLooped = true;
            _instance.Volume = 0;
        }
        catch (Exception error)
        {
            Fail(error);
        }
    }

    private static void Fail(Exception error)
    {
        _failed = true;
        Console.WriteLine("[MenuMusic] music is off: " + error.Message);
    }

    private static void UpdateFade(float seconds, bool wanted)
    {
        float direction = -1;

        if (wanted)
        {
            direction = 1;
        }

        _fade = MathHelper.Clamp(_fade + direction * seconds / FadeSeconds, 0, 1);
    }

    private static void UpdateVolume()
    {
        float musicVolume = 0f;

        if (GameSession.MusicEnabled)
        {
            musicVolume = GameSession.MusicVolume;
        }

        // sfx volume is the master volume for all sounds, so divide it out of the music
        float master = Math.Max(SoundEffect.MasterVolume, 0.01f);
        _instance.Volume = MathHelper.Clamp(musicVolume * _fade * Loudness / master, 0, 1);
    }

    private static void UpdatePlayback(bool wanted)
    {
        if (!wanted && _fade <= 0f)
        {
            _instance.Stop();
        }
        else if (wanted && _instance.State != SoundState.Playing)
        {
            _instance.Play();
        }
    }
}

// Sad cave music made in code: slow piano and soft pad in D minor with a long echo.
internal class MusicComposer
{
    public const int SampleRate = 44100;

    private const int LoopSeconds = 32;
    private const int ChordSeconds = 8;

    private readonly float[] _track = new float[SampleRate * LoopSeconds];
    private readonly Instrument _piano = new Piano();
    private readonly Instrument _pad = new Pad(ChordSeconds + 4);

    public byte[] Compose()
    {
        AddChords();
        AddMelody();
        return ToBytes(AddEcho(_track));
    }

    // Dm - Bb - Gm - Am, 8 seconds each
    private void AddChords()
    {
        Chord[] chords =
        {
            new Chord(73.42, 146.83, 174.61, 220.00),  // Dm
            new Chord(116.54, 174.61, 233.08, 293.66), // Bb
            new Chord(98.00, 146.83, 196.00, 233.08),  // Gm
            new Chord(110.00, 164.81, 220.00, 261.63), // Am
        };

        for (int bar = 0; bar < chords.Length; bar++)
        {
            double start = bar * ChordSeconds;
            AddPadChord(chords[bar], start);
            AddBrokenChord(chords[bar], start);
        }
    }

    // the pad starts early so the chords blend
    private void AddPadChord(Chord chord, double start)
    {
        _pad.AddNote(_track, start - 2, chord.Bass, 0.10);

        foreach (double note in chord.Notes)
        {
            _pad.AddNote(_track, start - 2, note, 0.05);
        }
    }

    // quiet broken chord, one note per second
    private void AddBrokenChord(Chord chord, double start)
    {
        int[] pattern = { 0, 1, 2, 1, 0, 1, 2, 1 };

        for (int step = 0; step < pattern.Length; step++)
        {
            double note = chord.Notes[pattern[step]] * 2; // one octave up
            _piano.AddNote(_track, start + step, note, 0.05);
        }
    }

    // lonely melody on top
    private void AddMelody()
    {
        MelodyNote[] melody =
        {
            new MelodyNote(0.5, 440.00),  new MelodyNote(2.5, 349.23),
            new MelodyNote(4.5, 293.66),  new MelodyNote(6.0, 329.63),
            new MelodyNote(8.5, 587.33),  new MelodyNote(10.5, 523.25),
            new MelodyNote(12.5, 466.16), new MelodyNote(14.5, 440.00),
            new MelodyNote(16.5, 466.16), new MelodyNote(18.5, 440.00),
            new MelodyNote(20.5, 392.00), new MelodyNote(22.5, 293.66),
            new MelodyNote(24.5, 523.25), new MelodyNote(26.5, 440.00),
            new MelodyNote(28.5, 329.63), new MelodyNote(30.0, 293.66),
        };

        foreach (MelodyNote note in melody)
        {
            _piano.AddNote(_track, note.Time, note.Frequency, 0.16);
        }
    }

    // long echo = big empty cave, wraps around so the loop stays smooth
    private float[] AddEcho(float[] dry)
    {
        double[] delaySeconds = { 0.43, 0.97, 1.61, 2.39, 3.17 };
        float[] gains = { 0.50f, 0.38f, 0.28f, 0.20f, 0.14f };
        float[] wet = new float[dry.Length];

        for (int i = 0; i < dry.Length; i++)
        {
            float value = dry[i];

            for (int echo = 0; echo < delaySeconds.Length; echo++)
            {
                int delay = (int)(delaySeconds[echo] * SampleRate);
                int earlier = (i - delay + dry.Length) % dry.Length;
                value += dry[earlier] * gains[echo];
            }

            wet[i] = value;
        }

        return wet;
    }

    // loudest point = 80% of full scale, then convert to 16-bit
    private byte[] ToBytes(float[] samples)
    {
        float peak = 0.0001f;

        foreach (float sample in samples)
        {
            peak = Math.Max(peak, Math.Abs(sample));
        }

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

// bass note + 3 higher notes
internal class Chord
{
    public double Bass { get; }
    public double[] Notes { get; }

    public Chord(double bass, double first, double second, double third)
    {
        Bass = bass;
        Notes = new double[] { first, second, third };
    }
}

internal class MelodyNote
{
    public double Time { get; }
    public double Frequency { get; }

    public MelodyNote(double time, double frequency)
    {
        Time = time;
        Frequency = frequency;
    }
}

// Base class: writes one note into the track. Each child decides how it sounds.
internal abstract class Instrument
{
    protected const double Tau = Math.PI * 2;

    private readonly double _lengthSeconds;

    protected Instrument(double lengthSeconds)
    {
        _lengthSeconds = lengthSeconds;
    }

    public void AddNote(float[] track, double startSeconds, double frequency, double volume)
    {
        int start = (int)(startSeconds * MusicComposer.SampleRate);
        int count = (int)(_lengthSeconds * MusicComposer.SampleRate);

        for (int n = 0; n < count; n++)
        {
            double t = n / (double)MusicComposer.SampleRate;

            // wraps around, so notes past the end continue at the start of the loop
            int index = ((start + n) % track.Length + track.Length) % track.Length;
            track[index] += (float)(Sample(t, frequency) * volume);
        }
    }

    // the sound of this instrument, t seconds after the note starts
    protected abstract double Sample(double t, double frequency);
}

// quick attack and slow fade
internal class Piano : Instrument
{
    public Piano() : base(5)
    {
    }

    protected override double Sample(double t, double frequency)
    {
        double attack = Math.Min(t / 0.008, 1);
        double decay = Math.Exp(-t * 0.9);
        double tone = Math.Sin(Tau * frequency * t)
                    + 0.45 * Math.Sin(Tau * frequency * 2 * t) * Math.Exp(-t * 2.5)
                    + 0.20 * Math.Sin(Tau * frequency * 3 * t) * Math.Exp(-t * 4);
        return tone * attack * decay;
    }
}

// soft long note that swells in and out
internal class Pad : Instrument
{
    private readonly double _noteSeconds;

    public Pad(double noteSeconds) : base(noteSeconds)
    {
        _noteSeconds = noteSeconds;
    }

    protected override double Sample(double t, double frequency)
    {
        double swell = Math.Sin(Math.PI * t / _noteSeconds);
        double tone = Math.Sin(Tau * frequency * t)
                    + 0.6 * Math.Sin(Tau * frequency * 1.004 * t) // tiny detune = warm
                    + 0.2 * Math.Sin(Tau * frequency * 2 * t);
        return tone * swell * swell;
    }
}
