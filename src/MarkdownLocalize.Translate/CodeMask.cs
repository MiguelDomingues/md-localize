using System.Text.RegularExpressions;

namespace MarkdownLocalize;

/// <summary>
/// Hides the code of a text (inline code in backticks and code blocks) behind placeholders before the text goes to the translation
/// model, and puts it back afterwards, so the model never sees the code and cannot translate it, drop its backticks or change it.
/// </summary>
public static partial class CodeMask
{
    /// <summary>A code span: a run of backticks, the code, and a run of the same length. A code block is the same shape.</summary>
    [GeneratedRegex(@"(`+)(?!`)(.+?)(?<!`)\1(?!`)", RegexOptions.Singleline)]
    private static partial Regex CodeSpan();

    /// <summary>A placeholder, as it is written in the masked text: {{1}}, {{2}}...</summary>
    [GeneratedRegex(@"\{\{(\d+)\}\}")]
    private static partial Regex Placeholder();

    /// <summary>A letter or a digit of any script, which is what there is to translate in a text.</summary>
    [GeneratedRegex(@"[\p{L}\p{N}]")]
    private static partial Regex Translatable();

    /// <summary>
    /// Replaces every code span of a text with a placeholder.
    /// </summary>
    /// <param name="text">The text to translate.</param>
    /// <param name="spans">The code spans that were replaced, in order, with their backticks. The placeholder {{n}} stands for the span n (from 1).</param>
    /// <returns>The text with the placeholders, or the text as it is when it has no code, or when it already has a placeholder-like text (so the
    /// placeholders could not be told from the text of the author).</returns>
    public static string Mask(string text, out List<string> spans)
    {
        List<string> found = [];
        spans = found;
        if (Placeholder().IsMatch(text))
            return text;

        string masked = CodeSpan().Replace(text, match =>
        {
            found.Add(match.Value);
            return "{{" + found.Count + "}}";
        });
        return found.Count == 0 ? text : masked;
    }

    /// <summary>
    /// Tells if a masked text has something to translate besides the placeholders: a text that is only code, a number or punctuation is
    /// not worth sending to the model.
    /// </summary>
    /// <param name="masked">The text returned by <see cref="Mask"/>.</param>
    /// <returns>True when there is a letter or a digit outside the placeholders.</returns>
    public static bool HasTranslatableText(string masked)
    {
        return Translatable().IsMatch(Placeholder().Replace(masked, ""));
    }

    /// <summary>
    /// Puts the code spans back in a translated text, in place of the placeholders.
    /// </summary>
    /// <param name="translated">The text the model returned, with the placeholders.</param>
    /// <param name="spans">The code spans that <see cref="Mask"/> replaced.</param>
    /// <param name="restored">The translated text with the code, when every span is back.</param>
    /// <returns>True when each placeholder is in the translated text exactly once and no other placeholder was invented. False when the
    /// model dropped, repeated, changed or invented a placeholder: the translation cannot be trusted and must not be used.</returns>
    public static bool TryUnmask(string translated, IReadOnlyList<string> spans, out string restored)
    {
        restored = translated;
        if (spans.Count == 0)
            return true;

        List<int> numbers = Placeholder().Matches(translated).Select(m => int.Parse(m.Groups[1].Value)).ToList();
        if (numbers.Count != spans.Count || numbers.Distinct().Count() != spans.Count || numbers.Any(n => n < 1 || n > spans.Count))
            return false;

        restored = Placeholder().Replace(translated, match => spans[int.Parse(match.Groups[1].Value) - 1]);
        return true;
    }
}
