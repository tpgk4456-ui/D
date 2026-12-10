using System;
using EyesOnTheLight.Obstacles;
using UnityEngine;

namespace EyesOnTheLight.Flow
{
    [CreateAssetMenu(menuName = "Eyes on the Light/Audio Catalog")]
    public sealed class GameAudioCatalog : ScriptableObject
    {
        [Serializable] public struct Entry { public string id; public AudioClip clip; }
        public Entry[] clips = Array.Empty<Entry>();
        public AudioClip Get(string id)
        {
            foreach (var entry in clips) if (entry.id == id) return entry.clip;
            return null;
        }
    }

    /// <summary>Single gain layer, no AudioMixer dependency. One-shots survive their emitting obstacle.</summary>
    public static class GameAudio
    {
        public const float WarningVolume = 0.8f, ImpactVolume = 0.7f, UiVolume = 0.22f;
        public const float StormVolume = 0.32f, CalmVolume = 0.22f;
        public static AudioClip Clip(string id) => Resources.Load<GameAudioCatalog>("GameAudio")?.Get(id);
        public static string WarningId(ObstacleType type)
        {
            switch (type)
            {
                case ObstacleType.FlyingDebris: return "wind_gust";
                case ObstacleType.SideWave: return "wave_roar";
                case ObstacleType.Lightning: return "lightning_charge";
                case ObstacleType.WaveWall: return "wave_wall_rumble";
                default: return "barrel_roll";
            }
        }
        public static AudioSource Source(GameObject owner, AudioClip clip, bool spatial, float volume, bool loop = false)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.spatialBlend = spatial ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 3f;
            source.maxDistance = 70f;
            source.dopplerLevel = 0f;
            source.volume = volume;
            source.loop = loop;
            return source;
        }
        public static void Play(string id, Vector3 position, bool spatial = true, float volume = ImpactVolume)
        {
            if (!Application.isPlaying) return;
            AudioClip clip = Clip(id);
            if (clip == null) return;
            var root = new GameObject("SFX " + id);
            root.transform.position = position;
            Source(root, clip, spatial, volume).Play();
            UnityEngine.Object.Destroy(root, clip.length + 0.1f);
        }
        public static void Ui(string id) => Play(id, Vector3.zero, false, UiVolume);
    }
}
