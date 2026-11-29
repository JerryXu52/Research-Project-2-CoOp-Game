using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Something switches and plates can drive. Counts incoming power so several sources can be
    /// required at once; can latch on, or be inverted (on until powered).
    /// </summary>
    public abstract class Powered : MonoBehaviour
    {
        public int requiredPower = 1;
        public bool latch;
        public bool invert;

        int _power;
        bool _latched;
        public bool On { get; private set; }

        protected virtual void Start()
        {
            On = Evaluate();
            Apply(On, true);
        }

        public void AddPower(bool add)
        {
            _power = Mathf.Max(0, _power + (add ? 1 : -1));
            bool on = Evaluate();
            if (on == On) return;
            On = on;
            Apply(on, false);
        }

        bool Evaluate()
        {
            bool p = _power >= requiredPower;
            if (latch && p) _latched = true;
            p |= _latched;
            return invert ? !p : p;
        }

        protected abstract void Apply(bool on, bool instant);
    }
}
