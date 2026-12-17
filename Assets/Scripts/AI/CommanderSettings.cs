using System;
using UnityEngine;

namespace PrismConflict.AI
{
    /// <summary>
    /// How legion commanders value the capture zones.
    /// </summary>
    [Serializable]
    public sealed class CommanderSettings
    {
        [Tooltip("Value of a zone the legion does not own yet.")]
        [SerializeField, Min(0f)] private float _captureValue = 2f;

        [Tooltip("Value of a zone the legion already owns.")]
        [SerializeField, Min(0f)] private float _holdValue = 0.6f;

        [Tooltip("Extra value when another legion is taking one of our zones.")]
        [SerializeField, Min(0f)] private float _defendBonus = 2.5f;

        [Tooltip("Extra value when the legion has already partly filled a zone's ring.")]
        [SerializeField, Min(0f)] private float _finishBonus = 1f;

        [Tooltip("Distance at which a zone is worth half as much. Smaller values make legions prefer nearby zones.")]
        [SerializeField, Min(1f)] private float _distanceFalloff = 35f;

        [Tooltip("How many zones one legion works on at the same time.")]
        [SerializeField, Min(1)] private int _maxObjectives = 3;

        public float CaptureValue => _captureValue;
        public float HoldValue => _holdValue;
        public float DefendBonus => _defendBonus;
        public float FinishBonus => _finishBonus;
        public float DistanceFalloff => _distanceFalloff;
        public int MaxObjectives => _maxObjectives;
    }
}
