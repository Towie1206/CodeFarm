// ═══════════════════════════════════════════════════════════════
// ScriptAST.cs  –  Các node của Abstract Syntax Tree
// ═══════════════════════════════════════════════════════════════
using System.Collections.Generic;

// ── Base ──────────────────────────────────────────────────────
public abstract class ASTNode { public int Line; }

// ── Program / Block ───────────────────────────────────────────
public class ProgramNode : ASTNode { public List<ASTNode> Stmts = new(); }
public class BlockNode   : ASTNode { public List<ASTNode> Stmts = new(); }

// ── Statements ────────────────────────────────────────────────
public class AssignNode : ASTNode           // x = expr
{
    public string  Name;
    public ASTNode Value;
}
public class AugAssignNode : ASTNode        // x += expr
{
    public string  Name;
    public string  Op;
    public ASTNode Value;
}
public class IndexAssignNode : ASTNode      // obj[key] = expr
{
    public ASTNode Obj;
    public ASTNode Key;
    public ASTNode Value;
}
public class IfNode : ASTNode
{
    public List<(ASTNode Cond, BlockNode Body)> Branches = new();
    public BlockNode ElseBody;
}
public class WhileNode : ASTNode
{
    public ASTNode    Cond;
    public BlockNode  Body;
}
public class ForNode : ASTNode              // for x in range(...)
{
    public string    VarName;
    public ASTNode   Iterable;
    public BlockNode Body;
}
public class FuncDefNode : ASTNode
{
    public string          Name;
    public List<string>    Params = new();
    public BlockNode       Body;
}
public class ReturnNode  : ASTNode { public ASTNode Value; }
public class PassNode    : ASTNode { }
public class BreakNode   : ASTNode { }
public class ContinueNode: ASTNode { }
public class ExprStmtNode: ASTNode { public ASTNode Expr; } // bare expression as statement

// ── Expressions ───────────────────────────────────────────────
public class NumberNode  : ASTNode { public double Value; }
public class StringNode  : ASTNode { public string Value; }
public class BoolNode    : ASTNode { public bool   Value; }
public class NoneNode    : ASTNode { }
public class NameNode    : ASTNode { public string Name; }  // variable / identifier

public class AttrNode    : ASTNode   // obj.attr  e.g. Items.Hay
{
    public ASTNode Obj;
    public string  Attr;
}
public class IndexNode   : ASTNode   // obj[key]
{
    public ASTNode Obj;
    public ASTNode Key;
}
public class ListNode    : ASTNode { public List<ASTNode> Items = new(); }
public class DictNode    : ASTNode
{
    public List<ASTNode> Keys   = new();
    public List<ASTNode> Values = new();
}
public class BinOpNode   : ASTNode
{
    public ASTNode Left, Right;
    public string  Op;
}
public class UnaryOpNode : ASTNode { public string Op; public ASTNode Operand; }
public class CallNode    : ASTNode   // func(args)
{
    public ASTNode         Func;
    public List<ASTNode>   Args = new();
}
