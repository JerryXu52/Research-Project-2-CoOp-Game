using UnityEngine;

namespace OutOfFrame
{
    /// <summary>
    /// Something a switch can power (doors, platforms, lights...). Counts how many sources
    /// are currently powering it, so e.g. a door can need two plates held at once.
    /// </summary>
    public abstract class Activatable : MonoBehaviour
    {
        [Tooltip("How many sources must be on at the same time to activate.")]
        public int requiredPower = 1;
        [Tooltip("Once activated, stay activated even if power is lost.")]
        public bool latch;

        int _power;
        public bool IsActive { get; private set; }

        public void AddPower(bool on)
        {
            _power = Mathf.Max(0, _power + (on ? 1 : -1));
            bool active = _power >= requiredPower || (latch && IsActive);
            if (active == IsActive) return;
            IsActive = active;
            OnActiveChanged(active);
        }

        protected abstract void OnActiveChanged(bool active);
    }
}
