using System;
using System.Globalization;
using System.Text;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Text for sizes, size changes and the CSV export. Numbers always use the invariant culture.</summary>
    public static class BuildSizeText
    {
        public static string Delta(long bytes)
        {
            if (bytes == 0)
            {
                return "0 B";
            }

            var sign = bytes > 0 ? "+" : "-";
            return sign + BuildReportFormat.Size(Math.Abs(bytes));
        }

        public static string Percent(double percent)
        {
            var sign = percent > 0 ? "+" : string.Empty;
            return sign + percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
        }

        public static string Share(long bytes, long total)
        {
            if (total <= 0)
            {
                return "0%";
            }

            return (bytes * 100d / total).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>"Windows64 v1.2.0 (14)".</summary>
        public static string Label(BuildSizeReport report)
        {
            var version = string.IsNullOrEmpty(report.version) ? "?" : report.version;
            return string.Format(CultureInfo.InvariantCulture, "{0} v{1} ({2})", report.profileName, version, report.buildNumber);
        }

        public static string AssetsCsv(BuildSizeReport report)
        {
            var builder = new StringBuilder();
            builder.AppendLine("path,type,category,bytes,share");
            foreach (var asset in report.assets)
            {
                builder.Append(Escape(asset.path)).Append(',')
                    .Append(Escape(asset.type)).Append(',')
                    .Append(Escape(BuildSizeCategories.Of(asset.path, asset.type))).Append(',')
                    .Append(asset.bytes.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .AppendLine(Share(asset.bytes, report.totalBytes));
            }

            return builder.ToString();
        }

        public static string ChangesCsv(BuildSizeComparison comparison)
        {
            var builder = new StringBuilder();
            builder.AppendLine("path,type,change,before_bytes,after_bytes,delta_bytes");
            foreach (var asset in comparison.Assets)
            {
                builder.Append(Escape(asset.Path)).Append(',')
                    .Append(Escape(asset.Type)).Append(',')
                    .Append(asset.Change.ToString()).Append(',')
                    .Append(asset.BeforeBytes.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(asset.AfterBytes.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .AppendLine(asset.Delta.ToString(CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }

        internal static string Escape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var needsQuotes = value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0;
            return needsQuotes ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
        }
    }
}
