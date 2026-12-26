#if UNITY_EDITOR
using NUnit.Framework;

namespace DreamMovers.Tests
{
    /// <summary>Around all tests: every dream is an ordinary one, so their numbers do not depend on the weather, quirks and requests its seed draws.</summary>
    [SetUpFixture]
    public class DMOrdinaryDreams
    {
        public const string None = "none";

        [OneTimeSetUp]
        public void Begin() => DMDreamWeatherSet.Forced = DMQuirkSet.Forced = DMFavorSet.Forced = None;

        [OneTimeTearDown]
        public void End() => DMDreamWeatherSet.Forced = DMQuirkSet.Forced = DMFavorSet.Forced = null;
    }
}
#endif
