using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Runtime fallback for text that is created after the scene/localization
/// pass has already run.  The full translation table is not embedded as a C#
/// literal; it is a TextAsset built by Tools/build_localization_map.py.
/// </summary>
public static class KksJapaneseTranslator
{
    private const string AssetPath = "Localization/ja_zh_runtime";
    private static Dictionary<string, string> map;
    private static List<KeyValuePair<string, string>> inline;
    private static bool loadAttempted;
    private static int missingCount;

    public static bool IsLoaded
    {
        get
        {
            EnsureLoaded();
            return map != null;
        }
    }

    public static int Count
    {
        get
        {
            EnsureLoaded();
            return map == null ? 0 : map.Count;
        }
    }

    public static bool ContainsJapanese(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }
        for (int i = 0; i < value.Length; i++)
        {
            char ch = value[i];
            if ((ch >= '\u3040' && ch <= '\u30fa')
                || (ch >= '\u30fc' && ch <= '\u30ff')
                || (ch >= '\u31f0' && ch <= '\u31ff'))
            {
                return true;
            }
        }
        return false;
    }

    public static bool TryTranslate(string value, out string translated)
    {
        translated = value;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }
        EnsureLoaded();
        if (map == null || map.Count == 0)
        {
            return false;
        }

        if (map.TryGetValue(value, out translated))
        {
            translated = ReplaceInline(translated);
            return !string.Equals(translated, value, StringComparison.Ordinal);
        }

        string trimmed = value.Trim();
        if (trimmed.Length != value.Length && map.TryGetValue(trimmed, out translated))
        {
            int start = value.IndexOf(trimmed, StringComparison.Ordinal);
            translated = value.Substring(0, start) + translated + value.Substring(start + trimmed.Length);
            translated = ReplaceInline(translated);
            return !string.Equals(translated, value, StringComparison.Ordinal);
        }

        string plain = StripTags(value);
        if (!string.Equals(plain, value, StringComparison.Ordinal)
            && map.TryGetValue(plain.Trim(), out translated))
        {
            if (HasPlaceholderMismatch(value, translated))
            {
                translated = value;
                return false;
            }
            translated = ReplaceInline(translated);
            return !string.Equals(translated, value, StringComparison.Ordinal);
        }

        string inlineText = ReplaceInline(value);
        if (!string.Equals(inlineText, value, StringComparison.Ordinal))
        {
            translated = inlineText;
            return true;
        }

        if (ContainsJapanese(value))
        {
            missingCount++;
            if (missingCount <= 25)
            {
                UnityEngine.Debug.LogWarning("[KKSJA] missing runtime translation: " + value);
            }
        }
        return false;
    }

    private static void EnsureLoaded()
    {
        if (loadAttempted)
        {
            return;
        }
        loadAttempted = true;
        TextAsset asset = Resources.Load<TextAsset>(AssetPath);
        if (asset == null)
        {
            UnityEngine.Debug.LogError("[KKSJA] runtime translation asset is missing: " + AssetPath);
            return;
        }

        map = new Dictionary<string, string>(StringComparer.Ordinal);
        inline = new List<KeyValuePair<string, string>>();
        string[] lines = asset.text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (string.IsNullOrEmpty(line) || line[0] == '#')
            {
                continue;
            }
            if (line.StartsWith("@inline\t", StringComparison.Ordinal))
            {
                string[] inlineParts = line.Split('\t');
                if (inlineParts.Length >= 3)
                {
                    inline.Add(new KeyValuePair<string, string>(
                        Unescape(inlineParts[1]), Unescape(inlineParts[2])));
                }
                continue;
            }
            int tab = line.IndexOf('\t');
            if (tab <= 0)
            {
                continue;
            }
            string key = Unescape(line.Substring(0, tab));
            string value = Unescape(line.Substring(tab + 1));
            if (key.Length > 0 && value.Length > 0)
            {
                map[key] = value;
            }
        }
        inline.Sort((left, right) => right.Key.Length.CompareTo(left.Key.Length));
        UnityEngine.Debug.Log("[KKSJA] runtime translations loaded=" + map.Count);
    }

    private static string Unescape(string value)
    {
        if (value.IndexOf('\\') < 0)
        {
            return value;
        }
        StringBuilder builder = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            char ch = value[i];
            if (ch != '\\' || i + 1 >= value.Length)
            {
                builder.Append(ch);
                continue;
            }
            char next = value[++i];
            switch (next)
            {
                case 'n':
                    builder.Append('\n');
                    break;
                case 'r':
                    builder.Append('\r');
                    break;
                case 't':
                    builder.Append('\t');
                    break;
                case '\\':
                    builder.Append('\\');
                    break;
                default:
                    builder.Append(next);
                    break;
            }
        }
        return builder.ToString();
    }

    private static string StripTags(string value)
    {
        if (value.IndexOf('<') < 0)
        {
            return value;
        }
        StringBuilder builder = new StringBuilder(value.Length);
        bool inTag = false;
        for (int i = 0; i < value.Length; i++)
        {
            char ch = value[i];
            if (ch == '<')
            {
                inTag = true;
            }
            else if (ch == '>')
            {
                inTag = false;
            }
            else if (!inTag)
            {
                builder.Append(ch);
            }
        }
        return builder.ToString();
    }

    private static string ReplaceInline(string value)
    {
        if (inline == null || inline.Count == 0)
        {
            return value;
        }
        for (int i = 0; i < inline.Count; i++)
        {
            value = value.Replace(inline[i].Key, inline[i].Value);
        }
        return value;
    }

    private static bool HasPlaceholderMismatch(string source, string translated)
    {
        int sourceIndex = 0;
        while (true)
        {
            int start = source.IndexOf('{', sourceIndex);
            if (start < 0)
            {
                return false;
            }
            int end = source.IndexOf('}', start + 1);
            if (end < 0)
            {
                return false;
            }
            string token = source.Substring(start, end - start + 1);
            if (translated.IndexOf(token, StringComparison.Ordinal) < 0)
            {
                return true;
            }
            sourceIndex = end + 1;
        }
    }
}
