using System.Collections.Generic;
using System.Text;
using Studio.Runtime.Dialogue;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>
    /// A readable walk through a dialogue, from the start node: who says what, the answers and where each one goes. It is
    /// only text, to see the shape of a conversation without playing it. Branches show both ways.
    /// </summary>
    public static class DialogueOutline
    {
        public const int MaxNodes = 40;

        public static string Build(DialogueGraph graph, int maxNodes = MaxNodes)
        {
            if (graph == null)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            var visited = new HashSet<string>();
            var queue = new Queue<string>();
            if (!string.IsNullOrEmpty(graph.StartNodeId))
            {
                queue.Enqueue(graph.StartNodeId);
            }

            var shown = 0;
            while (queue.Count > 0 && shown < maxNodes)
            {
                var id = queue.Dequeue();
                if (!visited.Add(id) || !graph.TryGetNode(id, out var node))
                {
                    continue;
                }

                shown++;
                Describe(builder, node, queue);
            }

            if (queue.Count > 0)
            {
                builder.Append("...");
            }

            return builder.ToString().TrimEnd();
        }

        private static void Describe(StringBuilder builder, DialogueNode node, Queue<string> queue)
        {
            builder.Append('[').Append(node.Id).Append("] ");
            switch (node.Type)
            {
                case DialogueNodeType.Line:
                    builder.Append(Who(node)).Append(Quote(node.Text));
                    builder.Append(Arrow(node.Next)).Append('\n');
                    Enqueue(queue, node.Next);
                    break;

                case DialogueNodeType.Choice:
                    builder.Append(Who(node)).Append(Quote(node.Text)).Append('\n');
                    for (var i = 0; i < node.Choices.Count; i++)
                    {
                        var choice = node.Choices[i];
                        if (choice == null)
                        {
                            continue;
                        }

                        builder.Append("    - ").Append(Quote(choice.Text)).Append(Arrow(choice.Next)).Append('\n');
                        Enqueue(queue, choice.Next);
                    }

                    break;

                case DialogueNodeType.Branch:
                    builder.Append("if ").Append(node.Conditions.Count).Append(" condition(s)")
                        .Append(Arrow(node.Next)).Append(", else").Append(Arrow(node.ElseNext)).Append('\n');
                    Enqueue(queue, node.Next);
                    Enqueue(queue, node.ElseNext);
                    break;

                case DialogueNodeType.Action:
                    builder.Append(node.Actions.Count).Append(" action(s)").Append(Arrow(node.Next)).Append('\n');
                    Enqueue(queue, node.Next);
                    break;

                default:
                    builder.Append("end\n");
                    break;
            }
        }

        private static string Who(DialogueNode node)
        {
            return string.IsNullOrEmpty(node.Speaker) ? string.Empty : node.Speaker + ": ";
        }

        private static string Quote(string text)
        {
            return string.IsNullOrEmpty(text) ? "(no text)" : "\"" + text.Replace('\n', ' ') + "\"";
        }

        private static string Arrow(string target)
        {
            return string.IsNullOrEmpty(target) ? " -> end" : " -> " + target;
        }

        private static void Enqueue(Queue<string> queue, string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                queue.Enqueue(id);
            }
        }
    }
}
