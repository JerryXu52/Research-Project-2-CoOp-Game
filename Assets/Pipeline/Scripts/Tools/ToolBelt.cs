using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The artist's tools for the current department. Picks the nearest selectable the artist is
    /// allowed to operate, highlights it, and on Act starts the operation. During a modal operation
    /// the avatar stands still: the stick drives the object, Act confirms and Jump cancels.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Avatar))]
    public class ToolBelt : MonoBehaviour
    {
        [Tooltip("Operations this artist holds in this department. Use (switches) is always available.")]
        public Op tools;

        public Avatar Avatar { get; private set; }
        public Selectable Target { get; private set; }
        public Selectable Active { get; private set; }

        void Awake() => Avatar = GetComponent<Avatar>();

        public bool Holds(Op op) => op == Op.Use || (tools & op) != 0;

        void FixedUpdate()
        {
            Avatar.ConsumeButtons(out bool act, out bool jump);

            if (Active != null)
            {
                if (Active.Operator != Avatar || !Active.isActiveAndEnabled) { End(); return; }
                if (jump) { Active.Cancel(); Avatar.ClearJumpBuffer(); End(); return; }
                if (act) { Active.Confirm(); End(); return; }
                Active.Drive(Avatar.MoveInput, Avatar.StickToWorld(Avatar.MoveInput), Time.fixedDeltaTime);
                return;
            }

            Retarget();
            if (act && Target != null && Target.Begin(Avatar))
            {
                Active = Target;
                Avatar.Operating = true;
            }
        }

        void End()
        {
            Active = null;
            Avatar.Operating = false;
        }

        /// <summary>Drops any running operation (used by undo and reverts).</summary>
        public void Abort()
        {
            if (Active != null) Active.Cancel();
            End();
        }

        void Retarget()
        {
            Selectable best = null;
            float bestScore = float.MaxValue;
            Vector3 me = transform.position;
            Vector3 facing = transform.forward;
            foreach (var s in Selectable.All)
            {
                if (!Holds(s.Operation) || !s.CanSelect(Avatar)) continue;
                if (Avatar.StandingOn != null && Avatar.StandingOn.transform.IsChildOf(s.transform)) continue; // can't operate what you stand on
                Vector3 d = s.Anchor - me;
                float vertical = Mathf.Abs(d.y);
                d.y = 0f;
                float dist = d.magnitude;
                if (dist > s.reach || vertical > 3.5f) continue;
                float score = dist - 0.6f * Vector3.Dot(facing, d.normalized);
                if (score < bestScore) { bestScore = score; best = s; }
            }
            if (best == Target) return;
            if (Target != null) Target.SetHover(null);
            Target = best;
            if (Target != null) Target.SetHover(Avatar);
        }

        void OnDisable()
        {
            if (Target != null) Target.SetHover(null);
            Abort();
        }
    }
}
