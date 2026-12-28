namespace DreamMovers
{
    /// <summary>
    /// Every moment that makes a sound. What it sounds like is in the sound list (<see cref="DMSoundList"/>).
    /// The numbers are saved in assets and sent over the network: add new ones, never renumber.
    /// </summary>
    public enum DMSoundCue : byte
    {
        None = 0,

        // Screens
        Click = 1,
        Hover = 2,

        // Dolls
        StepWalk = 10,
        StepRun = 11,
        Land = 12,
        Grab = 13,
        Caught = 14,
        Revived = 15,
        /// <summary>Taking hold of something heavy.</summary>
        LiftHeavy = 16,
        /// <summary>The thread creaks before it snaps.</summary>
        ThreadStrain = 17,
        ThreadSnap = 18,
        /// <summary>Someone points something out.</summary>
        Point = 19,

        // Things
        Bump = 20,
        Crack = 21,
        Break = 22,
        Banked = 23,
        WardrobeDoor = 24,
        Mop = 25,
        EquipmentUse = 26,
        CartRoll = 27,
        Decoy = 28,
        /// <summary>Something heavy bumps into things.</summary>
        BumpHeavy = 29,

        // Monsters
        ButlerStep = 30,
        ButlerBell = 31,
        HorseStep = 32,
        HorseRear = 33,
        Spotted = 34,
        Reach = 35,
        MonsterHurt = 36,
        MonsterDefeated = 37,

        // The round
        EscapeOpens = 41,
        Success = 42,
        Failure = 43,

        // The workshop
        Coins = 50,
        Repair = 51,

        // Music and room tone
        MusicMenu = 60,
        MusicWaitingRoom = 61,
        MusicWorkshop = 62,
        MusicDream = 63,
        /// <summary>Over the dream's music, while a monster is after someone near.</summary>
        MusicChase = 64,

        // Weapons
        WeaponSwing = 70,
        WeaponShot = 71,
        WeaponHit = 72,
        /// <summary>The rubber band creaks as it is drawn.</summary>
        SlingDraw = 73,
        /// <summary>Drawn all the way.</summary>
        SlingReady = 74,
        /// <summary>Something leaves a doll's hands.</summary>
        Thrown = 75,

        // Purifying
        Lullaby = 80,
        Purified = 81,
        FearBurst = 82,

        // What monsters let on
        /// <summary>It half noticed something.</summary>
        MonsterDoubt = 90,
        /// <summary>It stops looking.</summary>
        MonsterGiveUp = 91,
        HorseListen = 92,
        HorseWinded = 93,
        /// <summary>They caught on to a trick of the players.</summary>
        MonsterLearned = 94,

        // Antiques with a quirk
        /// <summary>Just before it acts.</summary>
        QuirkStir = 100,
        QuirkCry = 101,
        QuirkTug = 102,

        // Cleaning
        /// <summary>The last of a stain is gone.</summary>
        Cleaned = 110,
        /// <summary>A dirty mop is clean again.</summary>
        Rinsed = 111,
    }
}
