using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// The scene's timeline: frames 1 to 48 at 24 fps, played in ping-pong (1 → 48 → 1 ...), so animated
    /// objects move back and forth without jumping. Keyed objects follow it whenever the frame changes.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public class Timeline : MonoBehaviour
    {
        public static Timeline Current { get; private set; }

        public int startFrame = 1;
        public int endFrame = 48;
        public float fps = 24f;
        [Tooltip("Seconds playback rests on the first and last frame before turning around (held keys), so artists can step on and off.")]
        public float hold = 1f;

        public float Frame { get; private set; } = 1f;
        public bool Playing { get; private set; }
        public int Version { get; private set; }

        int _dir = 1;
        float _held;

        void Awake() { Current = this; Frame = startFrame; }
        void OnDestroy() { if (Current == this) Current = null; }

        void FixedUpdate()
        {
            if (!Playing) return;
            if (_held > 0f) { _held -= Time.fixedDeltaTime; return; }
            float f = Frame + _dir * fps * Time.fixedDeltaTime;
            if (f >= endFrame) { f = endFrame; _dir = -1; _held = hold; }
            else if (f <= startFrame) { f = startFrame; _dir = 1; _held = hold; }
            SetFrameInternal(f);
        }

        public void SetFrame(float f)
        {
            _held = 0f;
            _dir = f >= endFrame ? -1 : 1;
            SetFrameInternal(Mathf.Clamp(f, startFrame, endFrame));
        }

        void SetFrameInternal(float f)
        {
            Frame = f;
            Version++;
        }

        public void TogglePlay() => Playing = !Playing;
        public void Stop() { Playing = false; SetFrame(startFrame); }

        public int FrameInt => Mathf.RoundToInt(Frame);
    }
}
