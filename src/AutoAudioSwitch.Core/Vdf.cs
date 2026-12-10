// SPDX-License-Identifier: GPL-3.0-or-later
using System.Text;

namespace AutoAudioSwitch.Core;

/// <summary>A node of Valve KeyValues (VDF) text: either a value or child nodes.</summary>
public sealed class VdfNode
{
    public string? Value { get; init; }

    public Dictionary<string, VdfNode> Children { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool IsObject => Value is null;
}

/// <summary>A small VDF parser, sufficient for Steam's libraryfolders.vdf and appmanifest files.</summary>
public static class Vdf
{
    public static VdfNode Parse(string text)
    {
        int pos = 0;
        var root = new VdfNode();
        ParseObject(text, ref pos, root, topLevel: true);
        return root;
    }

    private static void ParseObject(string text, ref int pos, VdfNode target, bool topLevel)
    {
        while (true)
        {
            string? key = NextToken(text, ref pos, out bool keyQuoted);
            if (key is null)
            {
                return; // end of text
            }

            if (!keyQuoted && key == "}")
            {
                if (topLevel)
                {
                    continue; // stray closing brace: ignore
                }

                return;
            }

            if (!keyQuoted && key == "{")
            {
                // Block without a key: skip its content.
                ParseObject(text, ref pos, new VdfNode(), topLevel: false);
                continue;
            }

            string? value = NextToken(text, ref pos, out bool valueQuoted);
            if (value is null)
            {
                return;
            }

            if (!valueQuoted && value == "{")
            {
                var child = new VdfNode();
                ParseObject(text, ref pos, child, topLevel: false);
                target.Children[key] = child;
            }
            else if (!valueQuoted && value == "}")
            {
                // Key without a value; close the block.
                if (!topLevel)
                {
                    return;
                }
            }
            else
            {
                target.Children[key] = new VdfNode { Value = value };
            }
        }
    }

    private static string? NextToken(string text, ref int pos, out bool quoted)
    {
        quoted = false;
        while (pos < text.Length)
        {
            char c = text[pos];
            if (char.IsWhiteSpace(c))
            {
                pos++;
            }
            else if (c == '/' && pos + 1 < text.Length && text[pos + 1] == '/')
            {
                while (pos < text.Length && text[pos] != '\n')
                {
                    pos++;
                }
            }
            else
            {
                break;
            }
        }

        if (pos >= text.Length)
        {
            return null;
        }

        char first = text[pos];
        if (first == '{' || first == '}')
        {
            pos++;
            return first.ToString();
        }

        var sb = new StringBuilder();
        if (first == '"')
        {
            quoted = true;
            pos++;
            while (pos < text.Length && text[pos] != '"')
            {
                char c = text[pos];
                if (c == '\\' && pos + 1 < text.Length)
                {
                    char next = text[pos + 1];
                    switch (next)
                    {
                        case '\\': sb.Append('\\'); break;
                        case '"': sb.Append('"'); break;
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        default: sb.Append(c).Append(next); break;
                    }

                    pos += 2;
                }
                else
                {
                    sb.Append(c);
                    pos++;
                }
            }

            pos++; // closing quote
            return sb.ToString();
        }

        while (pos < text.Length && !char.IsWhiteSpace(text[pos]) && text[pos] != '{' && text[pos] != '}' && text[pos] != '"')
        {
            sb.Append(text[pos]);
            pos++;
        }

        return sb.ToString();
    }
}
