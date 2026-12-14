using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pipeline
{
    /// <summary>
    /// I: insert a keyframe. Records the object's current position at the timeline's current frame.
    /// With keys, the object follows the timeline whenever the frame changes (eased between keys,
    /// like Blender's default Bézier interpolation); posing it without keying is lost on the next
    /// frame change, exactly as in Blender. (Onion-skin ghosts of the keys were removed in v0.32 with
    /// the other see-through guides; Slot.ShowGuides brings them back for debugging.)
    /// </summary>
    [RequireComponent(typeof(Grabbable))]
    public class Animated : Selectable
    {
        public Material onionMaterial;
        [Tooltip("Comes keyed at the first frame in its starting pose, and that key can't be replaced (TongLin, PLAYTEST #13).")]
        public bool pinStart;

        readonly SortedList<int, Vector3> _keys = new SortedList<int, Vector3>();
        readonly Dictionary<int, GameObject> _onion = new Dictionary<int, GameObject>();
        Grabbable _grab;
        int _seenVersion = -1;

        public override Op Operation => Op.Keyframe;
        public override bool IsModal => false;
        public IReadOnlyList<int> Frames => _keys.Keys.ToList();
        public bool TryGetKey(int frame, out Vector3 p) => _keys.TryGetValue(frame, out p);
        public int KeyCount => _keys.Count;

        void Awake() => _grab = GetComponent<Grabbable>();

        // A pinned first key (the Animation lift): "go to start" always brings it back down, so a wrong
        // or missing key can't leave it up at the shelf with Polly stranded below.
        Vector3 _pinnedPose;
        bool _pinned;

        void Start()
        {
            if (!pinStart || Timeline.Current == null) return;
            _pinnedPose = _grab.Position;
            _pinned = true;
            Pin();
        }

        void Pin()
        {
            if (!_pinned) return;
            _keys[Timeline.Current.startFrame] = _pinnedPose;
            ShowOnion(Timeline.Current.startFrame, _pinnedPose);
            _seenVersion = -1;
        }

        public override Vector3 Anchor => _grab.Anchor;
        public override bool CanSelect(Avatar a) => base.CanSelect(a) && Timeline.Current != null && _grab.Operator == null;

        protected override void UseInstant(Avatar a) => InsertKey(Timeline.Current.FrameInt);

        public void InsertKey(int frame)
        {
            if (_pinned && frame == Timeline.Current.startFrame)
            {
                Stage.Current?.Report("Already keyed at frame 1: pose it and key it at frame 48");
                Sfx.Play(Sfx.Cue.Denied);
                return;
            }
            _keys[frame] = _grab.Position;
            ShowOnion(frame, _grab.Position);
            Stage.Current?.Report($"Inserted keyframe at frame {frame}");
        }

        /// <summary>Sets a key to an exact pose (used when a deliverable snaps the animation).</summary>
        public void InsertKeyAt(int frame, Vector3 p)
        {
            _keys[frame] = p;
            ShowOnion(frame, p);
            _seenVersion = -1;
        }

        void ShowOnion(int frame, Vector3 p)
        {
            if (_onion.TryGetValue(frame, out var old)) Destroy(old);
            if (!Slot.ShowGuides) { _onion.Remove(frame); return; }
            var src = GetComponentInChildren<MeshFilter>();
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = $"Onion_{name}_f{frame}";
            Destroy(g.GetComponent<Collider>());
            g.transform.position = p;
            g.transform.localScale = src != null ? src.transform.lossyScale * 1.02f : transform.lossyScale;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = onionMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", Palette.WithAlpha(frame <= 24 ? Palette.OnionFirst : Palette.OnionLast, 0.3f));
            r.SetPropertyBlock(mpb);
            _onion[frame] = g;
        }

        void FixedUpdate()
        {
            var tl = Timeline.Current;
            if (tl == null || _keys.Count == 0 || _grab.Operator != null) return;
            if (tl.Version == _seenVersion) return;
            _seenVersion = tl.Version;
            _grab.ForcePosition(Sample(tl.Frame));
        }

        public Vector3 Sample(float frame)
        {
            var frames = _keys.Keys;
            if (frame <= frames[0]) return _keys.Values[0];
            if (frame >= frames[frames.Count - 1]) return _keys.Values[frames.Count - 1];
            for (int i = 0; i < frames.Count - 1; i++)
            {
                if (frame > frames[i + 1]) continue;
                float t = Mathf.InverseLerp(frames[i], frames[i + 1], frame);
                return Vector3.Lerp(_keys.Values[i], _keys.Values[i + 1], Mathf.SmoothStep(0f, 1f, t));
            }
            return _keys.Values[frames.Count - 1];
        }

        public override string Readout => "Insert keyframe";

        public override object Capture() => _keys.ToList();
        public override void Restore(object state)
        {
            var list = (List<KeyValuePair<int, Vector3>>)state;
            foreach (var g in _onion.Values) if (g != null) Destroy(g);
            _onion.Clear();
            _keys.Clear();
            foreach (var kv in list) { _keys[kv.Key] = kv.Value; ShowOnion(kv.Key, kv.Value); }
            Pin();   // an autosave taken before Start doesn't have the pinned key yet
            _seenVersion = -1;
        }
    }
}
