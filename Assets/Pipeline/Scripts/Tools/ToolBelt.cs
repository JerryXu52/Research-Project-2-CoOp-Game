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
        /// <summary>Why the last press did nothing (shown above the artist).</summary>
        public string Feedback { get; private set; }
        public float FeedbackTime { get; private set; } = -99f;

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
            if (!act) return;
            if (Target != null)
            {
                if (Target.Begin(Avatar)) { Active = Target; Avatar.Operating = true; }
                return;
            }
            Explain();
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

        /// <summary>Act was pressed with nothing usable in reach: tell the artist why.</summary>
        void Explain()
        {
            Selectable near = null;
            float best = float.MaxValue;
            foreach (var s in Selectable.All)
            {
                if (!s.isActiveAndEnabled) continue;
                Vector3 d = s.Anchor - transform.position;
                if (Mathf.Abs(d.y) > 3.5f) continue;
                d.y = 0f;
                if (d.magnitude <= Mathf.Max(s.reach, 1.5f) + 0.5f && d.magnitude < best) { best = d.magnitude; near = s; }
            }
            if (near == null) { Say("Nothing to use here. Walk up to an object or button."); return; }
            string verb = Hud.Verb(near);
            if (near.Locked) Say("That part is finished and locked.");
            else if (near.Constrained) Say("This bone has no weights yet: Polly must stand on its weight pin.");
            else if (!Holds(near.Operation))
            {
                var stage = Stage.Current;
                Avatar owner = null;
                if (stage != null)
                    foreach (var a in stage.Avatars)
                        if (a != Avatar && a.GetComponent<ToolBelt>() is ToolBelt b && b.Holds(near.Operation)) owner = a;
                Say(owner != null ? $"Only {owner.artist} can {verb} in this department."
                                  : $"Nobody can {verb} in this department.");
            }
            else if (Avatar.StandingOn != null && Avatar.StandingOn.transform.IsChildOf(near.transform))
                Say("You can't operate what you're standing on: step off, or let your partner do it.");
            else if (near.Operator != null) Say($"{near.Operator.artist} is already using that.");
            else Say("Get a little closer.");
        }

        void Say(string msg)
        {
            Feedback = msg;
            FeedbackTime = Time.time;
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
