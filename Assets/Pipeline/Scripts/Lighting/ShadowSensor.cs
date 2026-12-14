using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// An exposure sensor: powers its targets while no lamp reaches it. A lamp keeps it exposed;
    /// standing in the beam, Polly's shadow covers it. Rick casts no shadow.
    /// </summary>
    public class ShadowSensor : MonoBehaviour
    {
        public Powered[] targets;
        public Renderer eye;
        [Tooltip("Ignore the dark until a lamp has lit the sensor once (TongLin, PLAYTEST #16): Golden Hour's sun starts out of range, which opened the stage door - and smashed its billboard - the moment the level loaded.")]
        public bool armOnFirstLight;
        bool _armed;

        public bool Shaded { get; private set; }

        void Start() => Paint();

        void FixedUpdate()
        {
            bool shaded = !StageLamp.AnyIlluminates(transform.position);
            if (armOnFirstLight && !_armed)
            {
                if (shaded) return;   // never lit yet: the door stays as built (shut)
                _armed = true;
            }
            if (shaded == Shaded) return;
            Shaded = shaded;
            if (targets != null)
                foreach (var t in targets)
                    if (t != null) t.AddPower(shaded);
            Paint();
        }

        void Paint()
        {
            if (eye == null) return;
            var mpb = new MaterialPropertyBlock();
            eye.GetPropertyBlock(mpb);
            Color c = Shaded ? Palette.Rick : Palette.Light;
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_EmissionColor", Shaded ? Color.black : c);
            eye.SetPropertyBlock(mpb);
        }
    }
}
