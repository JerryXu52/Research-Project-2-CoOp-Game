using UnityEngine;

namespace Coop3D
{
    /// <summary>
    /// Anything a switch can power. Counts powered sources, so a mechanism can need
    /// several plates held at once (<see cref="requiredPower"/>), stay on once triggered
    /// (<see cref="latch"/>), or be on by default and switch off when powered (<see cref="invert"/>).
    /// </summary>
    public abstract class Activatable : MonoBehaviour
    {
        [Tooltip("How many sources must be on at the same time. 0 = always active.")]
        public int requiredPower = 1;
        public bool latch;
        public bool invert;

        int _power;
        bool _latched;
        public bool IsActive { get; private set; }

        protected virtual void Start()
        {
            IsActive = Evaluate();
            Apply(IsActive, true);
        }

        public void AddPower(bool on)
        {
            _power = Mathf.Max(0, _power + (on ? 1 : -1));
            bool active = Evaluate();
            if (active == IsActive) return;
            IsActive = active;
            Apply(active, false);
        }

        bool Evaluate()
        {
            bool powered = _power >= requiredPower;
            if (latch && powered) _latched = true;
            powered |= _latched;
            return invert ? !powered : powered;
        }

        /// <param name="instant">True on level start: snap instead of animating.</param>
        protected abstract void Apply(bool active, bool instant);
    }
}
