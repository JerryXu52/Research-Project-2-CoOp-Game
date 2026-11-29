using UnityEngine;

namespace Coop3D
{
    /// <summary>Touching this moves the respawn point for both players here.</summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        public Renderer flag;
        public Color activeColor = new Color(0.4f, 1f, 0.5f);
        bool _reached;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (_reached || TriggerUtil.Player(other) == null) return;
            _reached = true;
            LevelManager.Instance?.SetCheckpoint(transform);
            if (flag != null)
            {
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", activeColor);
                flag.SetPropertyBlock(mpb);
            }
        }
    }
}
