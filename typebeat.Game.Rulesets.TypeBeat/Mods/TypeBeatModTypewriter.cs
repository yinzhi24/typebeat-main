using System;
using osu.Framework.Localisation;
using typebeat.Game.Rulesets.Mods;
using typebeat.Game.Rulesets.TypeBeat.Gameplay;

namespace typebeat.Game.Rulesets.TypeBeat.Mods
{
    public class TypeBeatModTypewriter : Mod, IApplicableToTypingEngine
    {
        public override string Name => "Typewriter";
        public override string Acronym => "TW";
        public override ModType Type => ModType.DifficultyIncrease;
        public override LocalisableString Description => "Let's go back to the good old days where you couldn't take back your mistakes!";
        public override bool Ranked => false;
#pragma warning disable CS0672
        public override double ScoreMultiplier => 1.04;
#pragma warning restore CS0672
        public override Type[] IncompatibleMods => new[]
        {
            // Gatekeeper rejects mistakes, while Typewriter permanently commits them.
            typeof(TypeBeatModGatekeeper),

            // Fletcher forces caret movement, conflicting with manual progression.
            typeof(TypeBeatModFletcher),

            // No Fail is intentionally disabled to preserve Typewriter's identity.
            typeof(TypeBeatModNoFail),

            // Adaptive playback conflicts with Typewriter's fixed deadline.
            typeof(TypeBeatModPuppeteer),

            // Autoplay results in a currently known but unsolved bug with Typewriter.
            // Specific said bug is that TW requires the enter key, but sometimes doesn't press it and results in a chain reaction resulting it to lose.
            // Will fix later
            typeof(TypeBeatModAutoplay),
        };

        public void ApplyToEngine(TypingEngine engine)
        {
            engine.Typewriter = true;
            engine.FletcherEnabled = true;
            engine.StrictSpaces = engine.WrongInputOnWordGaps = engine.AllowWrongInput = true;
            engine.ManualNewlines = true;
            engine.SpaceSkipsWord = engine.NewlineOnTypedLetter = engine.AnyOrderWithinWord = false;
        }
    }
}
