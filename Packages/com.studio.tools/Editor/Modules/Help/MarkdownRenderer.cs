using System;
using System.Collections.Generic;
using System.IO;
using Studio.Editor.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Help
{
    /// <summary>Turns the blocks of a Markdown page into UI Toolkit elements.</summary>
    public sealed class MarkdownRenderer
    {
        private readonly DocIndex _index;
        private readonly DocImageCache _images;
        private readonly Action<DocPage> _openPage;
        private readonly string _codeColor;
        private readonly string _linkColor;

        public MarkdownRenderer(DocIndex index, DocImageCache images, Action<DocPage> openPage)
        {
            _index = index;
            _images = images;
            _openPage = openPage;

            var dark = EditorGUIUtility.isProSkin;
            _codeColor = dark ? "#E5C07B" : "#9A5B00";
            _linkColor = dark ? "#61AFEF" : "#0B5CAD";
        }

        /// <summary>Builds the whole page into <paramref name="container"/>.</summary>
        public void Render(DocPage page, VisualElement container)
        {
            var blocks = MarkdownParser.Parse(File.ReadAllText(page.FilePath));
            if (blocks.Count == 0)
            {
                container.Add(MakeText("This page is empty.", "doc-empty"));
                return;
            }

            foreach (var block in blocks)
            {
                var element = Build(block, page);
                if (element != null)
                {
                    container.Add(element);
                }
            }
        }

        private VisualElement Build(MarkdownBlock block, DocPage page)
        {
            switch (block.Kind)
            {
                case MarkdownBlockKind.Heading:
                    return MakeRich(block.Text, block.Level <= 1 ? "doc-h1" : block.Level == 2 ? "doc-h2" : "doc-h3");
                case MarkdownBlockKind.Paragraph:
                    return MakeRich(block.Text, "doc-p");
                case MarkdownBlockKind.Bullet:
                    return BuildListItem("\u2022", block, page);
                case MarkdownBlockKind.Numbered:
                    return BuildListItem(block.Number.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".", block, page);
                case MarkdownBlockKind.Code:
                    return BuildCode(block);
                case MarkdownBlockKind.Quote:
                    return MakeRich(block.Text, "doc-quote");
                case MarkdownBlockKind.Table:
                    return BuildTable(block);
                case MarkdownBlockKind.Image:
                    return BuildImage(block, page);
                case MarkdownBlockKind.Rule:
                    var rule = new VisualElement();
                    rule.AddToClassList("doc-rule");
                    return rule;
                default:
                    return null;
            }
        }

        private VisualElement BuildListItem(string marker, MarkdownBlock block, DocPage page)
        {
            if (MarkdownInline.TryGetSingleLink(block.Text, out var label, out var target))
            {
                return BuildLinkButton(label, target, page, block.Level);
            }

            var row = new VisualElement();
            row.AddToClassList("doc-li");
            row.style.marginLeft = 12f + block.Level * 16f;

            var markerLabel = new Label(marker);
            markerLabel.AddToClassList("doc-li__marker");
            row.Add(markerLabel);

            var text = MakeRich(block.Text, "doc-li__text");
            row.Add(text);
            return row;
        }

        private VisualElement BuildLinkButton(string label, string target, DocPage page, int level)
        {
            var button = new Button(() => Follow(target, page)) { text = label };
            button.AddToClassList("doc-link");
            button.style.marginLeft = 12f + level * 16f;
            return button;
        }

        private void Follow(string target, DocPage page)
        {
            if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                Application.OpenURL(target);
                return;
            }

            var destination = _index.Resolve(page, target);
            if (destination != null)
            {
                _openPage(destination);
            }
        }

        private VisualElement BuildCode(MarkdownBlock block)
        {
            // A code block can be wider than the window, so it scrolls sideways on its own.
            var scroll = new ScrollView(ScrollViewMode.Horizontal);
            scroll.AddToClassList("doc-code");
            scroll.AddToClassList(Studio.Editor.UI.StudioResponsive.ScrollBothClass);

            foreach (var line in block.Text.Split('\n'))
            {
                var label = new Label(line.Length == 0 ? " " : line.Replace("\t", "    "));
                label.AddToClassList("doc-code__line");
                scroll.Add(label);
            }

            return scroll;
        }

        private VisualElement BuildTable(MarkdownBlock block)
        {
            var table = new VisualElement();
            table.AddToClassList("doc-table");
            table.Add(BuildRow(block.Header, true));
            foreach (var row in block.Rows)
            {
                table.Add(BuildRow(row, false));
            }

            return table;
        }

        private VisualElement BuildRow(IReadOnlyList<string> cells, bool header)
        {
            var row = new VisualElement();
            row.AddToClassList("doc-table__row");
            if (header)
            {
                row.AddToClassList("doc-table__row--header");
            }

            foreach (var cell in cells)
            {
                row.Add(MakeRich(cell, "doc-table__cell"));
            }

            return row;
        }

        private VisualElement BuildImage(MarkdownBlock block, DocPage page)
        {
            var holder = new VisualElement();
            var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(page.FilePath) ?? string.Empty, block.Path));
            var texture = _images.Get(path);

            if (texture == null)
            {
                var missing = new Label($"Screenshot not captured yet: {block.Alt}\n{Path.GetFileName(block.Path)}\nUse \"Capture screenshots\" in the list on the left.");
                missing.AddToClassList("doc-image-missing");
                holder.Add(missing);
                return holder;
            }

            var image = new Image { image = texture, scaleMode = ScaleMode.ScaleToFit };
            image.AddToClassList("doc-image");
            image.style.width = texture.width;
            image.style.maxWidth = new Length(100f, LengthUnit.Percent);
            image.style.height = texture.height;
            image.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                var width = evt.newRect.width;
                if (width > 0f)
                {
                    image.style.height = Mathf.Min(texture.height, Mathf.Round(width * texture.height / texture.width));
                }
            });
            holder.Add(image);

            if (!string.IsNullOrWhiteSpace(block.Alt))
            {
                holder.Add(MakeText(block.Alt, "doc-image__caption"));
            }

            return holder;
        }

        private Label MakeRich(string markdown, string className)
        {
            var label = new Label(MarkdownInline.ToRichText(markdown, _codeColor, _linkColor)) { enableRichText = true };
            label.AddToClassList(className);
            return label;
        }

        private static Label MakeText(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            return label;
        }
    }
}
