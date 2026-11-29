using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The camera's clip range (Clip Start / Clip End): only geometry between them is rendered.
    /// Two controls set the start: a slider (Grab) and a dial (Rotate); whichever moved last wins.
    /// </summary>
    public class ClipWindow : MonoBehaviour
    {
        public float depth = 5f;
        public float minStart = 3f, maxStart = 12f;
        public Grabbable slider;
        public float sliderMin = -6f, sliderMax = 3f;
        public Rotatable dial;
        public float dialMin = 0f, dialMax = 180f;
        public Transform startMarker, endMarker;

        public float ClipStart { get; private set; }
        public float ClipEnd => ClipStart + depth;

        float _lastSlider = float.NaN, _lastDial = float.NaN;

        void Awake() => ClipStart = minStart;

        void FixedUpdate()
        {
            if (slider != null)
            {
                float x = slider.Position.x;
                if (!Mathf.Approximately(x, _lastSlider))
                {
                    if (!float.IsNaN(_lastSlider)) ClipStart = Mathf.Lerp(minStart, maxStart, Mathf.InverseLerp(sliderMin, sliderMax, x));
                    _lastSlider = x;
                }
            }
            if (dial != null)
            {
                float a = dial.Angle;
                if (!Mathf.Approximately(a, _lastDial))
                {
                    if (!float.IsNaN(_lastDial)) ClipStart = Mathf.Lerp(minStart, maxStart, Mathf.InverseLerp(dialMin, dialMax, a));
                    _lastDial = a;
                }
            }
            if (startMarker != null) startMarker.position = new Vector3(startMarker.position.x, startMarker.position.y, ClipStart);
            if (endMarker != null) endMarker.position = new Vector3(endMarker.position.x, endMarker.position.y, ClipEnd);
        }

        public bool Contains(float z) => z >= ClipStart && z <= ClipEnd;
    }
}
