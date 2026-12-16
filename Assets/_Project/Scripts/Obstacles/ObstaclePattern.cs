using System;
using System.Collections.Generic;
using UnityEngine;

namespace EyesOnTheLight.Obstacles
{
    public enum ObstacleType { FloatingDebris, FlyingDebris, SideWave, Lightning, WaveWall }
    public enum ObstacleSide { Left, Right, Front, Auto }

    [Serializable]
    public sealed class ObstacleParameters
    {
        [Tooltip("Negative uses the obstacle's design default.")]
        public float telegraphDuration = -1f;
        [Min(0.5f)] public float spawnDistance = 6f;
        [Range(60f, 120f)] public float sideAngle = 90f;
        [Min(0.01f)] public float speed = 4f;
        [Min(0.01f)] public float radius = 2.2f;
        [Min(0.1f)] public float flightLifetime = 4f;
        public AudioClip telegraphSound;
    }

    [Serializable]
    public sealed class ObstacleEntry
    {
        [Min(0f)] public float time;
        public ObstacleType type;
        public ObstacleSide side = ObstacleSide.Auto;
        [Tooltip("Must resolve before leaving this walk section. Time/duration selects the distance trigger in a progress run.")]
        public bool required;
        public ObstacleParameters parameters = new ObstacleParameters();
    }

    [CreateAssetMenu(menuName = "Eyes on the Light/Obstacle Pattern")]
    public sealed class ObstaclePattern : ScriptableObject
    {
        public List<ObstacleEntry> entries = new List<ObstacleEntry>();
    }
}
