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
            // Only things that start hidden leave a ghost: it shows what a switch would bring back. A door
            // that starts shown (invert) and is opened has nothing to bring back, so it leaves nothing
            // behind (PLAYTEST #5: the tutorial door's ghost read as a door that hadn't gone).
            if (ghost != null) ghost.enabled = !on && !invert;
        }
    }
}
