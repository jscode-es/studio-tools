using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Save
{
    /// <summary>Finds the <see cref="Saveable"/> objects of the loaded scenes, including inactive ones, and saves and restores them.</summary>
    public sealed class SceneEntityProvider : ISaveEntityProvider
    {
        public List<SaveEntity> Capture(List<string> problems)
        {
            var entities = new List<SaveEntity>();
            var seen = new HashSet<string>();
            foreach (var saveable in FindSceneObjects())
            {
                if (string.IsNullOrWhiteSpace(saveable.Id))
                {
                    problems.Add($"'{saveable.name}' has a Saveable without an id, so it was not saved.");
                    continue;
                }

                if (!seen.Add(saveable.Id))
                {
                    problems.Add($"'{saveable.name}' shares its Saveable id with another object, so it was not saved.");
                    continue;
                }

                entities.Add(saveable.Capture(problems));
            }

            return entities;
        }

        public EntityRestoreReport Restore(IReadOnlyList<SaveEntity> entities)
        {
            var report = new EntityRestoreReport();
            var byId = new Dictionary<string, Saveable>();
            foreach (var saveable in FindSceneObjects())
            {
                if (!string.IsNullOrWhiteSpace(saveable.Id) && !byId.ContainsKey(saveable.Id))
                {
                    byId[saveable.Id] = saveable;
                }
            }

            foreach (var entity in entities)
            {
                if (entity == null)
                {
                    continue;
                }

                if (!byId.TryGetValue(entity.Id ?? string.Empty, out var target))
                {
                    report.MissingIds.Add(entity.Id);
                    continue;
                }

                target.Restore(entity, report.Problems);
                report.Restored++;
            }

            return report;
        }

        private static List<Saveable> FindSceneObjects()
        {
            var found = new List<Saveable>(Object.FindObjectsByType<Saveable>(FindObjectsInactive.Include));
            found.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return found;
        }
    }
}
