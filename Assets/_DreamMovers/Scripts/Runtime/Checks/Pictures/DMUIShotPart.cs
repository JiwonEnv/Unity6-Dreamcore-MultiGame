using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace DreamMovers
{
    /// <summary>One part of the picture run (<see cref="DMUIShots"/>).</summary>
    public abstract class DMUIShotPart
    {
        protected readonly DMUIShots shots;

        protected DMUIShotPart(DMUIShots shots) => this.shots = shots;

        protected IEnumerator Capture(string name) => shots.Capture(name);

        /// <summary>What a check of its own found.</summary>
        protected void Report(int found) => shots.Report(found);

        /// <summary>The ones with the most words, to see whether they fit.</summary>
        protected static DMFavor LongestFavor => DMGameState.Instance.Settings.favors.favors.OrderByDescending(f => f.Title.Length).First();
        protected static DMDreamWeather LongestWeather => Weathers.OrderByDescending(w => w.Line.Length).First();
        protected static List<DMDreamWeather> Weathers => DMGameState.Instance.Settings.weathers.weathers;

        protected static IEnumerator Tap(DMDollInput input)
        {
            DMDoll.Local.ScriptedInput = input;
            yield return null;
            DMDoll.Local.ScriptedInput = new DMDollInput();
            yield return null;
        }
    }
}
