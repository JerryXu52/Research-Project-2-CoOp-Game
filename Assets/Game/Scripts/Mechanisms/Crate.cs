using UnityEngine;

namespace Coop3D
{
    /// <summary>Pushable box that can hold down plates. Returns to its start if it falls out of the level.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Crate : MonoBehaviour
    {
        Vector3 _startPos;
        Quaternion _startRot;
        Rigidbody _rb;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _startPos = transform.position;
            _startRot = transform.rotation;
        }

        public void ResetToStart()
        {
            _rb.position = _startPos;
            _rb.rotation = _startRot;
            transform.SetPositionAndRotation(_startPos, _startRot);
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
    }
}
