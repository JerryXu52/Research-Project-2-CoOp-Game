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

        /// <summary>Side by side, both pressing act with nothing to use within this window is a high five.</summary>
        public const float HighFiveRange = 1.6f, HighFiveWindow = 0.7f;
        /// <summary>When this artist last pressed act at nothing, next to their partner.</summary>
        public float OfferedHighFiveAt { get; private set; } = -99f;

        void Awake() => Avatar = GetComponent<Avatar>();

        public bool Holds(Op op) => op == Op.Use || (tools & op) != 0;

        void FixedUpdate()
        {
            Avatar.ConsumeButtons(out bool act, out bool jump);

            if (Active != null)
            {
                if (Active.Operator != Avatar || !Active.isActiveAndEnabled) { End(); return; }
                if (jump) { Active.Cancel(); Avatar.ClearJumpBuffer(); End(); Sfx.Play(Sfx.Cue.Cancel); return; }
                if (act) { Active.Confirm(); End(); Sfx.Play(Sfx.Cue.Confirm); return; }
                Active.Drive(Avatar.MoveInput, Avatar.StickToWorld(Avatar.MoveInput), Time.fixedDeltaTime);
                return;
            }

            Retarget();
            if (!act) return;
            if (Kitten.Current != null && Kitten.Current.Shoo(Avatar)) return; // shooing comes first
            // v0.30, the assistant's verbs: snap a part your partner has almost placed, fix a glitch.
            if (Slot.TrySnap(Avatar)) return;
            if (Glitch.TryFix(Avatar)) return;
            if (Target != null)
            {
                var used = Target;
                if (used.Begin(Avatar)) { Active = used; Avatar.Operating = true; Sfx.Play(Sfx.Cue.Select); }
                else Sfx.Play(used.Operation == Op.Keyframe ? Sfx.Cue.Key
                            : used is TimelineButton ? Sfx.Cue.Timeline
                            : used is RenderShot ? Sfx.Cue.Render
                            : Sfx.Cue.Switch);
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
            // The nearest thing the artist could plausibly mean (a bit beyond reach, a bit above or below).
            Selectable near = null;
            float best = float.MaxValue, nearDist = 0f, nearVertical = 0f;
            foreach (var s in Selectable.All)
            {
                if (!s.isActiveAndEnabled || s.reach <= 0f) continue;
                float dist = s.DistanceFrom(transform.position, out float vertical);
                if (dist > s.reach + 1.5f || vertical > Selectable.MaxVertical + 2f) continue;
                float score = dist + Mathf.Max(0f, vertical - Selectable.MaxVertical);
                if (score < best) { best = score; near = s; nearDist = dist; nearVertical = vertical; }
            }
            var kitten = Kitten.Current;
            if (kitten != null && kitten.Riding == Avatar)
            {
                Say($"You can't reach the kitten on your own head: {Avatar.partner?.artist} has to shoo it.");
                return;
            }
            if (near == null)
            {
                if (TryHighFive()) return;
                Say("Nothing to use here. Walk up to an object or button.");
                return;
            }
            string verb = Hud.Verb(near);
            if (near.Locked) Say("That part is finished and locked.");
            else if (Kitten.IsNappingOn(near)) Say("The kitten is napping on that: get close to it and press act to shoo it.");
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
            else if (nearVertical > Selectable.MaxVertical)
                Say(near.NearestPoint(transform.position).y > transform.position.y
                    ? "That's too high up from here: climb up closer to it."
                    : "That's too far below you: get down closer to it.");
            else Say($"Get a little closer (about {Mathf.Max(0.1f, nearDist - near.reach):0.0} m more).");
        }

        /// <summary>
        /// Act at nothing, right next to your partner: offer a high five; if they offered one a moment
        /// ago, it lands (a hop, a sparkle and a clap). Purely for fun, and counted on the end card.
        /// </summary>
        bool TryHighFive()
        {
            var partner = Avatar.partner;
            if (partner == null || partner.Operating) return false;
            Vector3 d = partner.transform.position - transform.position;
            if (new Vector2(d.x, d.z).magnitude > HighFiveRange || Mathf.Abs(d.y) > 1.2f) return false;
            var other = partner.GetComponent<ToolBelt>();
            if (other != null && Time.time - other.OfferedHighFiveAt <= HighFiveWindow)
            {
                other.OfferedHighFiveAt = -99f;
                OfferedHighFiveAt = -99f;
                Session.HighFives++;
                Vector3 mid = (transform.position + partner.transform.position) * 0.5f + Vector3.up * 1.4f;
                Fx.Snap(mid);
                Sfx.Play(Sfx.Cue.Snap, 1f);
                foreach (var a in new[] { Avatar, partner })
                {
                    if (a.Grounded && a.Rider == null) a.Body.linearVelocity += Vector3.up * 3.2f;
                    var look = (a == Avatar ? d : -d); look.y = 0f;
                    if (look.sqrMagnitude > 1e-3f) a.Body.MoveRotation(Quaternion.LookRotation(look));
                }
                Feedback = other.Feedback = "High five!";
                FeedbackTime = other.FeedbackTime = Time.time;
                if (Session.HighFives == 1) Banter.Say(Artist.Rick, "Up top! Ha!", 2.2f);
                return true;
            }
            OfferedHighFiveAt = Time.time;
            Feedback = $"High five? {partner.artist}: press act together!";
            FeedbackTime = Time.time;
            return true;
        }

        /// <summary>Show a short message over this artist (no "denied" sound).</summary>
        public void Tell(string msg)
        {
            Feedback = msg;
            FeedbackTime = Time.time;
        }

        void Say(string msg)
        {
            Feedback = msg;
            FeedbackTime = Time.time;
            Sfx.Play(Sfx.Cue.Denied, 0.8f);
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
                if (s.reach <= 0f) continue; // only through its control
                // Reach is measured to the nearest part of the object, not its pivot.
                float dist = s.DistanceFrom(me, out float vertical);
                if (dist > s.reach || vertical > Selectable.MaxVertical) continue;
                Vector3 d = s.Anchor - me;
                d.y = 0f;
                float score = dist - 0.6f * Vector3.Dot(facing, d.sqrMagnitude > 1e-4f ? d.normalized : facing);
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
