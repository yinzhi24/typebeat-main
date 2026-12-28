using System;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using typebeat.Game.Rulesets.TypeBeat.Gameplay;

namespace typebeat.Game.Rulesets.TypeBeat.UI
{
    internal partial class PerformanceModHud : SpriteText
    {
        private readonly TypingEngine engine;

        public PerformanceModHud(TypingEngine engine)
        {
            this.engine = engine;
            Anchor = Origin = Anchor.TopCentre;
            Y = 82;
            Font = FontUsage.Default.With(size: 22);
            Shadow = true;
            Text = "TW";
        }

        protected override void Update()
        {
            base.Update();
            bool needsEnter = engine.ManualNewlines && engine.IsLineComplete && engine.ActiveLineIndex + 1 < engine.Lines.Count;
            string prompt = needsEnter ? "Press Enter" : "No corrections";
            var remaining = engine.TimeLeft(Time.Current, Clock.Rate);
            Text = remaining.HasValue ? $"TW   {prompt}   {Math.Max(0, remaining.Value) / 1000:0.0}s" : $"TW   {prompt}";
        }
    }
}
