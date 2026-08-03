// ═══════════════════════════════════════════════════════════════
// ScriptParser.cs  –  Recursive-descent parser
// Bước 2: Token list → AST
// ═══════════════════════════════════════════════════════════════
using System;
using System.Collections.Generic;

public class ScriptParser
{
    private List<Token> _tokens;
    private int         _cur;

    public ProgramNode Parse(List<Token> tokens)
    {
        _tokens = tokens;
        _cur    = 0;
        var prog = new ProgramNode { Line = 0 };
        while (!Check(TT.EOF))
        {
            Skip(TT.Newline);
            if (Check(TT.EOF)) break;
            prog.Stmts.Add(ParseStatement());
        }
        return prog;
    }

    // ─────────────────────────────────────────────────────────
    #region Statements

    private ASTNode ParseStatement()
    {
        var t = Current();
        switch (t.Type)
        {
            case TT.If:      return ParseIf();
            case TT.While:   return ParseWhile();
            case TT.For:     return ParseFor();
            case TT.Def:     return ParseFuncDef();
            case TT.Return:  return ParseReturn();
            case TT.Pass:    Advance(); Skip(TT.Newline); return new PassNode     { Line = t.Line };
            case TT.Break:   Advance(); Skip(TT.Newline); return new BreakNode    { Line = t.Line };
            case TT.Continue:Advance(); Skip(TT.Newline); return new ContinueNode { Line = t.Line };
        }
        return ParseExprOrAssign();
    }

    // ── if / elif / else ──────────────────────────────────────
    private IfNode ParseIf()
    {
        var node = new IfNode { Line = Current().Line };
        Consume(TT.If);
        node.Branches.Add((ParseExpr(), ParseBlock()));
        while (Check(TT.Elif))
        {
            Advance();
            node.Branches.Add((ParseExpr(), ParseBlock()));
        }
        if (Check(TT.Else))
        {
            Advance(); Consume(TT.Colon); Skip(TT.Newline);
            node.ElseBody = ParseBlockBody();
        }
        return node;
    }

    // ── while ─────────────────────────────────────────────────
    private WhileNode ParseWhile()
    {
        var node = new WhileNode { Line = Current().Line };
        Consume(TT.While);
        node.Cond = ParseExpr();
        node.Body = ParseBlock();
        return node;
    }

    // ── for x in expr ─────────────────────────────────────────
    private ForNode ParseFor()
    {
        var node = new ForNode { Line = Current().Line };
        Consume(TT.For);
        node.VarName  = Consume(TT.Identifier).Value;
        Consume(TT.In);
        node.Iterable = ParseExpr();
        node.Body     = ParseBlock();
        return node;
    }

    // ── def func(params) ─────────────────────────────────────
    private FuncDefNode ParseFuncDef()
    {
        var node = new FuncDefNode { Line = Current().Line };
        Consume(TT.Def);
        node.Name = Consume(TT.Identifier).Value;
        Consume(TT.LParen);
        while (!Check(TT.RParen))
        {
            node.Params.Add(Consume(TT.Identifier).Value);
            if (Check(TT.Comma)) Advance();
        }
        Consume(TT.RParen);
        node.Body = ParseBlock();
        return node;
    }

    // ── return ────────────────────────────────────────────────
    private ReturnNode ParseReturn()
    {
        var node = new ReturnNode { Line = Current().Line };
        Consume(TT.Return);
        if (!Check(TT.Newline) && !Check(TT.EOF))
            node.Value = ParseExpr();
        Skip(TT.Newline);
        return node;
    }

    // ── x = expr  /  x += expr  /  bare expression ───────────
    private ASTNode ParseExprOrAssign()
    {
        var expr = ParseExpr();
        int line = Current().Line;

        if (Check(TT.Assign))
        {
            Advance();
            var val = ParseExpr();
            Skip(TT.Newline);
            if (expr is NameNode nn)
                return new AssignNode { Name = nn.Name, Value = val, Line = line };
            if (expr is IndexNode idx)
                return new IndexAssignNode { Obj = idx.Obj, Key = idx.Key, Value = val, Line = line };
            // FIX: trước đây a[k] = v bị âm thầm bỏ qua (val bị vứt, chỉ trả
            // về ExprStmtNode bọc lại vế trái) - học sinh không thấy lỗi gì
            // nhưng dữ liệu không hề được gán. Giờ báo lỗi rõ ràng cho mọi
            // vế trái không hỗ trợ gán (VD: 5 = x) thay vì im lặng.
            throw new Exception($"Không thể gán giá trị cho biểu thức này ở dòng {line}.");
        }
        else if (CheckAugAssign(out string op))
        {
            Advance();
            var val = ParseExpr();
            Skip(TT.Newline);
            if (expr is NameNode nn)
                return new AugAssignNode { Name = nn.Name, Op = op, Value = val, Line = line };
            throw new Exception($"Không thể dùng phép gán rút gọn (+=, -=, ...) cho biểu thức này ở dòng {line}.");
        }

        Skip(TT.Newline);
        return new ExprStmtNode { Expr = expr, Line = line };
    }

    // ── Block ─────────────────────────────────────────────────
    private BlockNode ParseBlock()
    {
        Consume(TT.Colon);
        Skip(TT.Newline);
        return ParseBlockBody();
    }

    private BlockNode ParseBlockBody()
    {
        var block = new BlockNode { Line = Current().Line };
        Consume(TT.Indent);
        while (!Check(TT.Dedent) && !Check(TT.EOF))
        {
            Skip(TT.Newline);
            if (Check(TT.Dedent)) break;
            block.Stmts.Add(ParseStatement());
        }
        // A block owns exactly one DEDENT.  Consuming every consecutive
        // DEDENT here collapses its parent blocks too, which can accidentally
        // nest a following top-level `while True` inside the preceding `def`.
        if (Check(TT.Dedent)) Advance();
        return block;
    }

    #endregion

    // ─────────────────────────────────────────────────────────
    #region Expressions  (precedence: or < and < not < compare < add < mul < unary < call)

    private ASTNode ParseExpr()    => ParseOr();

    private ASTNode ParseOr()
    {
        var left = ParseAnd();
        while (Check(TT.Or))
        {
            string op = Advance().Value;
            left = new BinOpNode { Left = left, Op = op, Right = ParseAnd(), Line = left.Line };
        }
        return left;
    }

    private ASTNode ParseAnd()
    {
        var left = ParseNot();
        while (Check(TT.And))
        {
            string op = Advance().Value;
            left = new BinOpNode { Left = left, Op = op, Right = ParseNot(), Line = left.Line };
        }
        return left;
    }

    private ASTNode ParseNot()
    {
        if (Check(TT.Not))
        {
            int line = Current().Line; Advance();
            return new UnaryOpNode { Op = "not", Operand = ParseNot(), Line = line };
        }
        return ParseCompare();
    }

    private static readonly TT[] CmpOps = { TT.Eq, TT.Neq, TT.Lt, TT.Gt, TT.Leq, TT.Geq };
    private ASTNode ParseCompare()
    {
        var left = ParseAdd();
        while (Array.IndexOf(CmpOps, Current().Type) >= 0)
        {
            string op = Advance().Value;
            left = new BinOpNode { Left = left, Op = op, Right = ParseAdd(), Line = left.Line };
        }
        return left;
    }

    private ASTNode ParseAdd()
    {
        var left = ParseMul();
        while (Check(TT.Plus) || Check(TT.Minus))
        {
            string op = Advance().Value;
            left = new BinOpNode { Left = left, Op = op, Right = ParseMul(), Line = left.Line };
        }
        return left;
    }

    private ASTNode ParseMul()
    {
        var left = ParseUnary();
        while (Check(TT.Star) || Check(TT.Slash) || Check(TT.Percent)
            || Check(TT.StarStar) || Check(TT.SlashSlash))
        {
            string op = Advance().Value;
            left = new BinOpNode { Left = left, Op = op, Right = ParseUnary(), Line = left.Line };
        }
        return left;
    }

    private ASTNode ParseUnary()
    {
        if (Check(TT.Minus))
        {
            int line = Current().Line; Advance();
            return new UnaryOpNode { Op = "-", Operand = ParseUnary(), Line = line };
        }
        return ParsePostfix();
    }

    // Postfix: calls, dots, indexes
    private ASTNode ParsePostfix()
    {
        var node = ParsePrimary();
        while (true)
        {
            if (Check(TT.LParen))       // call
            {
                int line = Current().Line;
                Advance();
                var args = new List<ASTNode>();
                while (!Check(TT.RParen))
                {
                    args.Add(ParseExpr());
                    if (Check(TT.Comma)) Advance();
                }
                Consume(TT.RParen);
                node = new CallNode { Func = node, Args = args, Line = line };
            }
            else if (Check(TT.Dot))     // attribute
            {
                int line = Current().Line; Advance();
                // `None` is normally a literal, but the game API exposes
                // `Entities.None` for an empty tile.  After a dot it is an
                // enum member name, not the null literal.
                Token attribute = Current();
                if (attribute.Type != TT.Identifier && attribute.Type != TT.None)
                    throw new Exception($"Expected Identifier but got {attribute} at line {attribute.Line}");
                Advance();
                string attr = attribute.Value;
                node = new AttrNode { Obj = node, Attr = attr, Line = line };
            }
            else if (Check(TT.LBracket)) // index
            {
                int line = Current().Line; Advance();
                var key = ParseExpr();
                Consume(TT.RBracket);
                node = new IndexNode { Obj = node, Key = key, Line = line };
            }
            else break;
        }
        return node;
    }

    private ASTNode ParsePrimary()
    {
        var t = Current();
        switch (t.Type)
        {
            case TT.Number:
                Advance();
                return new NumberNode { Value = double.Parse(t.Value, System.Globalization.CultureInfo.InvariantCulture), Line = t.Line };
            case TT.String:
                Advance();
                return new StringNode { Value = t.Value, Line = t.Line };
            case TT.Bool:
                Advance();
                return new BoolNode { Value = t.Value == "True", Line = t.Line };
            case TT.None:
                Advance();
                return new NoneNode { Line = t.Line };
            case TT.Identifier:
                Advance();
                return new NameNode { Name = t.Value, Line = t.Line };
            case TT.LParen:
            {
                Advance();
                var inner = ParseExpr();
                Consume(TT.RParen);
                return inner;
            }
            case TT.LBracket:
            {
                int line = t.Line; Advance();
                var list = new ListNode { Line = line };
                while (!Check(TT.RBracket))
                {
                    list.Items.Add(ParseExpr());
                    if (Check(TT.Comma)) Advance();
                }
                Consume(TT.RBracket);
                return list;
            }
            case TT.LBrace:
            {
                // FIX: {key: value, ...} trước đây không có nhánh parse nào
                // (DictNode tồn tại trong AST nhưng không bao giờ tạo được) -
                // "{" rơi vào default và báo "Unexpected token". Giờ parse
                // dict literal thật sự.
                int line = t.Line; Advance();
                var dict = new DictNode { Line = line };
                while (!Check(TT.RBrace))
                {
                    var key = ParseExpr();
                    Consume(TT.Colon);
                    var value = ParseExpr();
                    dict.Keys.Add(key);
                    dict.Values.Add(value);
                    if (Check(TT.Comma)) Advance();
                }
                Consume(TT.RBrace);
                return dict;
            }
            default:
                throw new Exception($"Unexpected token {t} at line {t.Line}");
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────
    #region Helpers

    private Token Current() => _tokens[_cur];
    private Token Advance()  { var t = _tokens[_cur]; if (_cur < _tokens.Count - 1) _cur++; return t; }
    private bool  Check(TT tt)  => Current().Type == tt;

    private Token Consume(TT tt)
    {
        if (!Check(tt)) throw new Exception($"Expected {tt} but got {Current()} at line {Current().Line}");
        return Advance();
    }
    private void Skip(TT tt) { while (Check(tt)) Advance(); }

    private bool CheckAugAssign(out string op)
    {
        op = Current().Type switch
        {
            TT.PlusEq  => "+=",
            TT.MinusEq => "-=",
            TT.StarEq  => "*=",
            TT.SlashEq => "/=",
            _ => null
        };
        return op != null;
    }

    #endregion
}
