using System;

namespace EyesOnTheLight.Boat
{
    public enum RowingGrade { None, Perfect, Good, OffBeat }

    public readonly struct RowingJudgment
    {
        public readonly RowingGrade Grade;
        // The beat cycle containing the stroke, including repeats and off-beat strokes.
        public readonly int Beat;
        public readonly double Offset;
        public bool IsHit => Grade == RowingGrade.Perfect || Grade == RowingGrade.Good;
        public RowingJudgment(RowingGrade grade, int beat, double offset)
        { Grade = grade; Beat = beat; Offset = offset; }
    }

    /// <summary>Active-time beat clock, judgments and decaying drive. No Unity or input dependencies.</summary>
    public sealed class RhythmRowingModel
    {
        public const double DefaultInterval = 1.0;
        public const double LeadSeconds = 1.5;
        public const double PerfectWindow = 0.10;
        public const double GoodWindow = 0.22;
        public const double RingApproachSeconds = 0.9;
        public const double DriveDecayBeats = 3.0;
        public const double OffBeatDrive = 0.30;
        private const double Epsilon = 0.000001;
        private int nextBeat;
        private int lastStrokeCycle = int.MinValue;
        private double drive;
        public double Interval { get; }
        public double Elapsed { get; private set; }
        public int PerfectCount { get; private set; }
        public int GoodCount { get; private set; }
        public int OffBeatCount { get; private set; }
        public float Drive => (float)drive;
        public float StrokePower => Math.Min(BoatSpeedModel.MaxPower, Drive);
        // Cosine reaches full pull at exactly LeadSeconds + N * Interval.
        public float BeatPhase => (float)(((Elapsed - LeadSeconds) / Interval % 1d) * Math.PI * 2d);
        public double NextBeatTime => BeatTime(nextBeat);
        public RowingJudgment LastJudgment { get; private set; }
        public event Action<RowingJudgment> OnJudged;
        public event Action<int> OnBeat;

        public RhythmRowingModel(double interval = DefaultInterval)
        {
            if (!Finite(interval) || interval <= GoodWindow * 2d)
                throw new ArgumentOutOfRangeException(nameof(interval));
            Interval = interval;
        }

        public double BeatTime(int index) => LeadSeconds + index * Interval;

        public void Tick(double dt, bool rowingAllowed = true)
        {
            if (!rowingAllowed) { ClearDrive(); return; }
            if (!Finite(dt) || dt <= 0d) return;
            Elapsed += dt;
            drive *= Math.Exp(-dt / (DriveDecayBeats * Interval));
            if (drive < 0.00001d) drive = 0d;
            while (Elapsed + Epsilon >= BeatTime(nextBeat))
            {
                int beat = nextBeat++;
                OnBeat?.Invoke(beat);
            }
        }

        public RowingJudgment Stroke()
        {
            // Floor gives half-open cycles [beat - interval/2, beat + interval/2).
            // Negative cycles during the lead-in still provide gentle off-beat propulsion.
            int cycle = (int)Math.Floor((Elapsed - LeadSeconds) / Interval + 0.5d + 1e-10d);
            double offset = Elapsed - BeatTime(cycle);
            double error = Math.Abs(offset);
            bool firstStroke = cycle != lastStrokeCycle;
            lastStrokeCycle = cycle;
            RowingGrade grade = RowingGrade.OffBeat;
            if (firstStroke && cycle >= 0 && error <= GoodWindow + Epsilon)
                grade = error <= PerfectWindow + Epsilon ? RowingGrade.Perfect : RowingGrade.Good;
            return Judge(grade, cycle, offset);
        }

        public void ClearDrive() => drive = 0d;

        private RowingJudgment Judge(RowingGrade grade, int beat, double offset)
        {
            double impulse = OffBeatDrive;
            if (grade == RowingGrade.Perfect) { PerfectCount++; impulse = 1d; }
            else if (grade == RowingGrade.Good) { GoodCount++; impulse = 0.65d; }
            else OffBeatCount++;
            drive = Math.Max(drive, impulse);
            LastJudgment = new RowingJudgment(grade, beat, offset);
            OnJudged?.Invoke(LastJudgment);
            return LastJudgment;
        }

        public float RingScale
        {
            get
            {
                // Include the current beat at the exact boundary, before wrapping to the next approach.
                int index = Math.Max(0, (int)Math.Ceiling((Elapsed - LeadSeconds - Epsilon) / Interval));
                return RingScaleAt(BeatTime(index) - Elapsed);
            }
        }
        public static float RingScaleAt(double secondsUntilBeat) =>
            (float)(1d + 2d * Math.Max(0d, Math.Min(1d, secondsUntilBeat / RingApproachSeconds)));
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
