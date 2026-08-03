// ═══════════════════════════════════════════════════════════════
// ScriptLexer.cs  –  Tokenizer (bước 1 của interpreter)
// Biến đoạn code text thành danh sách Token
// ═══════════════════════════════════════════════════════════════
using System;
using System.Collections.Generic;

// ── Token types ───────────────────────────────────────────────
public enum TT   // Token Type
{
    // Literals
    Number, String, Bool, None,
    // Identifiers & keywords
    Identifier,
    If, Elif, Else, While, For, In, Not, And, Or,
    Def, Return, Pass, Break, Continue,
    Import, From,
    // Punctuation
    LParen, RParen, LBracket, RBracket, LBrace, RBrace,
    Comma, Colon, Dot, Semicolon,
    // Operators
    Assign,                         // =
    Plus, Minus, Star, Slash, Percent, StarStar, SlashSlash,
    Eq, Neq, Lt, Gt, Leq, Geq,
    PlusEq, MinusEq, StarEq, SlashEq,
    // Structure
    Newline, Indent, Dedent,
    EOF
}

public class Token
{
    public TT Type;
    public string Value;
    public int Line;

    public Token(TT type, string value, int line)
    {
        Type = type; Value = value; Line = line;
    }

    public override string ToString() => $"[{Type} '{Value}' L{Line}]";
}

// ── Lexer ─────────────────────────────────────────────────────
public class ScriptLexer
{
    private string _src;
    private int _pos;
    private int _line;

    // Python-style indentation stack
    private readonly Stack<int> _indentStack = new Stack<int>();

    private static readonly Dictionary<string, TT> Keywords = new()
    {
        { "if",       TT.If },
        { "elif",     TT.Elif },
        { "else",     TT.Else },
        { "while",    TT.While },
        { "for",      TT.For },
        { "in",       TT.In },
        { "not",      TT.Not },
        { "and",      TT.And },
        { "or",       TT.Or },
        { "def",      TT.Def },
        { "return",   TT.Return },
        { "pass",     TT.Pass },
        { "break",    TT.Break },
        { "continue", TT.Continue },
        { "import",   TT.Import },
        { "from",     TT.From },
        { "True",     TT.Bool },
        { "False",    TT.Bool },
        { "None",     TT.None },
    };

    public List<Token> Tokenize(string source)
    {
        _src = source.Replace("\r\n", "\n");
        _pos = 0;
        _line = 1;
        _indentStack.Clear();
        _indentStack.Push(0);

        var tokens = new List<Token>();
        TokenizeLines(tokens);
        tokens.Add(new Token(TT.EOF, "", _line));
        return tokens;
    }

    // ─────────────────────────────────────────────────────────
    private void TokenizeLines(List<Token> tokens)
    {
        while (_pos < _src.Length)
        {
            // Count leading spaces (only at start of logical line)
            if (AtLineStart(tokens))
                HandleIndent(tokens);

            if (_pos >= _src.Length) break;
            char c = _src[_pos];

            // Skip blank / comment lines
            if (c == '\n')
            {
                Advance();
                // FIX: truoc day dung "_line - 1" khien token Newline
                // ket thuc dong N lai bi gan nham dong N-1. Day la nguyen
                // nhan khien loi bao sai dong (VD: thieu dau : o dong 2
                // nhung bao "at line 1"). Dung "_line" (chua tang) la dung.
                if (HasContent(tokens)) tokens.Add(new Token(TT.Newline, "\\n", _line));
                _line++;
                continue;
            }
            if (c == '#') { SkipLine(); continue; }
            if (c == ' ' || c == '\t') { Advance(); continue; }

            // Numbers
            if (char.IsDigit(c) || (c == '.' && _pos + 1 < _src.Length && char.IsDigit(_src[_pos + 1])))
            { tokens.Add(ReadNumber()); continue; }

            // Strings
            if (c == '"' || c == '\'') { tokens.Add(ReadString()); continue; }

            // Identifiers / keywords
            if (char.IsLetter(c) || c == '_') { tokens.Add(ReadIdentifier()); continue; }

            // Operators & punctuation
            var op = ReadOperator();
            if (op != null) { tokens.Add(op); continue; }

            // Unknown – skip
            Advance();
        }

        // Emit final DEDENT tokens
        while (_indentStack.Peek() > 0)
        {
            _indentStack.Pop();
            tokens.Add(new Token(TT.Dedent, "", _line));
        }
    }

    // ── Indentation (Python-style) ────────────────────────────
    private bool AtLineStart(List<Token> tokens)
    {
        // True nếu token trước là Newline hoặc danh sách trống
        if (tokens.Count == 0) return true;
        var last = tokens[tokens.Count - 1];
        return last.Type == TT.Newline || last.Type == TT.Indent || last.Type == TT.Dedent;
    }

    private bool HasContent(List<Token> tokens)
    {
        if (tokens.Count == 0) return false;
        var last = tokens[tokens.Count - 1];
        return last.Type != TT.Newline && last.Type != TT.Indent
            && last.Type != TT.Dedent;
    }

    private void HandleIndent(List<Token> tokens)
    {
        int spaces = 0;
        while (_pos < _src.Length && (_src[_pos] == ' ' || _src[_pos] == '\t'))
        {
            spaces += _src[_pos] == '\t' ? 4 : 1;
            Advance();
        }

        // Skip blank/comment lines without emitting INDENT/DEDENT
        if (_pos < _src.Length && (_src[_pos] == '\n' || _src[_pos] == '#')) return;

        int cur = _indentStack.Peek();
        if (spaces > cur)
        {
            _indentStack.Push(spaces);
            tokens.Add(new Token(TT.Indent, "", _line));
        }
        else if (spaces < cur)
        {
            while (_indentStack.Peek() > spaces)
            {
                _indentStack.Pop();
                tokens.Add(new Token(TT.Dedent, "", _line));
            }
        }
    }

    // ── Readers ───────────────────────────────────────────────
    private Token ReadNumber()
    {
        int start = _pos;
        int line = _line;
        bool sawDot = false;
        while (_pos < _src.Length && (char.IsDigit(_src[_pos]) || _src[_pos] == '.'))
        {
            // FIX: trước đây cho phép nhiều dấu "." (VD: "1.2.3" đọc thành 1
            // token số duy nhất) khiến double.Parse ném FormatException
            // không kèm số dòng ("[Parse error] Input string was not in a
            // correct format."). Giờ dừng ở dấu "." thứ 2 - phần còn lại
            // được tokenize riêng, cho lỗi parse rõ ràng kèm dòng cụ thể.
            if (_src[_pos] == '.')
            {
                if (sawDot) break;
                sawDot = true;
            }
            Advance();
        }
        return new Token(TT.Number, _src.Substring(start, _pos - start), line);
    }

    private Token ReadString()
    {
        // FIX: trước đây không xử lý escape (\", \n, ...) và không phát
        // hiện chuỗi thiếu dấu đóng - thiếu 1 dấu " sẽ âm thầm nuốt toàn bộ
        // phần code phía sau (tới dấu " tiếp theo hoặc hết file) làm lỗi
        // báo sai vị trí rất xa chỗ thực sự sai. Giờ báo lỗi ngay tại dòng
        // bắt đầu chuỗi nếu gặp xuống dòng/hết file trước khi đóng chuỗi.
        int startLine = _line;
        char quote = _src[_pos]; Advance();
        var sb = new System.Text.StringBuilder();
        while (true)
        {
            if (_pos >= _src.Length || _src[_pos] == '\n')
                throw new Exception(
                    $"Chuỗi ký tự (string) thiếu dấu {quote} đóng, bắt đầu ở dòng {startLine}.");

            if (_src[_pos] == quote) { Advance(); break; }

            if (_src[_pos] == '\\' && _pos + 1 < _src.Length)
            {
                char esc = _src[_pos + 1];
                switch (esc)
                {
                    case 'n': sb.Append('\n'); Advance(2); continue;
                    case 't': sb.Append('\t'); Advance(2); continue;
                    case '\\': sb.Append('\\'); Advance(2); continue;
                    case '"': sb.Append('"'); Advance(2); continue;
                    case '\'': sb.Append('\''); Advance(2); continue;
                }
            }

            sb.Append(_src[_pos]);
            Advance();
        }
        return new Token(TT.String, sb.ToString(), startLine);
    }

    private Token ReadIdentifier()
    {
        int start = _pos;
        while (_pos < _src.Length && (char.IsLetterOrDigit(_src[_pos]) || _src[_pos] == '_'))
            Advance();
        string word = _src.Substring(start, _pos - start);
        TT tt = Keywords.TryGetValue(word, out var kwTt) ? kwTt : TT.Identifier;
        return new Token(tt, word, _line);
    }

    private Token ReadOperator()
    {
        char c = _src[_pos];
        char c2 = _pos + 1 < _src.Length ? _src[_pos + 1] : '\0';

        // Two-char operators first
        string two = "" + c + c2;
        switch (two)
        {
            case "==": Advance(2); return new Token(TT.Eq, "==", _line);
            case "!=": Advance(2); return new Token(TT.Neq, "!=", _line);
            case "<=": Advance(2); return new Token(TT.Leq, "<=", _line);
            case ">=": Advance(2); return new Token(TT.Geq, ">=", _line);
            case "**": Advance(2); return new Token(TT.StarStar, "**", _line);
            case "//": Advance(2); return new Token(TT.SlashSlash, "//", _line);
            case "+=": Advance(2); return new Token(TT.PlusEq, "+=", _line);
            case "-=": Advance(2); return new Token(TT.MinusEq, "-=", _line);
            case "*=": Advance(2); return new Token(TT.StarEq, "*=", _line);
            case "/=": Advance(2); return new Token(TT.SlashEq, "/=", _line);
        }

        // One-char operators
        switch (c)
        {
            case '=': Advance(); return new Token(TT.Assign, "=", _line);
            case '+': Advance(); return new Token(TT.Plus, "+", _line);
            case '-': Advance(); return new Token(TT.Minus, "-", _line);
            case '*': Advance(); return new Token(TT.Star, "*", _line);
            case '/': Advance(); return new Token(TT.Slash, "/", _line);
            case '%': Advance(); return new Token(TT.Percent, "%", _line);
            case '<': Advance(); return new Token(TT.Lt, "<", _line);
            case '>': Advance(); return new Token(TT.Gt, ">", _line);
            case '(': Advance(); return new Token(TT.LParen, "(", _line);
            case ')': Advance(); return new Token(TT.RParen, ")", _line);
            case '[': Advance(); return new Token(TT.LBracket, "[", _line);
            case ']': Advance(); return new Token(TT.RBracket, "]", _line);
            case '{': Advance(); return new Token(TT.LBrace, "{", _line);
            case '}': Advance(); return new Token(TT.RBrace, "}", _line);
            case ',': Advance(); return new Token(TT.Comma, ",", _line);
            case ':': Advance(); return new Token(TT.Colon, ":", _line);
            case '.': Advance(); return new Token(TT.Dot, ".", _line);
        }
        return null;
    }

    // ── Helpers ───────────────────────────────────────────────
    private void Advance(int n = 1) => _pos += n;
    private void SkipLine() { while (_pos < _src.Length && _src[_pos] != '\n') Advance(); }
}