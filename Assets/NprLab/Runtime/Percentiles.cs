using System;
using System.Collections.Generic;

namespace NprLab
{
    [Serializable]
    public struct Distribution
    {
        public int samples;
        public double median, p95, p99, max;

        /// <summary>Nearest-rank percentiles; ignores non-positive samples, which mean "not measured".</summary>
        public static Distribution From(List<double> values)
        {
            var v = new List<double>(values.Count);
            foreach (double x in values) if (x > 0) v.Add(x);
            var d = new Distribution { samples = v.Count };
            if (v.Count == 0) return d;
            v.Sort();
            d.median = Rank(v, 0.50); d.p95 = Rank(v, 0.95); d.p99 = Rank(v, 0.99); d.max = v[v.Count - 1];
            return d;
        }

        static double Rank(List<double> sorted, double q)
        {
            int i = (int)Math.Ceiling(q * sorted.Count) - 1;
            return sorted[Math.Max(0, Math.Min(sorted.Count - 1, i))];
        }
    }
}
