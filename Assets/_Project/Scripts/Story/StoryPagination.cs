using System;
using System.Collections.Generic;
using System.Globalization;

namespace EyesOnTheLight.Story
{
    /// <summary>Breaks source text without editing it; the view supplies real font measurements.</summary>
    public static class StoryPagination
    {
        public static int DialogueLines(DialogueLine line) => line.Speaker == "narration"
            || line.Text.Contains("(Matthew") || line.Text.Contains("(마 ") ? 3 : 2;

        public static string[] Dialogue(DialogueLine line, Func<string, int, bool> fits)
        {
            var primary = Boundaries(line.Text, false, false);
            var fallback = Boundaries(line.Text, false, true);
            return Split(line.Text, (text, start) =>
            {
                int limit = DialogueLines(line);
                int end = LastFit(text, start, primary, s => fits(s, limit));
                if (end == start) end = LastFit(text, start, fallback, s => fits(s, limit));
                // A long spoken clause can use the third line too, rather than breaking a phrase.
                if (end == start && limit == 2)
                    end = LastFit(text, start, fallback, s => fits(s, 3));
                if (end == start) throw new InvalidOperationException("Story clause exceeds three lines: " + line.Id);
                return end;
            });
        }

        public static string[] Words(string text, Func<string, bool> fits)
        {
            var boundaries = Boundaries(text, true, false);
            return Split(text, (source, start) =>
            {
                int end = LastFit(source, start, boundaries, fits);
                if (end > start) return end;
                // Only strips use word/grapheme breaks; dialogue always keeps complete clauses.
                foreach (int element in StringInfo.ParseCombiningCharacters(source.Substring(start)))
                {
                    if (element > 0 && fits(source.Substring(start, element).Trim())) end = start + element;
                }
                if (end == start) throw new InvalidOperationException("Story glyph exceeds the available width.");
                return end;
            });
        }

        private static string[] Split(string text, Func<string, int, int> next)
        {
            var pages = new List<string>();
            int start = 0;
            while (start < text.Length)
            {
                int end = next(text, start);
                pages.Add(text.Substring(start, end - start).Trim());
                start = end;
                while (start < text.Length && char.IsWhiteSpace(text[start])) start++;
            }
            return pages.Count == 0 ? new[] { "" } : pages.ToArray();
        }

        private static int LastFit(string text, int start, List<int> boundaries, Func<string, bool> fits)
        {
            int result = start;
            foreach (int end in boundaries)
                if (end > start && fits(text.Substring(start, end - start).Trim())) result = end;
            return result;
        }

        private static List<int> Boundaries(string text, bool words, bool koreanFallback)
        {
            var result = new List<int>();
            int parentheses = 0;
            bool content = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '(') parentheses++;
                if (c == ')') parentheses--;
                content |= char.IsLetterOrDigit(c);
                if (parentheses > 0 || !content) continue;
                bool boundary = words ? char.IsWhiteSpace(c) : ".,;:!?…、。，—".IndexOf(c) >= 0;
                boundary |= koreanFallback && (c == '고' || c == '며')
                    && i + 1 < text.Length && char.IsWhiteSpace(text[i + 1]);
                if (!boundary) continue;
                int end = i + 1;
                while (end < text.Length && (char.IsWhiteSpace(text[end]) || "\"'”’」』.,;:!?…、。，".IndexOf(text[end]) >= 0)) end++;
                // The final reference belongs to the preceding clause (or word in a bark).
                string rest = text.Substring(end).Trim();
                if ((rest.StartsWith("(Matthew", StringComparison.Ordinal) || rest.StartsWith("(마 ", StringComparison.Ordinal))
                    && rest.EndsWith(")", StringComparison.Ordinal)) continue;
                if (!result.Contains(end)) result.Add(end);
            }
            if (!result.Contains(text.Length)) result.Add(text.Length);
            return result;
        }
    }
}
