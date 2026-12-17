using System.Collections.Generic;
using Studio.Runtime.Save;

namespace Studio.Editor.Modules.SaveSystem.Tests
{
    internal sealed class TestSection : ISaveSection
    {
        public TestSection(string key, string value = null)
        {
            SectionKey = key;
            Value = value;
        }

        public string SectionKey { get; }

        public string Value { get; set; }

        public string Capture() => Value;

        public void Restore(string json) => Value = json;
    }

    internal sealed class FakeEntities : ISaveEntityProvider
    {
        public List<SaveEntity> Entities { get; } = new List<SaveEntity>();

        public List<SaveEntity> Restored { get; private set; }

        public List<string> MissingIds { get; } = new List<string>();

        public List<SaveEntity> Capture(List<string> problems) => new List<SaveEntity>(Entities);

        public EntityRestoreReport Restore(IReadOnlyList<SaveEntity> entities)
        {
            Restored = new List<SaveEntity>(entities);
            var report = new EntityRestoreReport { Restored = entities.Count };
            report.MissingIds.AddRange(MissingIds);
            return report;
        }
    }
}
