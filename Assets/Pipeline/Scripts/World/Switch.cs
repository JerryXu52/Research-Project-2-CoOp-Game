using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// A clickable interface button standing in the scene (eye toggle, play, jump to frame, render).
    /// Either artist can use it. Toggles its targets, or fires once when not a toggle.
    /// </summary>
    public class Switch : Selectable
    {
        public Powered[] targets;
        public bool toggle = true;
        public Renderer icon;
        public Color offColor = Palette.ClayDark;
        public Color onColor = Palette.Text;
        public string label = "Toggle";

        public bool On { get; private set; }
        public event System.Action<Switch> Pressed;

        public override Op Operation => Op.Use;
        public override bool IsModal => false;
        public override bool CanSelect(Avatar a) => base.CanSelect(a) && (toggle || !On);
        public override Vector3 Anchor => transform.position;

        void Start() => Paint();

        protected override void UseInstant(Avatar a) => Set(toggle ? !On : true);

        public void Set(bool on)
        {
            if (on == On) { Pressed?.Invoke(this); return; }
            On = on;
            if (targets != null)
                foreach (var t in targets)
                    if (t != null) t.AddPower(on);
            Paint();
            Pressed?.Invoke(this);
        }

        void Paint()
        {
            if (icon == null) return;
            var mpb = new MaterialPropertyBlock();
            icon.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", On ? onColor : offColor);
            icon.SetPropertyBlock(mpb);
        }

        public override string Readout => label;
        public override object Capture() => On;
        public override void Restore(object state)
        {
            bool on = (bool)state;
            if (on != On && toggle) Set(on);
        }
    }
}
