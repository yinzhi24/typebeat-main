#nullable enable
using System;

namespace typebeat.Game.Rulesets.TypeBeat.Gameplay
{
    public sealed partial class TypingEngine
    {
        public const double TYPEWRITER_GRACE_MS = 5000;
        private double typewriterRate = 1;
        public bool Typewriter { get; internal set; }
        public bool AutoplayEnabled { get; internal set; }
        public double? AudioEndTime { get; set; }
        public bool ModFailed { get; private set; }
        public event Action? ModFailure;

        private void failMod()
        {
            if (ModFailed) return;
            ModFailed = true;
            raise(ModFailure);
        }

        internal double? TimeLeft(double time, double rate)
        {
            if (!Typewriter || AudioEndTime is not double end
                || isFinished || lines.Count == 0)
                return null;

            if (activeLineIndex == lines.Count - 1 && IsLineComplete)
                return null;

            double speed = sanitisedRate(rate);
            double lyricEnd = lines[^1].SweepEndTime;

            double deadline = Math.Max(
                end,
                lyricEnd + TYPEWRITER_GRACE_MS * speed
            );

            return (deadline - time) / speed;
        }

        private bool typewriterExpired(double time, double rate)
        {
            typewriterRate = sanitisedRate(rate);
            if (TimeLeft(time, typewriterRate) is <= 0)
                failMod();
            return ModFailed;
        }
    }
}
