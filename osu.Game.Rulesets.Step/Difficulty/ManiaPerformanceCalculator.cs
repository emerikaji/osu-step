// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.Step.Mods;
using osu.Game.Scoring;

namespace osu.Game.Rulesets.Step.Difficulty
{
    public class ManiaPerformanceCalculator : PerformanceCalculator
    {
        private int countPerfect;
        private int countGreat;
        private int countGood;
        private int countOk;
        private int countMeh;
        private int countMiss;
        private double scoreAccuracy;

        public ManiaPerformanceCalculator()
            : base(new StepRuleset())
        {
        }

        protected override PerformanceAttributes CreatePerformanceAttributes(IScoreInfo score, Mod[] mods, DifficultyAttributes attributes)
        {
            var maniaAttributes = attributes as ManiaDifficultyAttributes
                                  ?? throw new ArgumentException($"Expected {nameof(ManiaDifficultyAttributes)}, got {attributes.GetType().Name}.", nameof(attributes));

            var stats = score.Statistics ?? new Dictionary<HitResult, int>();

            int perfect = stats.GetValueOrDefault(HitResult.Perfect);
            int great = stats.GetValueOrDefault(HitResult.Great);
            int good = stats.GetValueOrDefault(HitResult.Good);
            int ok = stats.GetValueOrDefault(HitResult.Ok);
            int meh = stats.GetValueOrDefault(HitResult.Meh);
            int miss = Math.Max(0, stats.GetValueOrDefault(HitResult.Miss));

            // Prefer local values (or pass them explicitly) instead of mutating shared fields.
            countPerfect = perfect;
            countGreat = great;
            countGood = good;
            countOk = ok;
            countMeh = meh;
            countMiss = miss;
            scoreAccuracy = Math.Clamp(calculateCustomAccuracy(), 0, 1);

            double multiplier = 1.0;

            if (mods.Any(m => m is ManiaModNoFail or ModNoFail))
                multiplier *= 0.75;
            if (mods.Any(m => m is ManiaModEasy or ModEasy))
                multiplier *= 0.5;

            double difficultyValue = computeDifficultyValue(maniaAttributes);
            double totalValue = difficultyValue * multiplier;

            return new ManiaPerformanceAttributes
            {
                Difficulty = difficultyValue,
                Total = totalValue,
            };
        }

        private double computeDifficultyValue(ManiaDifficultyAttributes attributes)
        {
            double difficultyValue = 8.0 * Math.Pow(Math.Max(attributes.StarRating - 0.15, 0.05), 2.2) // Star rating to pp curve
                                         * Math.Max(0, 5 * scoreAccuracy - 4) // From 80% accuracy, 1/20th of total pp is awarded per additional 1% accuracy
                                         * (1 + 0.1 * Math.Min(1, totalHits / 1500)); // Length bonus, capped at 1500 notes

            return difficultyValue;
        }

        private double totalHits => countPerfect + countOk + countGreat + countGood + countMeh + countMiss;

        /// <summary>
        /// Accuracy used to weight judgements independently from the score's actual accuracy.
        /// </summary>
        private double calculateCustomAccuracy()
        {
            if (totalHits == 0)
                return 0;

            return (countPerfect * 320 + countGreat * 300 + countGood * 200 + countOk * 100 + countMeh * 50) / (totalHits * 320);
        }
    }
}
