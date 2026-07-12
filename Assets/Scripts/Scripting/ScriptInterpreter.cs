// ScriptInterpreter.cs  –  Thực thi AST bằng coroutine
// FIX: CallImmediate → user func bây giờ thực sự trả về value
//      (fix này giúp script dùng def + if func(): hoạt động đúng)
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ── Flow control signals ──────────────────────────────────────
public class BreakSignal : Exception { public BreakSignal() : base() { } }
public class ContinueSignal : Exception { public ContinueSignal() : base() { } }
public class ReturnSignal : Exception
{
    public object Value;
    public ReturnSignal(object v) : base() { Value = v; }
}

// ── Variable scope ────────────────────────────────────────────
public class Env
{
    private readonly Dictionary<string, object> _vars = new Dictionary<string, object>();
    private readonly Env _parent;
    public Env(Env parent = null) => _parent = parent;

    public object Get(string name)
    {
        if (_vars.TryGetValue(name, out object v)) return v;
        if (_parent != null) return _parent.Get(name);
        throw new Exception("Undefined variable '" + name + "'");
    }

    public void Set(string name, object value) => _vars[name] = value;

    public void Assign(string name, object value)
    {
        if (_vars.ContainsKey(name)) { _vars[name] = value; return; }
        if (_parent != null) { _parent.Assign(name, value); return; }
        _vars[name] = value;
    }
}

// ── User-defined function ────────────────────────────────────
public class UserFunc
{
    public List<string> Params = new List<string>();
    public BlockNode Body;
    public Env Closure;
}

// ── Interpreter ──────────────────────────────────────────────
public class ScriptInterpreter
{
    private readonly Drone _drone;
    private readonly Env _global;
    private readonly Action<string> _onPrint;

    // ── Safety valve chống treo game vì vòng lặp vô hạn ─────────────
    // QUAN TRỌNG: game này VỐN DĨ dùng while True: chạy mãi mãi là
    // bình thường (đó là gameplay chính - farm tự động), nên KHÔNG
    // thể chặn mọi vòng lặp dài. Chỉ chặn khi vòng lặp chạy rất nhiều
    // lần MÀ KHÔNG có bất kỳ hành động game nào (move/harvest/plant/
    // till/use_item/clear) - đó mới thực sự là bug, vd: while True: pass
    private const int PERIODIC_YIELD_EVERY = 2000;    // nhường frame mỗi N bước lặp
    private const int MAX_STEPS_NO_ACTION = 300000;  // ngưỡng lỗi nếu ko có action
    private const int MAX_FUNC_CALL_DEPTH = 500;     // chống đệ quy vô hạn
    private const int MAX_RANGE_SIZE = 1000000; // chống range() khổng lồ

    private int _stepsSincePeriodicYield = 0;
    private int _stepsSinceGameAction = 0;
    private int _funcCallDepth = 0;

    public ScriptInterpreter(Drone drone, Action<string> onPrint = null)
    {
        _drone = drone;
        _onPrint = onPrint;
        _global = BuildGlobal();
    }

    // ─────────────────────────────────────────────────────────
    #region Global env

    private Env BuildGlobal()
    {
        var env = new Env();
        env.Set("North", Direction.North);
        env.Set("South", Direction.South);
        env.Set("East", Direction.East);
        env.Set("West", Direction.West);
        env.Set("True", (object)true);
        env.Set("False", (object)false);
        env.Set("None", null);
        env.Set("Items", new NS("Items"));
        env.Set("Entities", new NS("Entities"));
        env.Set("Grounds", new NS("Grounds"));
        env.Set("Unlocks", new NS("Unlocks"));
        return env;
    }

    #endregion

    // ─────────────────────────────────────────────────────────
    #region Entry point

    public IEnumerator Execute(ProgramNode prog)
    {
        var it = ExecBlock(prog.Stmts, _global);
        while (true)
        {
            bool moved;
            try { moved = it.MoveNext(); }
            catch (ReturnSignal) { break; }
            if (!moved) break;
            yield return it.Current;
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────
    #region Block & Statement execution

    private IEnumerator ExecBlock(List<ASTNode> stmts, Env env)
    {
        foreach (var stmt in stmts)
        {
            var it = ExecStmt(stmt, env);
            while (true)
            {
                bool moved;
                try { moved = it.MoveNext(); }
                catch (BreakSignal) { throw; }
                catch (ContinueSignal) { throw; }
                catch (ReturnSignal) { throw; }
                if (!moved) break;
                yield return it.Current;
            }
        }
    }

    /// <summary>Dòng đang thực thi - dùng để đính kèm số dòng vào lỗi
    /// runtime (VD: biến chưa khai báo, sai kiểu dữ liệu...), giống cách
    /// ScriptParser đã làm cho lỗi cú pháp. GameUI dùng để highlight
    /// đúng dòng lỗi trong CodeInput.</summary>
    public int CurrentLine { get; private set; }

    private IEnumerator ExecStmt(ASTNode node, Env env)
    {
        CurrentLine = node.Line;
        switch (node)
        {
            case AssignNode a:
                env.Assign(a.Name, EvalExpr(a.Value, env));
                yield break;

            case AugAssignNode aug:
                env.Assign(aug.Name, ApplyOp(aug.Op.Replace("=", ""),
                    env.Get(aug.Name), EvalExpr(aug.Value, env)));
                yield break;

            case IfNode ifn:
                {
                    bool executed = false;
                    foreach (var branch in ifn.Branches)
                    {
                        if (IsTruthy(EvalExpr(branch.Cond, env)))
                        {
                            var it2 = ExecBlock(branch.Body.Stmts, new Env(env));
                            while (it2.MoveNext()) yield return it2.Current;
                            executed = true;
                            break;
                        }
                    }
                    if (!executed && ifn.ElseBody != null)
                    {
                        var it2 = ExecBlock(ifn.ElseBody.Stmts, new Env(env));
                        while (it2.MoveNext()) yield return it2.Current;
                    }
                    yield break;
                }

            case WhileNode wn:
                {
                    while (IsTruthy(EvalExpr(wn.Cond, env)))
                    {
                        var tick = LoopSafetyTick();
                        while (tick.MoveNext()) yield return tick.Current;

                        var bodyIt = ExecBlock(wn.Body.Stmts, new Env(env));
                        bool broken = false;
                        while (true)
                        {
                            bool moved;
                            try { moved = bodyIt.MoveNext(); }
                            catch (BreakSignal) { broken = true; break; }
                            catch (ContinueSignal) { break; }
                            if (!moved) break;
                            yield return bodyIt.Current;
                        }
                        if (broken) break;
                    }
                    yield break;
                }

            case ForNode fn:
                {
                    var list = ToList(EvalExpr(fn.Iterable, env));
                    bool broken = false;
                    foreach (var item in list)
                    {
                        var tick = LoopSafetyTick();
                        while (tick.MoveNext()) yield return tick.Current;

                        var inner = new Env(env);
                        inner.Set(fn.VarName, item);
                        var bodyIt = ExecBlock(fn.Body.Stmts, inner);
                        while (true)
                        {
                            bool moved;
                            try { moved = bodyIt.MoveNext(); }
                            catch (BreakSignal) { broken = true; break; }
                            catch (ContinueSignal) { break; }
                            if (!moved) break;
                            yield return bodyIt.Current;
                        }
                        if (broken) break;
                    }
                    yield break;
                }

            case FuncDefNode fd:
                env.Set(fd.Name, new UserFunc { Params = fd.Params, Body = fd.Body, Closure = env });
                yield break;

            case ReturnNode rn:
                throw new ReturnSignal(rn.Value != null ? EvalExpr(rn.Value, env) : null);

            case BreakNode: throw new BreakSignal();
            case ContinueNode: throw new ContinueSignal();
            case PassNode: yield break;

            case ExprStmtNode es:
                {
                    if (es.Expr is CallNode call)
                    {
                        var coro = TryCoroutine(call, env);
                        if (coro != null)
                        {
                            while (coro.MoveNext()) yield return coro.Current;
                        }
                        else
                        {
                            EvalExpr(es.Expr, env);
                        }
                    }
                    else
                    {
                        EvalExpr(es.Expr, env);
                    }
                    yield break;
                }

            default:
                yield break;
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────
    #region Coroutine calls (game actions that take time)

    private IEnumerator TryCoroutine(CallNode call, Env env)
    {
        string name = FuncName(call.Func);
        var args = call.Args;

        switch (name)
        {
            // 6 lệnh dưới đây là "hành động game thật" - mỗi lần gọi sẽ
            // reset bộ đếm an toàn về 0 (xem LoopSafetyTick). Nghĩa là
            // while True: harvest(); move(North) sẽ KHÔNG BAO GIỜ bị
            // báo lỗi vòng lặp vô hạn dù chạy mãi mãi - đúng ý đồ game.
            case "move":
                _stepsSinceGameAction = 0;
                return _drone.DoMove(ToDir(EvalExpr(args[0], env)));
            case "harvest":
                _stepsSinceGameAction = 0;
                return _drone.DoHarvest();
            case "plant":
                _stepsSinceGameAction = 0;
                return _drone.DoPlant(ToEntity(EvalExpr(args[0], env)));
            case "till":
                _stepsSinceGameAction = 0;
                return _drone.DoTill();
            case "use_item":
                _stepsSinceGameAction = 0;
                return _drone.DoUseItem(
                    ToItem(EvalExpr(args[0], env)),
                    args.Count > 1 ? ToInt(EvalExpr(args[1], env)) : 1);
            case "clear":
                _stepsSinceGameAction = 0;
                return _drone.DoClear();
            default:
                object fn = null;
                try { fn = env.Get(name); } catch { }
                if (fn is UserFunc uf)
                    return CallUserFunc(uf, args.ConvertAll(a => EvalExpr(a, env)));
                return null;
        }
    }

    private IEnumerator CallUserFunc(UserFunc func, List<object> argVals)
    {
        _funcCallDepth++;
        try
        {
            if (_funcCallDepth > MAX_FUNC_CALL_DEPTH)
                throw new Exception(
                    "[Đệ quy vô hạn] Hàm gọi lồng nhau quá sâu (quá " +
                    MAX_FUNC_CALL_DEPTH + " lần). Có thể hàm tự gọi lại " +
                    "chính nó mà không có điều kiện dừng. Script đã tự dừng.");

            var inner = new Env(func.Closure);
            for (int i = 0; i < func.Params.Count; i++)
                inner.Set(func.Params[i], i < argVals.Count ? argVals[i] : null);

            var it = ExecBlock(func.Body.Stmts, inner);
            while (true)
            {
                bool moved;
                try { moved = it.MoveNext(); }
                catch (ReturnSignal) { break; }
                if (!moved) break;
                yield return it.Current;
            }
        }
        finally
        {
            _funcCallDepth--;
        }
    }

    // FIX: gọi user func synchronously để lấy return value trong expression
    // Dùng khi: if my_func(): ... hoặc x = my_func()
    // Lưu ý: func này KHÔNG nên chứa game actions (harvest/move/...) vì sẽ không yield
    private object CallUserFuncSync(UserFunc func, List<object> argVals)
    {
        _funcCallDepth++;
        try
        {
            if (_funcCallDepth > MAX_FUNC_CALL_DEPTH)
                throw new Exception(
                    "[Đệ quy vô hạn] Hàm gọi lồng nhau quá sâu (quá " +
                    MAX_FUNC_CALL_DEPTH + " lần). Có thể hàm tự gọi lại " +
                    "chính nó mà không có điều kiện dừng. Script đã tự dừng.");

            var inner = new Env(func.Closure);
            for (int i = 0; i < func.Params.Count && i < argVals.Count; i++)
                inner.Set(func.Params[i], argVals[i]);

            try
            {
                // Chạy iterator không yield – chỉ phù hợp với pure functions
                var it = ExecBlock(func.Body.Stmts, inner);
                while (it.MoveNext()) { }  // drain mà không yield ra ngoài
            }
            catch (ReturnSignal rs)
            {
                return rs.Value;
            }
            return null;
        }
        finally
        {
            _funcCallDepth--;
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────
    #region Expression evaluation

    private object EvalExpr(ASTNode node, Env env)
    {
        switch (node)
        {
            case NumberNode n: return n.Value;
            case StringNode s: return s.Value;
            case BoolNode b: return (object)b.Value;
            case NoneNode: return null;
            case NameNode nm: return env.Get(nm.Name);

            case AttrNode at:
                return ResolveAttr(EvalExpr(at.Obj, env), at.Attr);

            case IndexNode idx:
                {
                    var obj = EvalExpr(idx.Obj, env);
                    var key = EvalExpr(idx.Key, env);
                    if (obj is List<object> list && key is double d) return list[(int)d];
                    if (obj is Dictionary<object, object> dict) return dict[key];
                    return null;
                }

            case ListNode ln:
                {
                    var result = new List<object>();
                    foreach (var item in ln.Items) result.Add(EvalExpr(item, env));
                    return result;
                }

            case BinOpNode bin:
                return ApplyOp(bin.Op, EvalExpr(bin.Left, env), EvalExpr(bin.Right, env));

            case UnaryOpNode u:
                {
                    var val = EvalExpr(u.Operand, env);
                    if (u.Op == "-") return -(double)ToDouble(val);
                    return (object)(!IsTruthy(val));
                }

            case CallNode call:
                return CallImmediate(call, env);

            default:
                throw new Exception("Unknown node: " + node.GetType().Name);
        }
    }

    private object CallImmediate(CallNode call, Env env)
    {
        string name = FuncName(call.Func);
        var args = call.Args;

        switch (name)
        {
            case "can_harvest": return (object)_drone.CanHarvest();
            case "can_move": return (object)_drone.CanMove(ToDir(EvalExpr(args[0], env)));
            case "get_entity_type": return _drone.GetEntityType();
            case "get_ground_type": return _drone.GetGroundType();
            case "get_pos_x": return (object)(double)_drone.GetPosX();
            case "get_pos_y": return (object)(double)_drone.GetPosY();
            case "get_world_size": return (object)(double)_drone.GetWorldSize();
            case "get_water": return (object)(double)_drone.GetWater();
            case "num_items": return (object)(double)_drone.NumItems(ToItem(EvalExpr(args[0], env)));
            case "num_unlocked": return (object)(double)_drone.NumUnlocked(ToUnlock(EvalExpr(args[0], env)));
            case "measure": return (object)(double)_drone.Measure();

            case "range":
                {
                    int start = 0, stop, step = 1;
                    if (args.Count == 1) stop = ToInt(EvalExpr(args[0], env));
                    else { start = ToInt(EvalExpr(args[0], env)); stop = ToInt(EvalExpr(args[1], env)); }
                    if (args.Count >= 3) step = ToInt(EvalExpr(args[2], env));

                    if (step == 0)
                        throw new Exception(
                            "range() với step = 0 sẽ không bao giờ dừng. Hãy dùng step khác 0.");

                    // FIX: chặn range() quá lớn (vd range(999999999)) - nếu không
                    // chặn, List sẽ được tạo NGAY LẬP TỨC (không qua coroutine, không
                    // yield được) → treo/crash trước khi kịp chạy vòng lặp for.
                    long count = (long)Math.Ceiling((double)(stop - start) / step);
                    if (count > MAX_RANGE_SIZE)
                        throw new Exception(
                            $"range() quá lớn (~{count:N0} phần tử, tối đa " +
                            $"{MAX_RANGE_SIZE:N0}). Hãy dùng số nhỏ hơn, hoặc " +
                            "dùng while True: nếu muốn chạy vô hạn.");

                    var list = new List<object>();
                    for (int i = start; step > 0 ? i < stop : i > stop; i += step)
                        list.Add((object)(double)i);
                    return list;
                }

            case "len":
                return (object)(double)ToList(EvalExpr(args[0], env)).Count;

            case "min":
                if (args.Count == 1) return MinList(ToList(EvalExpr(args[0], env)));
                return (object)Math.Min(ToDouble(EvalExpr(args[0], env)), ToDouble(EvalExpr(args[1], env)));

            case "max":
                if (args.Count == 1) return MaxList(ToList(EvalExpr(args[0], env)));
                return (object)Math.Max(ToDouble(EvalExpr(args[0], env)), ToDouble(EvalExpr(args[1], env)));

            case "abs":
                return (object)Math.Abs(ToDouble(EvalExpr(args[0], env)));

            case "print":
            case "quick_print":
                {
                    var parts = new System.Text.StringBuilder();
                    foreach (var a in args)
                    {
                        if (parts.Length > 0) parts.Append(" ");
                        parts.Append(EvalExpr(a, env) ?? "None");
                    }
                    string msg = parts.ToString();

                    // FIX: print() trước đây chỉ vào Debug.Log (chỉ thấy được
                    // trong Unity Editor, KHÔNG ai xem được trên bản WebGL đã
                    // build). Giờ bắn thêm qua _onPrint để GameUI hiện lên log
                    // box trong game - đây là công cụ debug cơ bản nhất của
                    // một ngôn ngữ lập trình, học sinh phải thấy được kết quả.
                    Debug.Log("[Script] " + msg);
                    _onPrint?.Invoke(msg);
                    return null;
                }

            default:
                {
                    // FIX: user func được gọi trong expression context → cần trả về value
                    // Trước đây: luôn trả về null → if should_till(): không bao giờ đúng
                    object fn = null;
                    try { fn = env.Get(name); } catch { return null; }
                    if (fn is UserFunc uf)
                    {
                        var argVals = args.ConvertAll(a => EvalExpr(a, env));
                        return CallUserFuncSync(uf, argVals);
                    }
                    return null;
                }
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────
    #region Loop safety valve

    /// <summary>
    /// Gọi ở đầu MỖI vòng lặp (while/for). Có 2 nhiệm vụ:
    /// 1. Nhường 1 frame cho Unity mỗi PERIODIC_YIELD_EVERY bước, giữ
    ///    game mượt kể cả khi script đang tính toán nặng.
    /// 2. Nếu vòng lặp chạy quá MAX_STEPS_NO_ACTION bước MÀ KHÔNG có
    ///    hành động game nào (move/harvest/plant/...) thì báo lỗi và
    ///    tự dừng - đây mới là dấu hiệu thật của vòng lặp vô hạn bug,
    ///    KHÔNG áp dụng cho while True: harvest(); move(North) bình
    ///    thường vì mỗi hành động game sẽ reset bộ đếm này về 0.
    /// </summary>
    private IEnumerator LoopSafetyTick()
    {
        _stepsSincePeriodicYield++;
        _stepsSinceGameAction++;

        if (_stepsSinceGameAction > MAX_STEPS_NO_ACTION)
            throw new Exception(
                "[Vòng lặp vô hạn] Script chạy quá lâu mà không có hành động " +
                "nào (move/harvest/plant/till/use_item/clear). Script đã tự " +
                "dừng để tránh treo game. Kiểm tra lại điều kiện dừng vòng lặp.");

        if (_stepsSincePeriodicYield >= PERIODIC_YIELD_EVERY)
        {
            _stepsSincePeriodicYield = 0;
            yield return null;   // nhường 1 frame, không chặn Unity
        }
    }

    #endregion

    // ─────────────────────────────────────────────────────────
    #region Helpers

    private static bool IsTruthy(object v)
    {
        if (v == null) return false;
        if (v is bool b) return b;
        if (v is double d) return d != 0;
        if (v is string s) return s.Length > 0;
        return true;
    }

    private static object ApplyOp(string op, object a, object b)
    {
        if (op == "+" && a is string sa) return sa + (b ?? "");
        if (op == "and") return (object)(IsTruthy(a) && IsTruthy(b));
        if (op == "or") return (object)(IsTruthy(a) || IsTruthy(b));

        double da = ToDouble(a), db = ToDouble(b);
        switch (op)
        {
            case "+": return (object)(da + db);
            case "-": return (object)(da - db);
            case "*": return (object)(da * db);
            case "/": return db != 0 ? (object)(da / db) : (object)0.0;
            case "%": return (object)(da % db);
            case "**": return (object)Math.Pow(da, db);
            case "//": return (object)Math.Floor(da / db);
            case "==": return (object)(Math.Abs(da - db) < 1e-9);
            case "!=": return (object)(Math.Abs(da - db) >= 1e-9);
            case "<": return (object)(da < db);
            case ">": return (object)(da > db);
            case "<=": return (object)(da <= db);
            case ">=": return (object)(da >= db);
            default: throw new Exception("Unknown op: " + op);
        }
    }

    private static double ToDouble(object v)
    {
        if (v is double d) return d;
        if (v is bool b) return b ? 1 : 0;
        return Convert.ToDouble(v);
    }
    private static int ToInt(object v) => (int)ToDouble(v);
    private static List<object> ToList(object v) => v as List<object> ?? new List<object>();

    private static object MinList(List<object> l)
    {
        double m = double.MaxValue;
        foreach (var v in l) m = Math.Min(m, ToDouble(v));
        return (object)m;
    }
    private static object MaxList(List<object> l)
    {
        double m = double.MinValue;
        foreach (var v in l) m = Math.Max(m, ToDouble(v));
        return (object)m;
    }

    private static string FuncName(ASTNode n)
    {
        if (n is NameNode nn) return nn.Name;
        if (n is AttrNode at) return FuncName(at.Obj) + "." + at.Attr;
        return "";
    }

    private static object ResolveAttr(object obj, string attr)
    {
        if (obj is NS ns)
        {
            switch (ns.Name)
            {
                case "Items": return (object)(ItemType)Enum.Parse(typeof(ItemType), attr);
                case "Entities": return (object)(EntityType)Enum.Parse(typeof(EntityType), attr);
                case "Grounds": return (object)(GroundType)Enum.Parse(typeof(GroundType), attr);
                case "Unlocks": return (object)(UnlockType)Enum.Parse(typeof(UnlockType), attr);
            }
        }
        throw new Exception("Cannot get attr '" + attr + "' on " + obj);
    }

    private static Direction ToDir(object v) { if (v is Direction d) return d; return (Direction)Enum.Parse(typeof(Direction), v.ToString()); }
    private static EntityType ToEntity(object v) { if (v is EntityType e) return e; return (EntityType)Enum.Parse(typeof(EntityType), v.ToString()); }
    private static ItemType ToItem(object v) { if (v is ItemType it) return it; return (ItemType)Enum.Parse(typeof(ItemType), v.ToString()); }
    private static UnlockType ToUnlock(object v) { if (v is UnlockType u) return u; return (UnlockType)Enum.Parse(typeof(UnlockType), v.ToString()); }

    #endregion
}

// ── Namespace placeholder ─────────────────────────────────────
public class NS { public string Name; public NS(string n) => Name = n; }