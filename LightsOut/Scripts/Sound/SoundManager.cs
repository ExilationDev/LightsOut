using System;
using System.Collections.Generic;
using LightsOut.Scripts.Screens.File_menu;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;

namespace LightsOut.Scripts.Sound;

public enum SfxId
{
    PlayerSwing,
    PlayerHurt,
    PlayerDeath,
    EnemyHit,
    EnemyDeath,
    LevelUp,
}

public sealed class SoundManager
{
    public float MasterVolume
    {
        get => _masterVolume;
        set => _masterVolume = Math.Clamp(value, 0f, 1f);
    }

    private readonly Dictionary<SfxId, SoundEffect[]> _sounds = new();
    private readonly Dictionary<SfxId, long> _lastPlayedMs = new();
    private float _masterVolume = 1f;

    public void Load(ContentManager content, SfxId id, params string[] assetNames)
    {
        var effects = new SoundEffect[assetNames.Length];
        for (int i = 0; i < assetNames.Length; i++)
        {
            effects[i] = content.Load<SoundEffect>(assetNames[i]);
        }

        _sounds[id] = effects;
    }

    /// <summary>
    /// Plays a sound effect (choosing randomly if multiple variants are loaded).
    /// </summary>
    public bool Play(
        SfxId id,
        float volume = 0.7f,
        float pitchVariance = 0f,
        float pan = 0f,
        int minIntervalMs = 0)
    {
        if (!GameSession.MusicEnabled) return false;

        if (_masterVolume <= 0f || volume <= 0f)
            return false;

        if (!_sounds.TryGetValue(id, out SoundEffect[]? variants) || variants.Length == 0)
            return false;

        if (minIntervalMs > 0)
        {
            long now = Environment.TickCount64;
            if (_lastPlayedMs.TryGetValue(id, out long last) && (now - last) < minIntervalMs)
                return false;

            _lastPlayedMs[id] = now;
        }

        SoundEffect effect = variants.Length == 1
            ? variants[0]
            : variants[Random.Shared.Next(variants.Length)];

        float finalVolume = Math.Clamp(volume * _masterVolume, 0f, 1f);
        float pitch = pitchVariance > 0f
            ? Math.Clamp((Random.Shared.NextSingle() * 2f - 1f) * pitchVariance, -1f, 1f)
            : 0f;

        return effect.Play(finalVolume, pitch, Math.Clamp(pan, -1f, 1f));
    }
}
