namespace SearchQualityConsoleApp
{
    public static class Metrics
    {
        /// <summary>The share of the good candidates that appear in the first <paramref name="top"/> results.</summary>
        public static double FoundInTop(IReadOnlyList<int> results, IReadOnlyCollection<int> good, int top) =>
            good.Count == 0 ? 0 : (double)results.Take(top).Intersect(good).Count() / good.Count;

        /// <summary>
        /// The chance that a good candidate is ranked above another one. 0.5 is a coin toss, 1 is a perfect order.
        /// </summary>
        public static double? Separation(IReadOnlyList<int> ranked, IReadOnlySet<int> good)
        {
            long wins = 0, pairs = 0;
            int goodSoFar = 0;

            foreach (var id in ranked)
            {
                if (good.Contains(id))
                {
                    goodSoFar++;
                }
                else
                {
                    wins += goodSoFar;
                    pairs++;
                }
            }

            pairs *= goodSoFar;
            return pairs == 0 ? null : (double)wins / pairs;
        }

        /// <summary>Like <see cref="Separation"/>, for scores. Equal scores count as half.</summary>
        public static double? SeparationByScore(IReadOnlyCollection<double> good, IReadOnlyCollection<double> others) =>
            good.Count == 0 || others.Count == 0 ? null
                : good.Average(g => others.Average(o => g > o ? 1.0 : g == o ? 0.5 : 0.0));

        /// <summary>The 95% range of the mean, from resampling the positions. The fixed seed gives the same range each run.</summary>
        public static (double Low, double High) MeanRange(IReadOnlyList<double> values, int rounds = 5000)
        {
            if (values.Count == 0) return (0, 0);

            var random = new Random(1);
            var means = new double[rounds];

            for (int r = 0; r < rounds; r++)
            {
                double sum = 0;
                for (int i = 0; i < values.Count; i++)
                    sum += values[random.Next(values.Count)];
                means[r] = sum / values.Count;
            }

            Array.Sort(means);
            return (means[(int)(rounds * 0.025)], means[(int)(rounds * 0.975)]);
        }
    }
}
