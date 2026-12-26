using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace DreamMovers.Sandbox
{
    /// <summary>The experiment itself: teach a net from somebody walking about, then let it walk in rooms it has never seen.</summary>
    public class MimicLearningTests
    {
        const int Rooms = 60;
        const int StepsEach = 600;

        static MimicRoom Room(System.Random random) => new MimicRoom(8f + (float)random.NextDouble() * 6f, 5, random);

        static MimicWalk Watch(int rooms, System.Random random)
        {
            var walk = new MimicWalk();
            for (int i = 0; i < rooms; i++)
            {
                var teacher = new MimicTeacher(random);
                MimicRoom room = Room(random);
                walk.Go(room, StepsEach, random, (_, at, yaw) => teacher.Decide(room, at, yaw));
            }
            return walk;
        }

        [Test, Timeout(300000)]
        public void LearnsToWalkLikeTheOneItWatched()
        {
            var random = new System.Random(5);
            MimicWalk watched = Watch(Rooms, random);
            var net = new MimicNet(MimicSenses.Size, 48, 1);
            MimicSchool.Report report = MimicSchool.Teach(net, watched.Inputs.ToArray(), watched.Steps.ToArray(), 12, 0.002f, 2);

            var learned = new MimicWalk();
            var untaught = new MimicWalk();
            var fresh = new MimicNet(MimicSenses.Size, 48, 3);
            for (int i = 0; i < 20; i++)
            {
                MimicRoom room = Room(random);
                learned.Go(room, StepsEach, random, (input, at, yaw) => net.Decide(input, random));
                untaught.Go(room, StepsEach, random, (input, at, yaw) => fresh.Decide(input, random));
            }
            MimicWalk again = Watch(20, random);

            var watch = Stopwatch.StartNew();
            const int Times = 20000;
            for (int i = 0; i < Times; i++)
            {
                net.Decide(watched.Inputs[i], random);
            }
            double micros = watch.Elapsed.TotalMilliseconds * 1000d / Times;
            UnityEngine.Debug.Log($"[Mimic] {watched.Minutes:0} minutes watched, {net.WeightCount} weights, taught in {report.Seconds:0.0} s, surprise {report.Before:0.00} -> {report.After:0.00}, {micros:0.0} us a decision\n"
                + $"[Mimic] watched  {watched}\n[Mimic] same one in new rooms {again}, turns unlike {again.TurnsUnlike(watched):0.00}\n"
                + $"[Mimic] learned  {learned}, turns unlike {learned.TurnsUnlike(watched):0.00}\n[Mimic] untaught {untaught}, turns unlike {untaught.TurnsUnlike(watched):0.00}");

            Assert.Less(report.After, report.Before * 0.5f, "it learned something");
            Assert.Less(learned.TurnsUnlike(watched), untaught.TurnsUnlike(watched) * 0.5f, "turns like the one it watched");
            Assert.Less(Mathf.Abs(learned.StillPart - watched.StillPart), 0.2f, "stands still about as much");
        }

        /// <summary>How much watching it takes: the same with fewer minutes.</summary>
        [Test, Timeout(300000)]
        public void MoreWatchingHelps([Values(2, 10, 60)] int minutes)
        {
            var random = new System.Random(9);
            MimicWalk watched = Watch(minutes, random);
            var net = new MimicNet(MimicSenses.Size, 48, 1);
            // As many rounds however little there is.
            MimicSchool.Teach(net, watched.Inputs.ToArray(), watched.Steps.ToArray(), Mathf.Max(8, 480 / minutes), 0.002f, 2);
            MimicWalk other = Watch(20, random);
            float surprise = 0f;
            for (int i = 0; i < other.Steps.Count; i++)
            {
                surprise += net.Surprise(other.Inputs[i], other.Steps[i]) / other.Steps.Count;
            }
            UnityEngine.Debug.Log($"[Mimic] {minutes} minutes: surprise in new rooms {surprise:0.00}");
            Assert.Less(surprise, 3f);
        }
    }
}
