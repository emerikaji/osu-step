using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Audio;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Legacy;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Legacy;
using osu.Game.Rulesets.Objects.Types;
using osu.Game.Rulesets.Step.Objects;
using osu.Game.Utils;

namespace osu.Game.Rulesets.Step.Beatmaps.Patterns.Legacy
{
    /// <summary>
    /// A simple generator which, for any object, if the hitobject has an end time
    /// it becomes a <see cref="HoldNote"/> or otherwise a <see cref="Note"/>.
    /// </summary>
    internal class PassThroughPatternGenerator : LegacyPatternGenerator
    {
        private const string mine_sample_suffix = "2";
        private const string roll_sample_suffix = "3";

        public PassThroughPatternGenerator(LegacyRandom random, HitObject hitObject, IBeatmap beatmap, int totalColumns, Pattern previousPattern)
            : base(random, hitObject, beatmap, previousPattern, totalColumns)
        {
        }

        private static bool isMineSample(HitSampleInfo s) =>
            string.Equals(s.Suffix, mine_sample_suffix, StringComparison.OrdinalIgnoreCase);

        private static bool isRollSample(HitSampleInfo s) =>
            string.Equals(s.Suffix, roll_sample_suffix, StringComparison.OrdinalIgnoreCase);

        public override IEnumerable<Pattern> Generate()
        {
            var positionData = HitObject as IHasXPosition;
            int column = GetColumn(positionData?.X ?? 0);

            var pattern = new Pattern();

            bool isMine = HitObject.Samples.Any(isMineSample);
            bool isRoll = HitObject.Samples.Any(isRollSample);

            var cleanSamples = HitObject.Samples
                                        .Select(s => s is HitSampleInfo h && (isMineSample(h) || isRollSample(h))
                                            ? h.With(newSuffix: (string?)null)
                                            : s)
                                        .ToList();

            if (HitObject is IHasDuration endTimeData)
            {
                if (isRoll)
                {
                    pattern.Add(new RollNote
                    {
                        StartTime = HitObject.StartTime,
                        Duration = endTimeData.Duration,
                        Column = column,
                        Samples = cleanSamples,
                        NodeSamples = (HitObject as IHasRepeats)?.NodeSamples ?? HoldNote.CreateDefaultNodeSamples(HitObject)
                    });
                }
                else
                {
                    bool playSlidingSamples = (HitObject is IHasLegacyHitObjectType hasType && hasType.LegacyType == LegacyHitObjectType.Slider) || HitObject is IHasPath;

                    pattern.Add(new HoldNote
                    {
                        StartTime = HitObject.StartTime,
                        Duration = endTimeData.Duration,
                        Column = column,
                        Samples = cleanSamples,
                        PlaySlidingSamples = playSlidingSamples,
                        NodeSamples = (HitObject as IHasRepeats)?.NodeSamples ?? HoldNote.CreateDefaultNodeSamples(HitObject)
                    });
                }
            }
            else if (isMine)
            {
                pattern.Add(new MineNote
                {
                    StartTime = HitObject.StartTime,
                    Column = column,
                });
            }
            else
            {
                pattern.Add(new Note
                {
                    StartTime = HitObject.StartTime,
                    Samples = cleanSamples,
                    Column = column
                });
            }

            yield return pattern;
        }
    }
}
