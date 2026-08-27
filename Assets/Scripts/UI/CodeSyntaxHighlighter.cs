using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Applies lightweight Python-style syntax colours to a TMP input field by
/// changing rendered vertex colours only. The editable source string remains
/// untouched, so parser input, caret indices, selection and line highlights
/// continue to use the original code.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(TMP_InputField))]
public sealed class CodeSyntaxHighlighter : MonoBehaviour
{
    public enum SyntaxStyle : byte
    {
        Plain,
        Keyword,
        Comment
    }

    private static readonly HashSet<string> Keywords = new HashSet<string>(StringComparer.Ordinal)
    {
        "if", "elif", "else", "while", "for", "in", "not", "and", "or",
        "def", "return", "pass", "break", "continue", "import", "from",
        "True", "False", "None"
    };

    [SerializeField] private TMP_InputField _input;
    [SerializeField] private TMP_Text _textComponent;

    private string _classifiedSource = string.Empty;
    private SyntaxStyle[] _styles = Array.Empty<SyntaxStyle>();
    private bool _isBound;

    public TMP_InputField Input => _input;
    public TMP_Text TextComponent => _textComponent;
    public Color PlainColor => UITheme.CodeWindowTitle;
    public Color KeywordColor => UITheme.CodeWindowCode;
    public Color CommentColor => UITheme.CodeWindowTitle;

    public void Configure(TMP_InputField input)
    {
        Unbind();
        _input = input != null ? input : GetComponent<TMP_InputField>();
        _textComponent = _input != null ? _input.textComponent : null;

        if (_input != null)
        {
            _input.richText = false;
            _input.customCaretColor = true;
            _input.caretColor = PlainColor;
        }

        if (_textComponent != null)
        {
            _textComponent.richText = false;
            _textComponent.color = PlainColor;
        }

        Bind();
        RefreshImmediate();
    }

    public void RefreshImmediate()
    {
        RebuildClassification(true);
        if (_textComponent == null) return;
        _textComponent.SetVerticesDirty();
        _textComponent.ForceMeshUpdate();
    }

    public SyntaxStyle GetStyleAt(int sourceIndex)
    {
        RebuildClassification(false);
        return sourceIndex >= 0 && sourceIndex < _styles.Length
            ? _styles[sourceIndex]
            : SyntaxStyle.Plain;
    }

    public static SyntaxStyle[] Classify(string source)
    {
        source ??= string.Empty;
        SyntaxStyle[] styles = new SyntaxStyle[source.Length];

        int index = 0;
        while (index < source.Length)
        {
            char current = source[index];
            if (current == '#')
            {
                int commentStart = index;
                while (index < source.Length && source[index] != '\n') index++;
                for (int i = commentStart; i < index; i++) styles[i] = SyntaxStyle.Comment;
                continue;
            }

            if (current == '\'' || current == '"')
            {
                char quote = current;
                index++;
                while (index < source.Length)
                {
                    if (source[index] == '\n' || source[index] == '\r') break;
                    if (source[index] == '\\' && index + 1 < source.Length)
                    {
                        index += 2;
                        continue;
                    }

                    char value = source[index++];
                    if (value == quote) break;
                }
                continue;
            }

            if (IsIdentifierStart(current))
            {
                int identifierStart = index++;
                while (index < source.Length && IsIdentifierPart(source[index])) index++;
                string identifier = source.Substring(identifierStart, index - identifierStart);
                if (Keywords.Contains(identifier))
                {
                    for (int i = identifierStart; i < index; i++)
                        styles[i] = SyntaxStyle.Keyword;
                }
                continue;
            }

            index++;
        }

        return styles;
    }

    private static bool IsIdentifierStart(char value) => value == '_' || char.IsLetter(value);
    private static bool IsIdentifierPart(char value) => value == '_' || char.IsLetterOrDigit(value);

    private void OnEnable()
    {
        Configure(_input != null ? _input : GetComponent<TMP_InputField>());
    }

    private void OnDisable()
    {
        Unbind();
    }

    private void OnDestroy()
    {
        Unbind();
    }

    private void Bind()
    {
        if (_isBound || _input == null || _textComponent == null) return;
        _textComponent.OnPreRenderText += ApplySyntaxColours;
        _isBound = true;
    }

    private void Unbind()
    {
        if (!_isBound) return;
        if (_textComponent != null) _textComponent.OnPreRenderText -= ApplySyntaxColours;
        _isBound = false;
    }

    private void RebuildClassification(bool force)
    {
        string source = _input != null ? _input.text ?? string.Empty : string.Empty;
        if (!force && string.Equals(source, _classifiedSource, StringComparison.Ordinal)) return;
        _classifiedSource = source;
        _styles = Classify(source);
    }

    private void ApplySyntaxColours(TMP_TextInfo textInfo)
    {
        RebuildClassification(false);
        if (textInfo == null || textInfo.characterInfo == null) return;

        Color32 plain = PlainColor;
        Color32 keyword = KeywordColor;
        Color32 comment = CommentColor;

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            TMP_CharacterInfo character = textInfo.characterInfo[i];
            if (!character.isVisible) continue;

            int sourceIndex = character.index;
            SyntaxStyle style = sourceIndex >= 0 && sourceIndex < _styles.Length
                ? _styles[sourceIndex]
                : SyntaxStyle.Plain;
            Color32 colour = style switch
            {
                SyntaxStyle.Keyword => keyword,
                SyntaxStyle.Comment => comment,
                _ => plain
            };

            int materialIndex = character.materialReferenceIndex;
            int vertexIndex = character.vertexIndex;
            if (materialIndex < 0 || materialIndex >= textInfo.meshInfo.Length) continue;
            Color32[] colours = textInfo.meshInfo[materialIndex].colors32;
            if (colours == null || vertexIndex < 0 || vertexIndex + 3 >= colours.Length) continue;
            colours[vertexIndex] = colour;
            colours[vertexIndex + 1] = colour;
            colours[vertexIndex + 2] = colour;
            colours[vertexIndex + 3] = colour;
        }
    }
}
