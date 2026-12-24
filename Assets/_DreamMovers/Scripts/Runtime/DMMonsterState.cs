namespace DreamMovers
{
    public enum DMMonsterState : byte
    {
        Idle,
        Patrol,
        /// <summary>Saw a doll and is going after it.</summary>
        Chase,
        /// <summary>Rushing toward a noise.</summary>
        Charge,
        /// <summary>At the last known spot, looking around.</summary>
        Search,
        /// <summary>Heading back to its patrol or post.</summary>
        Return,
        /// <summary>Heard something faint: stands and turns toward it (a second one soon after sends it charging).</summary>
        Alert,
        /// <summary>Thinks it saw something: stops, stares, walks over slowly to check.</summary>
        Suspicious,
        /// <summary>Nearly sure someone is there: looks through the place, quicker to notice.</summary>
        Wary
    }
}
