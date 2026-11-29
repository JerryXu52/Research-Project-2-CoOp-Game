using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The Outliner's eye: while on, the object is shown and solid; while off it is hidden, leaving
    /// only a faint ghost outline so players can see what a switch would bring back.
    /// </summary>
    public class Visibility : Powered
    {
        public GameObject solid;
        public Renderer ghost;

        protected override void Apply(bool on, bool instant)
        {
            if (solid != null) solid.SetActive(on);
            if (ghost != null) ghost.enabled = !on;
        }
    }
}
