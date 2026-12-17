using System.Collections.Generic;
using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.Search;

namespace Studio.Editor.Modules.Health
{
    /// <summary>
    /// Puts the Studio tools in Unity's Search window (<b>Ctrl+K</b> or <b>Edit &gt; Search All</b>): modules, settings,
    /// documentation and pre-build checks, found by name or by the words of their description. Type <c>studio:</c> to see
    /// only these. Other packages add entries by implementing <see cref="IStudioSearchSource"/>.
    /// </summary>
    internal static class StudioSearchProvider
    {
        private const string ProviderId = "studio";

        private static List<Hit> s_hits;

        private sealed class Hit
        {
            public Hit(IStudioSearchSource source, StudioSearchEntry entry)
            {
                Source = source;
                Entry = entry;
            }

            public IStudioSearchSource Source { get; }

            public StudioSearchEntry Entry { get; }
        }

        [SearchItemProvider]
        internal static SearchProvider CreateProvider()
        {
            return new SearchProvider(ProviderId, "Studio")
            {
                filterId = "studio:",
                priority = 100,
                fetchItems = (context, items, provider) => FetchItems(context, provider),
                onEnable = () => s_hits = null,
                onDisable = () => s_hits = null
            };
        }

        [SearchActionsProvider]
        internal static IEnumerable<SearchAction> ActionHandlers()
        {
            yield return new SearchAction(ProviderId, "open", null, "Open", (SearchItem item) => Execute(item));
        }

        private static IEnumerable<SearchItem> FetchItems(SearchContext context, SearchProvider provider)
        {
            var hits = Hits();
            var entries = new List<StudioSearchEntry>(hits.Count);
            for (var i = 0; i < hits.Count; i++)
            {
                entries.Add(hits[i].Entry);
            }

            var found = StudioSearch.Filter(entries, context.searchQuery, 60);
            for (var i = 0; i < found.Count; i++)
            {
                Hit hit = null;
                for (var h = 0; h < hits.Count && hit == null; h++)
                {
                    if (ReferenceEquals(hits[h].Entry, found[i]))
                    {
                        hit = hits[h];
                    }
                }

                yield return provider.CreateItem(context, found[i].Kind + ":" + found[i].Id, found[i].Label, found[i].Kind + "  -  " + found[i].Description, null, hit);
            }
        }

        private static List<Hit> Hits()
        {
            if (s_hits != null)
            {
                return s_hits;
            }

            var hits = new List<Hit>();
            var sources = StudioSearchSources.Discover();
            for (var i = 0; i < sources.Count; i++)
            {
                try
                {
                    foreach (var entry in sources[i].GetEntries())
                    {
                        hits.Add(new Hit(sources[i], entry));
                    }
                }
                catch (System.Exception exception)
                {
                    StudioLog.Exception("A Studio search source failed.", exception);
                }
            }

            s_hits = hits;
            return hits;
        }

        private static void Execute(SearchItem item)
        {
            if (item.data is Hit hit)
            {
                hit.Source.Execute(hit.Entry);
            }
        }
    }
}
