using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pipeline.Tests
{
    /// <summary>Shared helpers: load a department, place artists, drive sticks and buttons.</summary>
    public static class TestRig
    {
        public static Stage Level => Stage.Current;
        public static Avatar Polly => Level.Avatars[0];
        public static Avatar Rick => Level.Avatars[1];
        public static ToolBelt Belt(Avatar a) => a.GetComponent<ToolBelt>();
        public static float Feet(Avatar a) => a.Feet.y;

        public static T Find<T>(string name) where T : Component
        {
            var go = GameObject.Find(name);
            Assert.IsNotNull(go, $"no object named {name}");
            var c = go.GetComponent<T>();
            Assert.IsNotNull(c, $"{name} has no {typeof(T).Name}");
            return c;
        }

        public static Slot SlotNamed(string label) =>
            Object.FindObjectsByType<Slot>(FindObjectsSortMode.None).First(s => s.label == label);

        public static IEnumerator Load(string scene, bool treats = false, bool glitches = false)
        {
            Progress.Prefix = "PipelineTest."; // tests never touch a player's saved progress
            Time.timeScale = 1f;
            Kitten.Enabled = false; // puzzle tests run without visits; KittenTests switch it back on
            Treat.Enabled = treats; // treat pickups would change the status messages puzzle tests read
            Glitch.Enabled = glitches; // same for glitch fixes (and act next to one would fix it)
            ShotCamera.RoomIntros = false; // framing must not depend on when a room was entered
            SceneManager.LoadScene(scene);
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.IsNotNull(Level, $"{scene} has no Stage");
            Assert.AreEqual(Artist.Polly, Polly.artist);
            Assert.AreEqual(Artist.Rick, Rick.artist);
            yield return new WaitForSeconds(0.2f);
        }

        public static void Put(Avatar a, float x, float floorTop, float z, float faceYaw = 0f)
        {
            a.Revert(new Vector3(x, floorTop + a.HalfHeight + 0.02f, z));
            a.Body.rotation = Quaternion.Euler(0, faceYaw, 0);
            a.transform.rotation = a.Body.rotation;
        }

        public static IEnumerator Act(Avatar a)
        {
            a.ScriptAct = true;
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            a.ScriptAct = false;
            yield return null;
            yield return new WaitForFixedUpdate();
        }

        public static IEnumerator Cancel(Avatar a)
        {
            a.ScriptJump = true;
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            a.ScriptJump = false;
            yield return new WaitForFixedUpdate();
        }

        /// <summary>Holds the stick for some seconds; optionally keeps tapping jump.</summary>
        public static IEnumerator Hold(Avatar a, Vector2 stick, float seconds, float jumpEvery = 0f, float jumpAt = -1f)
        {
            a.ScriptMove = stick;
            float t = 0f;
            while (t < seconds)
            {
                bool jump = jumpEvery > 0f && Mathf.Repeat(t, jumpEvery) < jumpEvery * 0.5f;
                jump |= jumpAt >= 0f && t >= jumpAt && t < jumpAt + 0.35f;
                a.ScriptJump = jump;
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
            }
            a.ScriptMove = Vector2.zero;
            a.ScriptJump = false;
            yield return new WaitForFixedUpdate();
        }

        /// <summary>Holds a world-space direction (converted through the live camera each step).</summary>
        public static IEnumerator Go(Avatar a, Vector3 worldDir, float seconds, float jumpAt = -1f, float jumpEvery = 0f,
                                     System.Func<bool> until = null)
        {
            float t = 0f;
            while (t < seconds && (until == null || !until()))
            {
                var cam = Camera.main.transform;
                Vector3 f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
                Vector3 r = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
                a.ScriptMove = new Vector2(Vector3.Dot(worldDir, r), Vector3.Dot(worldDir, f));
                bool jump = jumpEvery > 0f && Mathf.Repeat(t, jumpEvery) < jumpEvery * 0.5f;
                jump |= jumpAt >= 0f && t >= jumpAt && t < jumpAt + 0.35f;
                a.ScriptJump = jump;
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
            }
            a.ScriptMove = Vector2.zero;
            a.ScriptJump = false;
            yield return new WaitForFixedUpdate();
        }

        /// <summary>One jump: place the artist, run and jump in a world direction, then let them land.</summary>
        public static IEnumerator Leap(Avatar a, Vector3 from, Vector3 dir, float run)
        {
            a.Revert(from + Vector3.up * (a.HalfHeight + 0.02f));
            yield return new WaitForSeconds(0.15f);
            yield return Go(a, dir, run, jumpAt: 0.02f);
            yield return new WaitForSeconds(0.35f);
        }

        /// <summary>Starts an operation on whatever the artist targets, drives it, then confirms.</summary>
        public static IEnumerator Operate(Avatar a, Vector2 stick, float seconds)
        {
            yield return Act(a);
            Assert.IsNotNull(Belt(a).Active, $"{a.artist} did not start an operation (target: {Belt(a).Target})");
            // A part that reaches its target locks there and ends the operation by itself (v0.32).
            a.ScriptMove = stick;
            for (float t = 0f; t < seconds && Belt(a).Active != null; t += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
            a.ScriptMove = Vector2.zero;
            yield return new WaitForFixedUpdate();
            yield return ConfirmIfActive(a);
            Assert.IsNull(Belt(a).Active, "operation should be confirmed");
        }

        /// <summary>Confirms the running operation, unless the part already locked in place and ended it.</summary>
        public static IEnumerator ConfirmIfActive(Avatar a)
        {
            if (Belt(a).Active != null) yield return Act(a);
        }

        /// <summary>While an operation runs, steer in a world direction until <paramref name="until"/> holds.</summary>
        public static IEnumerator DriveUntil(Avatar a, Vector3 worldDir, System.Func<bool> until, float timeout = 8f)
        {
            float t = 0f;
            while (!until() && t < timeout && Belt(a).Active != null)   // stops when a part locks on arrival
            {
                var cam = Camera.main.transform;
                Vector3 f = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
                Vector3 r = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
                a.ScriptMove = worldDir == Vector3.up ? Vector2.up : worldDir == Vector3.down ? Vector2.down
                             : new Vector2(Vector3.Dot(worldDir, r), Vector3.Dot(worldDir, f));
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
            }
            a.ScriptMove = Vector2.zero;
            yield return new WaitForFixedUpdate();
        }

        /// <summary>Waits until the artist is standing on something again (or falls out of the level).</summary>
        public static IEnumerator Land(Avatar a, float timeout = 2.5f)
        {
            float t = 0f;
            yield return new WaitForFixedUpdate();
            while (t < timeout && !(a.Grounded && Mathf.Abs(a.Body.linearVelocity.y) < 0.5f))
            { yield return new WaitForFixedUpdate(); t += Time.fixedDeltaTime; }
            yield return new WaitForFixedUpdate();
        }

        public static void Release()
        {
            if (Level == null) return;
            foreach (var a in Level.Avatars) { a.ScriptMove = null; a.ScriptJump = false; a.ScriptAct = false; }
        }
    }
}
