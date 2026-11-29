using UnityEngine;

namespace Coop3D
{
    /// <summary>Optional collectible.</summary>
    [RequireComponent(typeof(Collider))]
    public class Coin : MonoBehaviour
    {
        public float spinSpeed = 120f;

        void Awake() => GetComponent<Collider>().isTrigger = true;
        void Start() => LevelManager.Instance?.RegisterCoin();
        void Update() => transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        void OnTriggerEnter(Collider other)
        {
            if (TriggerUtil.Player(other) == null) return;
            LevelManager.Instance?.CollectCoin();
            gameObject.SetActive(false);
        }
    }
}
