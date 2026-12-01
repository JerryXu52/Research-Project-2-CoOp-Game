using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Pipeline.Tests.TestRig;

namespace Pipeline.Tests
{
    /// <summary>
    /// The kitten: naps on parts (blocking them), rides on heads (slow, no jumping), and is shooed by
    /// walking up and pressing act. It must never lock a puzzle: it leaves by itself, never touches
    /// finished or operated parts, keeps out of the first room, and is always in the shot.
    /// </summary>
    public class KittenTests
    {
        [TearDown] public void TearDown() { Kitten.Enabled = false; Release(); }

        static Kitten K => Kitten.Current;

        static IEnumerator LoadWithKitten(string scene)
        {
            yield return Load(scene);
            Assert.IsNotNull(K, $"{scene} has no kitten");
            Kitten.Enabled = true;
            K.SetNextVisit(999f); // no surprise visits: each test starts the ones it needs
        }

        static IEnumerator Until(System.Func<bool> cond, float timeout, string what)
        {
            float t = 0f;
            while (!cond() && t < timeout) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(cond(), $"timed out waiting for: {what}");
        }

        static Room RoomNumber(int order) => Room.All.First(r => r.order == order);

        static void PutInRoom(int order)
        {
            var r = RoomNumber(order);
            foreach (var a in Level.Avatars) a.Revert(r.SpawnFor(a) + Vector3.up * (a.HalfHeight + 0.05f));
        }

        [UnityTest]
        public IEnumerator Nap_BlocksThePart_UntilShooed()
        {
            yield return LoadWithKitten("1_Modeling");
            var box = Find<Scalable>("BodyBox");
            Put(Polly, -3f, 0f, 16.4f);
            Put(Rick, 0f, 0f, 14f);
            yield return new WaitForSeconds(0.3f);

            K.StartNap(box);
            Assert.AreEqual(Kitten.State.Arriving, K.Mode);
            yield return Until(() => K.Mode == Kitten.State.Napping, 6f, "the kitten settles on the body box");
            Assert.IsFalse(box.CanSelect(Polly), "nobody can select a part the kitten sleeps on");
            Assert.IsTrue(Kitten.IsNappingOn(box));
            float napY = K.Position.y;
            Assert.Greater(napY, box.GetComponentInChildren<Collider>().bounds.max.y - 0.2f, "it sleeps on top of the part");

            // Act within reach of the part shoos the kitten instead of selecting anything.
            yield return Act(Polly);
            Assert.IsNull(Belt(Polly).Active, "the act press went to shooing, not to the box");
            Assert.AreEqual(Kitten.State.Leaving, K.Mode);
            Assert.AreEqual(1, K.Shoos);
            yield return Until(() => K.Mode == Kitten.State.Away, 4f, "the kitten scampers off");
            Assert.Greater(K.NextVisitIn, 10f, "a break follows a visit");

            // The part works again.
            yield return Operate(Polly, Vector2.up, 1.15f);
            Assert.AreEqual(2f, box.Factor, 0.01f);
        }

        [UnityTest]
        public IEnumerator Nap_EndsByItself()
        {
            yield return LoadWithKitten("1_Modeling");
            K.napTime = 1.5f;
            Put(Polly, -3f, 0f, 16.4f);
            Put(Rick, 0f, 0f, 14f);
            yield return new WaitForSeconds(0.3f);
            K.StartNap(Find<Scalable>("BodyBox"));
            yield return Until(() => K.Mode == Kitten.State.Napping, 6f, "napping");
            yield return Until(() => K.Mode == Kitten.State.Away, 6f, "bored, it leaves without being shooed");
            Assert.AreEqual(0, K.Shoos);
            Assert.IsTrue(Find<Scalable>("BodyBox").CanSelect(Polly));
        }

        [UnityTest]
        public IEnumerator Pounce_SlowsAndGrounds_OnlyThePartnerCanShoo()
        {
            yield return LoadWithKitten("2_Rigging");
            PutInRoom(1);
            yield return new WaitForSeconds(0.6f);
            yield return Land(Rick);

            // Free run for reference.
            Vector3 p0 = Rick.transform.position;
            yield return Go(Rick, Vector3.right, 0.8f);
            float free = Vector3.Distance(Flat(p0), Flat(Rick.transform.position));
            yield return new WaitForSeconds(0.3f);

            K.StartPounce(Rick);
            yield return Until(() => K.Mode == Kitten.State.Riding, 6f, "the kitten lands on Rick's head");
            Assert.AreEqual(K, Rick.Rider);

            // Slow...
            p0 = Rick.transform.position;
            yield return Go(Rick, Vector3.left, 0.8f);
            float ridden = Vector3.Distance(Flat(p0), Flat(Rick.transform.position));
            Assert.Less(ridden, free * 0.75f, $"ridden run {ridden:0.00} m vs free {free:0.00} m");
            // ...and no jumping.
            yield return Land(Rick);
            float floor = Feet(Rick);
            yield return Go(Rick, Vector3.zero, 0.5f, jumpAt: 0.02f);
            Assert.Less(Feet(Rick) - floor, 0.2f, "can't jump with a kitten on your head");

            // Rick can't shoo it himself.
            Polly.Revert(Rick.transform.position + new Vector3(8f, 0.3f, 0f));
            yield return Act(Rick);
            Assert.AreEqual(Kitten.State.Riding, K.Mode, "Rick can't reach the kitten on his own head");
            Assert.IsFalse(K.CanShoo(Rick));

            // Polly comes over and shoos it.
            Polly.Revert(Rick.transform.position + new Vector3(1.4f, 0.1f, 0f));
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(K.CanShoo(Polly));
            yield return Act(Polly);
            Assert.IsNull(Rick.Rider, "Rick is free");
            yield return Until(() => K.Mode == Kitten.State.Away, 4f, "gone");
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        [UnityTest]
        public IEnumerator Pounce_EndsByItself_AndWithAFall()
        {
            yield return LoadWithKitten("3_Animation");
            K.rideTime = 1.2f;
            PutInRoom(1);
            yield return new WaitForSeconds(0.6f);
            K.StartPounce(Polly);
            yield return Until(() => K.Mode == Kitten.State.Riding, 6f, "riding Polly");
            yield return Until(() => Polly.Rider == null, 4f, "bored, it hops off");

            K.rideTime = 30f;
            yield return Until(() => K.Mode == Kitten.State.Away, 4f, "gone");
            K.StartPounce(Polly);
            yield return Until(() => K.Mode == Kitten.State.Riding, 6f, "riding Polly again");
            Level.RevertAvatar(Polly);
            Assert.IsNull(Polly.Rider, "a fall shakes the kitten off");
            Assert.AreEqual(Kitten.State.Away, K.Mode);
        }

        [UnityTest]
        public IEnumerator Undo_SendsTheKittenAway()
        {
            yield return LoadWithKitten("1_Modeling");
            Put(Polly, -3f, 0f, 16.4f);
            Put(Rick, 0f, 0f, 14f);
            yield return new WaitForSeconds(0.3f);
            K.StartNap(Find<Scalable>("BodyBox"));
            yield return Until(() => K.Mode == Kitten.State.Napping, 6f, "napping");
            Level.Undo();
            Assert.AreEqual(Kitten.State.Away, K.Mode);
            Assert.IsTrue(Find<Scalable>("BodyBox").CanSelect(Polly));
        }

        [UnityTest]
        public IEnumerator LeavesWhenTheArtistsMoveOn()
        {
            yield return LoadWithKitten("1_Modeling");
            Put(Polly, -3f, 0f, 16.4f);
            Put(Rick, 0f, 0f, 14f);
            yield return new WaitForSeconds(0.3f);
            K.StartNap(Find<Scalable>("BodyBox"));
            yield return Until(() => K.Mode == Kitten.State.Napping, 6f, "napping");
            PutInRoom(2);
            yield return Until(() => K.Mode == Kitten.State.Away, 4f, "it doesn't follow the artists out of the room");
            Assert.AreEqual(0, K.Shoos);
        }

        [UnityTest]
        public IEnumerator NeverNapsOnFinishedOperatedOrStoodOnParts()
        {
            yield return LoadWithKitten("1_Modeling");
            var box = Find<Scalable>("BodyBox");
            Assert.IsTrue(Kitten.CanNapOn(box, Level));
            box.Locked = true;
            Assert.IsFalse(Kitten.CanNapOn(box, Level), "finished parts are left alone");
            box.Locked = false;
            Put(Polly, -3f, 0f, 16.4f);
            yield return new WaitForSeconds(0.3f);
            yield return Act(Polly);
            Assert.AreEqual(box, Belt(Polly).Active);
            Assert.IsFalse(Kitten.CanNapOn(box, Level), "a part being operated is left alone");
            yield return Cancel(Polly);
            // Standing on it.
            box.TrySet(2f);
            Put(Rick, -3f, 2f, 19.4f);
            yield return Land(Rick);
            Assert.IsFalse(Kitten.CanNapOn(box, Level), "a part an artist stands on is left alone");
            // Instant buttons are never napped on.
            foreach (var s in Selectable.All.Where(s => !s.IsModal))
                Assert.IsFalse(Kitten.CanNapOn(s, Level), $"{s.name} is an instant button");
        }

        [UnityTest]
        public IEnumerator Visits_WaitForTheGrace_AndSkipTheFirstRoom()
        {
            yield return LoadWithKitten("1_Modeling");
            // Room 0 (Head): the kitten never comes, however long you take.
            PutInRoom(0);
            yield return null;
            K.SetNextVisit(0.2f);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(Kitten.State.Away, K.Mode);
            Assert.AreEqual(0, K.Visits, "no visits in the first room");

            // Room 1 (Body): only after the grace period.
            K.roomGrace = 1.5f;
            PutInRoom(1);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(0, K.Visits, "not before the grace period is over");
            yield return Until(() => K.Visits > 0, 4f, "a visit after the grace period");
            Assert.IsTrue(K.Visible);
        }

        [UnityTest]
        public IEnumerator Camera_KeepsTheKittenAndBothArtistsInView()
        {
            yield return LoadWithKitten("1_Modeling");
            var cam = Camera.main;
            PutInRoom(1);
            yield return new WaitForSeconds(0.5f);
            K.StartNap(Find<Scalable>("BodyBox"));
            yield return Until(() => K.Mode == Kitten.State.Napping, 6f, "napping");
            yield return new WaitForSeconds(2.5f); // let the camera ease
            foreach (var p in new[] { K.Position, K.Position + Vector3.up * K.height * 0.7f, Polly.transform.position, Rick.transform.position })
            {
                Vector3 v = cam.WorldToViewportPoint(p);
                Assert.IsTrue(v.z > 0f && v.x > 0.01f && v.x < 0.99f && v.y > 0.05f && v.y < 0.95f, $"{p} is off-screen ({v})");
            }
        }

        [UnityTest]
        public IEnumerator Model_IsTheDarkGreyKitten_AtItsSize()
        {
            yield return LoadWithKitten("1_Modeling");
            Put(Polly, -3f, 0f, 16.4f);
            Put(Rick, 0f, 0f, 14f);
            yield return new WaitForSeconds(0.3f);
            K.StartNap(Find<Scalable>("BodyBox"));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(K.height, K.ModelHeight(), 0.15f, "fitted to its height");
            Assert.IsNotNull(K.transform.Find("KittenModel"));
            Assert.IsEmpty(K.GetComponentsInChildren<Collider>(), "the kitten never blocks paths, lights or sensors");
        }

        /// <summary>Every department after the tutorial has a kitten that leaves room 0 alone; the tutorial has none.</summary>
        [UnityTest]
        public IEnumerator EveryDepartmentHasAKitten_ExceptTheTutorial()
        {
            float lastGap = float.MaxValue;
            foreach (var scene in new[] { "1_Modeling", "2_Rigging", "3_Animation", "4_Lighting", "5_Rendering" })
            {
                yield return Load(scene);
                Assert.IsNotNull(Kitten.Current, $"{scene}: no kitten");
                Assert.IsFalse(Kitten.Current.rooms.Contains(0), $"{scene}: room 0 must be kitten-free");
                float gap = (Kitten.Current.cooldownMin + Kitten.Current.cooldownMax) * 0.5f;
                Assert.LessOrEqual(gap, lastGap, $"{scene}: visits should get more frequent through the game");
                lastGap = gap;
                Assert.AreEqual(scene != "1_Modeling", Kitten.Current.pounces, $"{scene}: pouncing starts after Modeling");
            }
            yield return Load("0_GettingStarted");
            Assert.IsNull(Kitten.Current, "the tutorial has no kitten");
        }

        /// <summary>
        /// Soak: frequent visits while the artists stand about in every kitten room of every department.
        /// Every visit must end (by itself) and it must never sit on a locked or operated part.
        /// </summary>
        [UnityTest]
        public IEnumerator Soak_EveryVisitEnds_NothingLocked()
        {
            foreach (var scene in new[] { "1_Modeling", "2_Rigging", "3_Animation", "4_Lighting", "5_Rendering" })
            {
                yield return LoadWithKitten(scene);
                K.napTime = 2f; K.rideTime = 1.5f;
                K.cooldownMin = 0.3f; K.cooldownMax = 0.6f; K.roomGrace = 0.3f;
                foreach (int room in K.rooms)
                {
                    PutInRoom(room);
                    K.SetNextVisit(0.3f);
                    int startVisits = K.Visits;
                    float t = 0f, visibleFor = 0f;
                    while (t < 9f)
                    {
                        t += Time.deltaTime;
                        visibleFor = K.Visible ? visibleFor + Time.deltaTime : 0f;
                        Assert.Less(visibleFor, 15f, $"{scene} room {room}: a visit that never ends");
                        if (K.NapOn != null)
                        {
                            Assert.IsFalse(K.NapOn.Locked, $"{scene}: napping on a finished part");
                            Assert.IsNull(K.NapOn.Operator, $"{scene}: napping on a part in use");
                        }
                        yield return null;
                    }
                    Assert.Greater(K.Visits, startVisits, $"{scene} room {room}: the kitten never came");
                }
            }
        }
    }
}
