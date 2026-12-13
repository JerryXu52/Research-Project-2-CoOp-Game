using System.Linq;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// Text guidance for one room. The goal and first tip show as soon as the artists arrive; if the
    /// room isn't solved, more direct hints appear after <see cref="tier2After"/> and
    /// <see cref="tier3After"/> seconds. When every goal is done, the panel says so and points onward.
    /// </summary>
    [RequireComponent(typeof(Room))]
    public class RoomGuide : MonoBehaviour
    {
        public string title = "Room";
        [TextArea] public string goal = "";
        [TextArea] public string tip1 = "";
        [TextArea] public string tip2 = "";
        [TextArea] public string tip3 = "";
        public float tier2After = 40f;
        public float tier3After = 80f;
        [Tooltip("Deliverables (IDeliverable) that solve this room. Empty = never marked solved.")]
        public MonoBehaviour[] goals;
        [TextArea] public string doneText = "Done! Head on to the next room.";

        void Start()
        {
            // No explicit goals: use every deliverable that sits inside this room's volume.
            if (goals != null && goals.Length > 0) return;
            var b = GetComponent<Room>().Bounds;
            goals = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Where(m => m is IDeliverable && b.Contains(m.transform.position)).ToArray();
        }

        public bool Solved => goals != null && goals.Length > 0 && goals.All(g => g is IDeliverable d && d.Done);

        /// <summary>The tips that apply after <paramref name="secondsInRoom"/>.</summary>
        public string TipsAfter(float secondsInRoom)
        {
            if (Solved) return doneText;
            string s = tip1;
            if (secondsInRoom >= tier2After && !string.IsNullOrEmpty(tip2)) s += "\n" + tip2;
            if (secondsInRoom >= tier3After && !string.IsNullOrEmpty(tip3)) s += "\n" + tip3;
            return s;
        }

        /// <summary>The first tip plus every hint up to <paramref name="tier"/> (1..3).</summary>
        public string TipsUpTo(int tier)
        {
            if (Solved) return doneText;
            string s = tip1;
            if (tier >= 2 && !string.IsNullOrEmpty(tip2)) s += "\n" + tip2;
            if (tier >= 3 && !string.IsNullOrEmpty(tip3)) s += "\n" + tip3;
            return s;
        }

        public int TierAfter(float secondsInRoom) =>
            secondsInRoom >= tier3After && !string.IsNullOrEmpty(tip3) ? 3 :
            secondsInRoom >= tier2After && !string.IsNullOrEmpty(tip2) ? 2 : 1;
    }
}
