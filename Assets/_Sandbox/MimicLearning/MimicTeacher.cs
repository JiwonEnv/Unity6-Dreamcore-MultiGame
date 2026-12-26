using UnityEngine;

namespace DreamMovers.Sandbox
{
    /// <summary>
    /// Stands in for a player until real recordings exist: walks to places, stops to look left and right, runs when it is
    /// far. What it has in mind (where to, how long still) the net never gets to see, as with a real person.
    /// </summary>
    public class MimicTeacher
    {
        readonly System.Random random;
        Vector2 goal;
        bool hasGoal;
        bool hurried;
        float stillFor;
        float stuckFor;
        Vector2 lastAt;
        float lookFor;
        int lookTo;

        public MimicTeacher(System.Random random) => this.random = random;

        float Between(float low, float high) => low + (float)random.NextDouble() * (high - low);

        /// <summary>People walk to what they can see. Anywhere, if it is too cramped to see far.</summary>
        Vector2 PlaceInSight(MimicRoom room, Vector2 at)
        {
            Vector2 place = room.FreePlace(random);
            for (int i = 0; i < 40; i++)
            {
                Vector2 to = place - at;
                float yaw = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
                Vector2 side = MimicRoom.Direction(yaw + 90f) * 0.35f;
                if (to.magnitude > 1.5f && room.Distance(at + side, yaw) > to.magnitude && room.Distance(at - side, yaw) > to.magnitude)
                {
                    return place;
                }
                place = room.FreePlace(random);
            }
            return place;
        }

        public MimicStep Decide(MimicRoom room, Vector2 at, float yaw)
        {
            if (stillFor > 0f)
            {
                stillFor -= MimicStep.Seconds;
                lookFor -= MimicStep.Seconds;
                if (lookFor <= 0f)
                {
                    lookFor = Between(0.3f, 0.9f);
                    // Looks somewhere, rests there, looks somewhere else.
                    lookTo = lookTo != 3 ? 3 : random.Next(2) == 0 ? 1 : 5;
                }
                return new MimicStep(0, lookTo);
            }
            if (!hasGoal || (goal - at).magnitude < 0.6f)
            {
                hasGoal = true;
                goal = PlaceInSight(room, at);
                hurried = random.NextDouble() < 0.25;
                stillFor = random.NextDouble() < 0.6 ? Between(0.8f, 3.5f) : 0f;
                lookFor = Between(0.2f, 0.6f);
                lookTo = 3;
            }
            Vector2 to = goal - at;
            float off = Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg);
            // Held up at a corner: thinks of somewhere else.
            stuckFor = (at - lastAt).magnitude < 0.05f && Mathf.Abs(off) < 30f ? stuckFor + MimicStep.Seconds : 0f;
            lastAt = at;
            if (stuckFor > 0.3f)
            {
                hasGoal = false;
            }
            MimicStep turn = MimicStep.Closest(0f, Mathf.Clamp(off * 4f, -240f, 240f));
            return new MimicStep(Mathf.Abs(off) > 100f ? 0 : hurried ? 2 : 1, turn.Turn);
        }
    }
}
