namespace DreamMovers
{
    /// <summary>What a run's log tells of. The files carry the names: add new ones, but do not rename.</summary>
    public enum DMRunEvent
    {
        Start,
        /// <summary>A monster thinks it saw someone.</summary>
        Suspected,
        /// <summary>A monster turned toward a faint noise.</summary>
        Listened,
        /// <summary>A monster goes after someone it saw.</summary>
        Chase,
        /// <summary>A monster rushes toward a noise.</summary>
        Charge,
        /// <summary>The chase or the charge ended with someone caught.</summary>
        GotSomeone,
        /// <summary>It ended with nobody caught.</summary>
        GotNobody,
        /// <summary>After a long hunt the butler leaves everyone alone for a while.</summary>
        Rested,
        Caught,
        BackUp,
        HidIn,
        CameOut,
        Learned,
        Forgot,
        Delivered,
        Broke,
        EscapeOpen,
        End,
    }
}
