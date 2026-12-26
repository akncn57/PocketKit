using UnityEngine;

namespace PocketKit.Audio
{
    /// <summary>A value on its way to another at an even speed.</summary>
    internal struct VolumeFade
    {
        private float _target;
        private float _speed;

        public VolumeFade(float value)
        {
            Value = value;
            _target = value;
            _speed = 0f;
        }

        public float Value { get; private set; }

        public bool IsDone => Value == _target;

        /// <param name="seconds">How long the way from 0 to 1 takes; a shorter way takes less. 0 is at once.</param>
        public void To(float target, float seconds)
        {
            _target = target;

            if (seconds <= 0f)
                Value = target;
            else
                _speed = 1f / seconds;
        }

        public void Tick(float deltaTime) => Value = Mathf.MoveTowards(Value, _target, _speed * deltaTime);
    }
}
