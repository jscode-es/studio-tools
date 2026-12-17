using System.Collections.Generic;
using Studio.Runtime.Sound;

namespace Studio.Editor.Modules.SoundEvents
{
    public enum SoundLoadType
    {
        DecompressOnLoad,
        CompressedInMemory,
        Streaming,
    }

    public enum SoundSeverity
    {
        Error,
        Warning,
        Info,
    }

    public enum SoundFixKind
    {
        None,
        ForceToMono,
        SetStreaming,
        SetCompressedInMemory,
    }

    /// <summary>The import settings of one clip, reduced to what the rules look at.</summary>
    public sealed class SoundClipInfo
    {
        public SoundClipInfo(string name, string path, int channels, float lengthSeconds, SoundLoadType loadType, bool forceToMono)
        {
            Name = name ?? string.Empty;
            Path = path;
            Channels = channels;
            LengthSeconds = lengthSeconds;
            LoadType = loadType;
            ForceToMono = forceToMono;
        }

        public string Name { get; }

        /// <summary>Asset path, or null when the clip is not an importable asset (so it cannot be fixed).</summary>
        public string Path { get; }

        public int Channels { get; }

        public float LengthSeconds { get; }

        public SoundLoadType LoadType { get; }

        public bool ForceToMono { get; }
    }

    /// <summary>A Sound Event reduced to what the rules look at.</summary>
    public sealed class SoundEventInfo
    {
        public SoundEventInfo(string name, string path, SoundBus bus)
        {
            Name = name ?? string.Empty;
            Path = path ?? string.Empty;
            Bus = bus;
        }

        public string Name { get; }

        public string Path { get; }

        public SoundBus Bus { get; }

        public List<SoundClipInfo> Clips { get; } = new List<SoundClipInfo>();

        /// <summary>Slots of the clip list that have no clip assigned.</summary>
        public int EmptySlots { get; set; }
    }

    public sealed class SoundIssue
    {
        public SoundIssue(SoundSeverity severity, string ruleId, string eventPath, string eventName, string message, string clipPath, SoundFixKind fix)
        {
            Severity = severity;
            RuleId = ruleId;
            EventPath = eventPath;
            EventName = eventName;
            Message = message;
            ClipPath = clipPath;
            Fix = fix;
        }

        public SoundSeverity Severity { get; }

        public string RuleId { get; }

        public string EventPath { get; }

        public string EventName { get; }

        public string Message { get; }

        /// <summary>The clip the fix changes, or null.</summary>
        public string ClipPath { get; }

        public SoundFixKind Fix { get; }

        public bool IsFixable => Fix != SoundFixKind.None && !string.IsNullOrEmpty(ClipPath);
    }

    /// <summary>
    /// The rules of the Audio Manager. Pure: it receives descriptions of the events and clips, so it can be tested without assets.
    /// </summary>
    public static class SoundValidator
    {
        /// <summary>Clips at least this long are "long": worth streaming on the Music and Ambience buses.</summary>
        public const float LongClipSeconds = 10f;

        public static List<SoundIssue> Validate(IEnumerable<SoundEventInfo> events)
        {
            var issues = new List<SoundIssue>();
            foreach (var info in events)
            {
                ValidateEvent(info, issues);
            }

            issues.Sort(Compare);
            return issues;
        }

        private static void ValidateEvent(SoundEventInfo info, List<SoundIssue> issues)
        {
            if (info.Clips.Count == 0)
            {
                issues.Add(Make(SoundSeverity.Error, "no-clips", info, "The event has no clips, so it plays nothing."));
                return;
            }

            if (info.EmptySlots > 0)
            {
                issues.Add(Make(SoundSeverity.Warning, "empty-slot", info, $"{info.EmptySlots} slot(s) of the clip list are empty."));
            }

            var seen = new HashSet<string>();
            foreach (var clip in info.Clips)
            {
                // The same clip twice in one event would repeat the same finding.
                var key = clip.Path ?? clip.Name;
                if (!seen.Add(key))
                {
                    continue;
                }

                ValidateClip(info, clip, issues);
            }
        }

        private static void ValidateClip(SoundEventInfo info, SoundClipInfo clip, List<SoundIssue> issues)
        {
            var isLong = clip.LengthSeconds >= LongClipSeconds;

            if ((info.Bus == SoundBus.Music || info.Bus == SoundBus.Ambience) && isLong && clip.LoadType != SoundLoadType.Streaming)
            {
                issues.Add(Make(
                    SoundSeverity.Warning,
                    "long-not-streaming",
                    info,
                    $"'{clip.Name}' is {clip.LengthSeconds:0}s long on the {SoundBusInfo.DisplayName(info.Bus)} bus and is loaded fully into memory. Streaming it saves memory.",
                    clip.Path,
                    SoundFixKind.SetStreaming));
            }

            if ((info.Bus == SoundBus.Sfx || info.Bus == SoundBus.Ui) && !isLong && clip.LoadType == SoundLoadType.Streaming)
            {
                issues.Add(Make(
                    SoundSeverity.Warning,
                    "short-streaming",
                    info,
                    $"'{clip.Name}' is a short {SoundBusInfo.DisplayName(info.Bus)} clip set to Streaming, which adds latency and disk reads. Keep it in memory.",
                    clip.Path,
                    SoundFixKind.SetCompressedInMemory));
            }

            if (info.Bus == SoundBus.Sfx && clip.Channels >= 2 && !clip.ForceToMono)
            {
                issues.Add(Make(
                    SoundSeverity.Warning,
                    "sfx-stereo",
                    info,
                    $"'{clip.Name}' is stereo on the SFX bus. Mono uses half the memory and can be positioned in 3D.",
                    clip.Path,
                    SoundFixKind.ForceToMono));
            }
        }

        private static SoundIssue Make(SoundSeverity severity, string rule, SoundEventInfo info, string message, string clipPath = null, SoundFixKind fix = SoundFixKind.None)
        {
            return new SoundIssue(severity, rule, info.Path, info.Name, message, clipPath, fix);
        }

        private static int Compare(SoundIssue a, SoundIssue b)
        {
            var bySeverity = a.Severity.CompareTo(b.Severity);
            if (bySeverity != 0)
            {
                return bySeverity;
            }

            var byPath = string.CompareOrdinal(a.EventPath, b.EventPath);
            return byPath != 0 ? byPath : string.CompareOrdinal(a.RuleId, b.RuleId);
        }
    }
}
