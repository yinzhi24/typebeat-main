using System;
using System.Collections.Generic;
using System.Linq;
using typebeat.Game.Rulesets.TypeBeat.Beatmaps;

namespace typebeat.Game.Rulesets.TypeBeat.Gameplay
{
    internal readonly record struct VocalNote(int Line, int Index, double Time);

    internal sealed class KaraokeSession
    {
        public const double WINDOW = 160;
        public const double CLEAR = 0.80;
        public const char PULSE = '~';
        private readonly VocalNote[] notes;
        private readonly double?[] hits;
        private int next;
        private readonly double[][] targets;
        public int[] Remaining { get; }
        public double Gauge { get; private set; }
        public bool Cleared => Gauge >= CLEAR - 1e-9;
        public int Total => notes.Length;
        public int Judged => next;
        public double? NextTime => next < notes.Length ? notes[next].Time : null;

        public KaraokeSession(IReadOnlyList<LyricLine> lines)
        {
            targets = lines.Select(Targets).ToArray();
            notes = targets.SelectMany((line, i) => line.Select((t, j) => new VocalNote(i, j, t))).OrderBy(n => n.Time).ToArray();
            Remaining = new int[lines.Count];
            hits = new double?[notes.Length];
            Reset();
        }

        public double NextBoundary(VocalNote note)
            => note.Index + 1 < targets[note.Line].Length ? targets[note.Line][note.Index + 1] : double.PositiveInfinity;

        public (double Start, double End) Range(int line, int index)
            => (targets[line][index], NextBoundary(new VocalNote(line, index, targets[line][index])));

        public void Reset()
        {
            next = 0;
            Gauge = 0;
            Array.Clear(hits);
            Array.Clear(Remaining);
            foreach (var note in notes) Remaining[note.Line]++;
        }

        // Share the authored clock across display scripts, difficulty and nested hit objects.
        public static double[] Targets(LyricLine line)
        {
            var starts = line.Units.Where(u => !string.IsNullOrWhiteSpace(u.Text))
                             .SelectMany(u => u.SyllableBoundaries.Where(t => t > u.StartTime && t < u.EndTime).Prepend(u.StartTime))
                             .Concat(line.UnromanisedWords.Select(w => w.StartTime)).Distinct().Order().ToArray();
            return starts.Length > 0 ? starts : new[] { line.StartTime };
        }

        public bool Onset(double time)
        {
            int best = -1;
            double distance = WINDOW;
            for (int i = next; i < notes.Length && notes[i].Time <= time + WINDOW; i++)
            {
                double d = Math.Abs(time - notes[i].Time);
                if (d <= distance && !hits[i].HasValue)
                {
                    best = i;
                    distance = d;
                }
            }
            if (best < 0) return false;
            hits[best] = time - notes[best].Time;
            return true;
        }

        public void Advance(double time, Action<VocalNote, JudgementType, double> judge)
        {
            while (next < notes.Length)
            {
                var note = notes[next];
                if (!hits[next].HasValue && time <= note.Time + WINDOW) break;
                double delta = hits[next++] ?? WINDOW + 1;
                var tier = Math.Abs(delta) switch
                {
                    <= 45 => JudgementType.Great,
                    <= 90 => JudgementType.Ok,
                    <= WINDOW => JudgementType.Meh,
                    _ => JudgementType.Miss,
                };
                double weight = tier switch
                {
                    JudgementType.Great => 1.25,
                    JudgementType.Ok => 1.0,
                    JudgementType.Meh => 0.5,
                    _ => -0.75,
                };
                Gauge = Math.Clamp(Gauge + weight / Total, 0, 1);
                Remaining[note.Line]--;
                judge(note, tier, delta);
            }
        }

        // osu!-style decaying strain, 400ms section peaks, descending weighted sum.
        // The vocal workload depends on onset spacing and changes in subdivision.
        public static double Stars(IEnumerable<double> starts, double rate)
        {
            var peaks = new List<double>();
            double last = double.NaN, previousGap = 0, strain = 0, peak = 0, end = 0;
            foreach (double t in starts.Order().Select(t => t / Math.Max(0.01, rate)))
            {
                if (!double.IsFinite(t)) continue;
                if (double.IsNaN(last))
                {
                    last = t;
                    end = t + 400;
                    peak = strain = 1;
                    continue;
                }
                if (t > end)
                {
                    peaks.Add(peak);
                    end += 400 * Math.Ceiling((t - end) / 400);
                    peak = 0;
                }
                double gap = Math.Max(60, t - last);
                double variation = previousGap == 0 ? 0 : Math.Min(1, Math.Abs(Math.Log2(gap / previousGap)));
                strain = strain * Math.Pow(0.25, gap / 1000) + (1 + 0.35 * variation) * Math.Min(5, 350 / gap);
                peak = Math.Max(peak, strain);
                previousGap = gap;
                last = t;
            }
            peaks.Add(peak);
            return 0.48 * Math.Sqrt(peaks.OrderDescending().Select((p, i) => p * Math.Pow(0.9, i)).Sum());
        }
    }
}
