using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Data classes for module_content.json plus a hand-rolled parser.
/// JsonUtility silently drops List<string> so we parse manually.
/// </summary>

public class ContentBlock
{
    public string       type;
    public string       text;
    public string       variant;
    public List<string> items;
    public string       diagram;
}

public class ModuleSection
{
    public int               id;
    public string            title;
    public List<ContentBlock> content;
}

public class ModuleContent
{
    public int                  id;
    public List<ModuleSection>  sections;
}

public class ModuleContentFile
{
    public List<ModuleContent> modules;
}

// ── hand-rolled parser ────────────────────────────────────────────────────
public static class ModuleContentParser
{
    public static ModuleContentFile Parse(string json)
    {
        var result = new ModuleContentFile { modules = new List<ModuleContent>() };
        if (string.IsNullOrEmpty(json)) return result;

        // Extract each module object  { "id": N, "sections": [...] }
        var moduleBlocks = SplitTopLevelObjects(ExtractArrayContent(json, "modules"));
        foreach (var mb in moduleBlocks)
        {
            var mod = new ModuleContent
            {
                id       = ParseInt(mb, "id"),
                sections = new List<ModuleSection>()
            };

            var sectionBlocks = SplitTopLevelObjects(ExtractArrayContent(mb, "sections"));
            foreach (var sb in sectionBlocks)
            {
                var sec = new ModuleSection
                {
                    id      = ParseInt(sb, "id"),
                    title   = ParseString(sb, "title"),
                    content = new List<ContentBlock>()
                };

                var contentBlocks = SplitTopLevelObjects(ExtractArrayContent(sb, "content"));
                foreach (var cb in contentBlocks)
                {
                    var block = new ContentBlock
                    {
                        type    = ParseString(cb, "type"),
                        text    = ParseString(cb, "text"),
                        variant = ParseString(cb, "variant"),
                        diagram = ParseString(cb, "diagram"),
                        items   = ParseStringArray(cb, "items")
                    };
                    sec.content.Add(block);
                }
                mod.sections.Add(sec);
            }
            result.modules.Add(mod);
        }
        return result;
    }

    // ── helpers ───────────────────────────────────────────────────────────

    /// <summary>Returns the raw content of the first JSON array with the given key.</summary>
    private static string ExtractArrayContent(string json, string key)
    {
        string pattern = "\"" + key + "\"\\s*:\\s*\\[";
        var m = Regex.Match(json, pattern);
        if (!m.Success) return "";

        int start = m.Index + m.Length;
        int depth = 1;
        for (int i = start; i < json.Length; i++)
        {
            if (json[i] == '[') depth++;
            else if (json[i] == ']') { depth--; if (depth == 0) return json.Substring(start, i - start); }
        }
        return "";
    }

    /// <summary>Splits a JSON array body into individual top-level { } objects.</summary>
    private static List<string> SplitTopLevelObjects(string arrayBody)
    {
        var list = new List<string>();
        if (string.IsNullOrEmpty(arrayBody)) return list;

        int depth = 0;
        int start = -1;
        for (int i = 0; i < arrayBody.Length; i++)
        {
            char c = arrayBody[i];
            if (c == '{')
            {
                if (depth == 0) start = i;
                depth++;
            }
            else if (c == '}')
            {
                depth--;
                if (depth == 0 && start >= 0)
                {
                    list.Add(arrayBody.Substring(start, i - start + 1));
                    start = -1;
                }
            }
        }
        return list;
    }

    /// <summary>Parses a string value for the given key from a JSON object snippet.</summary>
    private static string ParseString(string obj, string key)
    {
        // Match "key": "value" — handles escaped chars inside value
        string pattern = "\"" + key + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"";
        var m = Regex.Match(obj, pattern);
        if (!m.Success) return "";

        // Unescape common JSON escapes
        return m.Groups[1].Value
            .Replace("\\n", "\n")
            .Replace("\\t", "\t")
            .Replace("\\\"", "\"")
            .Replace("\\\\", "\\");
    }

    /// <summary>Parses an integer value for the given key.</summary>
    private static int ParseInt(string obj, string key)
    {
        string pattern = "\"" + key + "\"\\s*:\\s*(\\d+)";
        var m = Regex.Match(obj, pattern);
        return m.Success && int.TryParse(m.Groups[1].Value, out int v) ? v : 0;
    }

    /// <summary>Parses a JSON string array ["a","b","c"] for the given key.</summary>
    private static List<string> ParseStringArray(string obj, string key)
    {
        var result = new List<string>();
        string arrayBody = ExtractArrayContent(obj, key);
        if (string.IsNullOrEmpty(arrayBody)) return result;

        // Extract all quoted strings from the flat array
        var matches = Regex.Matches(arrayBody, "\"((?:[^\"\\\\]|\\\\.)*)\"");
        foreach (Match m in matches)
        {
            result.Add(m.Groups[1].Value
                .Replace("\\n", "\n")
                .Replace("\\t", "\t")
                .Replace("\\\"", "\"")
                .Replace("\\\\", "\\"));
        }
        return result;
    }
}
