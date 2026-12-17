using System;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>
    /// Gives a node its name and place in the editor's "Add node" menu. Put it on your own nodes too.
    /// Without it the class name is used and the node goes to the "Other" category.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class BtNodeAttribute : Attribute
    {
        public BtNodeAttribute(string displayName, string category, string description = "")
        {
            DisplayName = displayName;
            Category = category;
            Description = description;
        }

        public string DisplayName { get; }

        public string Category { get; }

        public string Description { get; }
    }

    /// <summary>The display name, category and description of a node type.</summary>
    public static class BtNodeInfo
    {
        public const string DefaultCategory = "Other";

        public static string NameOf(Type type)
        {
            var attribute = AttributeOf(type);
            if (attribute != null && !string.IsNullOrEmpty(attribute.DisplayName))
            {
                return attribute.DisplayName;
            }

            return Humanize(type.Name);
        }

        public static string CategoryOf(Type type)
        {
            var attribute = AttributeOf(type);
            return attribute != null && !string.IsNullOrEmpty(attribute.Category) ? attribute.Category : DefaultCategory;
        }

        public static string DescriptionOf(Type type)
        {
            var attribute = AttributeOf(type);
            return attribute != null ? attribute.Description : string.Empty;
        }

        /// <summary>"BtMoveTo" becomes "Move To". Names that do not start with "Bt" only get spaces.</summary>
        public static string Humanize(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
            {
                return string.Empty;
            }

            var name = typeName.Length > 2 && typeName.StartsWith("Bt", StringComparison.Ordinal) && char.IsUpper(typeName[2])
                ? typeName.Substring(2)
                : typeName;

            var builder = new System.Text.StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]))
                {
                    builder.Append(' ');
                }

                builder.Append(name[i]);
            }

            return builder.ToString();
        }

        private static BtNodeAttribute AttributeOf(Type type)
        {
            return (BtNodeAttribute)Attribute.GetCustomAttribute(type, typeof(BtNodeAttribute), false);
        }
    }
}
