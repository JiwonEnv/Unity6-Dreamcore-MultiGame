#if UNITY_EDITOR
using NUnit.Framework;

namespace DreamMovers.Tests
{
    /// <summary>Around all tests: every dream is an ordinary one, so their numbers do not depend on the weather and quirks its seed draws.</summary>
    [SetUpFixture]
    public class DMOrdinaryDreams
    {
        public const string None = "none";

        [OneTimeSetUp]
        public void Begin() => DMDreamWeatherSet.Forced = DMQuirkSet.Forced = None;

        [OneTimeTearDown]
        public void End() => DMDreamWeatherSet.Forced = DMQuirkSet.Forced = null;
    }
}
#endif
