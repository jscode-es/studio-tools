using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>A text written directly in a UXML file.</summary>
    public readonly struct UxmlText
    {
        public UxmlText(string elementType, string elementName, string text)
        {
            ElementType = elementType;
            ElementName = elementName;
            Text = text;
        }

        public string ElementType { get; }

        /// <summary>The element's name attribute. Empty when it has none, so no component could target it.</summary>
        public string ElementName { get; }

        public string Text { get; }
    }

    /// <summary>Finds the texts typed into a UXML file, which are the ones that would not be translated.</summary>
    public static class UxmlTextScanner
    {
        private static readonly Regex s_element = new Regex(@"<(?:[\w]+:)?(Label|Button|Toggle|Foldout|RadioButton)\b([^>]*)>", RegexOptions.Compiled);
        private static readonly Regex s_textAttribute = new Regex(@"\btext\s*=\s*""([^""]*)""", RegexOptions.Compiled);
        private static readonly Regex s_nameAttribute = new Regex(@"\bname\s*=\s*""([^""]*)""", RegexOptions.Compiled);

        public static List<UxmlText> Find(string uxml)
        {
            var result = new List<UxmlText>();
            if (string.IsNullOrEmpty(uxml))
            {
                return result;
            }

            foreach (Match element in s_element.Matches(uxml))
            {
                var attributes = element.Groups[2].Value;
                var textMatch = s_textAttribute.Match(attributes);
                if (!textMatch.Success)
                {
                    continue;
                }

                var text = WebUtility.HtmlDecode(textMatch.Groups[1].Value).Trim();
                if (!HasLetter(text))
                {
                    continue;
                }

                var nameMatch = s_nameAttribute.Match(attributes);
                result.Add(new UxmlText(element.Groups[1].Value, nameMatch.Success ? nameMatch.Groups[1].Value : string.Empty, text));
            }

            return result;
        }

        private static bool HasLetter(string text)
        {
            for (var i = 0; i < text.Length; i++)
            {
                if (char.IsLetter(text[i]))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
