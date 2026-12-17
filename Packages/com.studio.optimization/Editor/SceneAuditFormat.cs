using System.Globalization;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>Text formatting shared by the window and the pre-build check. Always uses the invariant culture.</summary>
    public static class SceneAuditFormat
    {
        private const double BytesPerMegabyte = 1024d * 1024d;

        public static string Value(long value, SceneMetricUnit unit)
        {
            if (unit == SceneMetricUnit.Bytes)
            {
                return (value / BytesPerMegabyte).ToString("0.#", CultureInfo.InvariantCulture) + " MB";
            }

            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        public static string Metric(SceneMetric metric)
        {
            var value = Value(metric.Value, metric.Unit);
            return metric.Limit > 0 ? $"{value} / {Value(metric.Limit, metric.Unit)}" : value;
        }

        public static string Percent(double ratio)
        {
            return (ratio * 100d).ToString("0", CultureInfo.InvariantCulture) + "%";
        }
    }
}
