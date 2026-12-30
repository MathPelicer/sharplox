using sharplox.Expressions;
using static sharplox.Expressions.Stmt;

namespace sharplox;

public class Interpreter : Expr.IVisitor<object>, Stmt.IVisitor<object>
{
    public static readonly Environment globals = new();
    private Environment environment = globals;

    private readonly Dictionary<Expr, int> locals = [];

    public Interpreter()
    {
        globals.Define("clock", new ClockNativeFunction());
    }

    public void Interpret(List<Stmt> statements)
    {
        try
        {
            foreach (var stmt in statements)
            {
                Execute(stmt);
            }
        }
        catch (RuntimeError err)
        {
            Program.RuntimeError(err);
            throw;
        }
    }

    public void InterpretRepl(List<Stmt> statements)
    {
        try
        {
            foreach (var stmt in statements)
            {
                if(stmt.GetType().ToString() == "sharplox.Expressions.Stmt+Expression")
                {
                    object obj = VisitExpressionStmtRepl((Expression)stmt);
                    Console.WriteLine(obj);
                }
                else
                {
                    Execute(stmt);
                }
            }
        }
        catch (RuntimeError err)
        {
            Program.RuntimeError(err);
            throw;
        }
    }

    private void Execute(Stmt stmt)
    {
        stmt.Accept(this);
    }

    internal void Resolve(Expr expr, int depth)
    {
        locals[expr] = depth;
    }

    public object VisitAssignExpr(Expr.Assign expr)
    {
        object value = Evaluate(expr._value);

        var isFound = locals.TryGetValue(expr, out var distance);

        if (isFound)
        {
            environment.AssignAt(distance, expr._name, value);
        }
        else
        {
            globals.Assign(expr._name, value);
        }

        return value;
    }

    public object VisitBinaryExpr(Expr.Binary expr)
    {
        object left = Evaluate(expr._left);
        object right = Evaluate(expr._right);

        switch (expr._op.tokenType)
        {
            case TokenType.EQUAL_EQUAL:
                return IsEqual(left, right);
            case TokenType.BANG_EQUAL:
                return !IsEqual(left, right);
            case TokenType.GREATER:
                CheckNumberOperands(expr._op, left, right);
                return (double)left > (double)right;
            case TokenType.GREATER_EQUAL:
                CheckNumberOperands(expr._op, left, right);
                return (double)left >= (double)right;
            case TokenType.LESS:
                CheckNumberOperands(expr._op, left, right);
                return (double)left < (double)right;
            case TokenType.LESS_EQUAL:
                CheckNumberOperands(expr._op, left, right);
                return (double)left <= (double)right;
            case TokenType.PLUS:
                if(left is double doubleLeft && right is double doubleRight)
                {
                    return doubleLeft + doubleRight;
                }

                if(left is string strLeft && right is string strRight)
                {
                    return strLeft + strRight;
                }

                throw new RuntimeError(expr._op, "Operands must be two numbers or two strings.");
            case TokenType.MINUS:
                CheckNumberOperands(expr._op, left, right);
                return (double)left - (double)right;
            case TokenType.SLASH:
                CheckNumberOperands(expr._op, left, right);
                IsNotDivisedByZero(expr._op, right);
                return (double)left / (double)right;
            case TokenType.STAR:
                CheckNumberOperands(expr._op, left, right);
                return (double)left * (double)right; 
        }

        return null;
    }

    public object VisitGroupingExpr(Expr.Grouping expr)
    {
        return Evaluate(expr._expression);
    }

    public object VisitLiteralExpr(Expr.Literal expr)
    {
        return expr._value;
    }

    public object VisitUnaryExpr(Expr.Unary expr)
    {
        Object right = Evaluate(expr._right);

        switch (expr._op.tokenType)
        {
            case TokenType.MINUS:
                CheckNumberOperand(expr._op, right);
                return -(double)right;
            case TokenType.BANG:
                return !IsTruthy(right);
        }

        return null;
    }

    public object VisitVariableExpr(Expr.Variable expr)
    {
        return LookUpVariable(expr._name, expr);
    }

    private object LookUpVariable(Token name, Expr expr)
    {
        var isFound = locals.TryGetValue(expr, out var distance);
        if(isFound)
        {
            return environment.GetAt(distance, name.lexeme);
        }
        else
        {
            return globals.Get(name);
        }
    }

    public object VisitLogicalExpr(Expr.Logical expr)
    {
        object left = Evaluate(expr._left);

        if(expr._op.tokenType == TokenType.OR)
        {
            if (IsTruthy(left))
            {
                return left;
            }
        }
        else
        {
            if (IsTruthy(left))
            {
                return left;
            }
        }

        return Evaluate(expr._right);
    }

    public object VisitCallExpr(Expr.Call expr)
    {
        object callee = Evaluate(expr._callee);
        List<object> arguments = [];
        
        foreach (var argument in expr._arguments)
        {
            arguments.Add(Evaluate(argument));
        }

        if(callee is not ISharploxCallable callable)
        {
            throw new RuntimeError(expr._paren, "Can only call functions and classes");
        }

        ISharploxCallable function = (ISharploxCallable)callee;

        if(arguments.Count != function.Arity())
        {
            throw new RuntimeError(expr._paren, $"Expect {function.Arity()} arguments but got {arguments.Count}.");
        }
        return function.Call(this, arguments);
    }

    public object VisitGetExpr(Expr.Get expr)
    {
        object obj = Evaluate(expr._obj);

        if(obj is LoxInstance instance)
        {
            return instance.Get(expr._name);
        }

        return new RuntimeError(expr._name, "Only instances have properties.");
    }

    public object VisitSetExpr(Expr.Set expr)
    {
        object obj = Evaluate(expr._obj);

        if(obj is not LoxInstance)
        {
            throw new RuntimeError(expr._name, "Only instances have fields.");
        }

        object value = Evaluate(expr._value);
        ((LoxInstance)obj).Set(expr._name, value);
        
        return value;
    }

    public object VisitThisExpr(Expr.This expr)
    {
        return LookUpVariable(expr._keyword, expr);
    }

    public object VisitExpressionStmtRepl(Stmt.Expression stmt)
    {
        return Evaluate(stmt._expression);
    }

    public object VisitExpressionStmt(Stmt.Expression stmt)
    {
        Evaluate(stmt._expression);
        return null;
    }

    public object VisitPrintStmt(Stmt.Print stmt)
    {
        object value = Evaluate(stmt._expression);
        Console.WriteLine(Stringify(value));

        return null;
    }

    public object VisitVarStmt(Stmt.Var stmt)
    {
        object value = null;

        if(stmt._initializer != null)
        {
            value = Evaluate(stmt._initializer);
        }

        environment.Define(stmt._name.lexeme, value);

        return null;
    }

    public object VisitBlockStmt(Stmt.Block stmt)
    {
        ExecuteBlock(stmt._statements, new Environment(environment));
        return null;
    }

    public object VisitIfStmt(If stmt)
    {
        if (IsTruthy(Evaluate(stmt._condition)))
        {
            Execute(stmt._thenBranch);
        }
        else if(stmt._elseBranch is not null)
        {
            Execute(stmt._elseBranch);
        }

        return null;
    }

    public object VisitWhileStmt(While stmt)
    {
        while (IsTruthy(Evaluate(stmt._condition)))
        {
            Execute(stmt._body);
        }

        return null;
    }

    public void ExecuteBlock(List<Stmt> statements, Environment environment)
    {
        // set global environment to this variable
        Environment previous = this.environment;

        try
        {
            // now the global one is the scoped env
            this.environment = environment;

            foreach (var statement in statements)
            {
                Execute(statement);
            }
        }
        finally
        {
            // than the global becomes the outer env.
            this.environment = previous;
        }
    }

    public object VisitFunctionStmt(Function stmt)
    {
        LoxFunction function = new(stmt, environment, false);
        environment.Define(stmt._name.lexeme, function);
        return null;
    }

    public object VisitReturnStmt(Stmt.Return stmt)
    {
        object value = null;
        
        if(stmt._value is not null)
        {
            value = Evaluate(stmt._value);
        }

        throw new Return(value);
    }

    public object VisitClassStmt(Class stmt)
    {
        object? superclass = null;

        if(stmt._superclass != null)
        {
            superclass = Evaluate(stmt._superclass);

            if(superclass is not LoxClass)
            {
                throw new RuntimeError(stmt._superclass._name, "Superclass must be a class");
            }
        }

        environment.Define(stmt._name.lexeme, null);

        if(stmt._superclass != null)
        {
            environment = new Environment(environment);
            environment.Define("super", superclass);
        }

        Dictionary<string, LoxFunction> methods = [];
        foreach (Function method in stmt._methods)
        {
            LoxFunction function = new(method, environment, method._name.lexeme.Equals("init"));
            methods[method._name.lexeme] = function;
        }

        LoxClass loxClass = new(stmt._name.lexeme, (LoxClass)superclass, methods);

        if(superclass != null)
        {
            environment = environment.enclosing;
        }
        
        environment.Assign(stmt._name, loxClass);

        return null;
    }

    public object VisitSuperExpr(Expr.Super expr)
    {
        var isFound = locals.TryGetValue(expr, out var distance);

        if (isFound)
        {
            LoxClass superclass = (LoxClass)environment.GetAt(distance, "super");

            LoxInstance instance = (LoxInstance)environment.GetAt(distance - 1, "this");

            LoxFunction method = superclass.FindMethod(expr._method.lexeme) 
                ?? throw new RuntimeError(expr._method, $"Undefined property '${expr._method.lexeme}'.");
            
            return method.Bind(instance);
        }

        return null;
    }

    private bool IsTruthy(object obj)
    {
        if(obj == null)
        {
            return false;
        }
        if(obj is bool boolObj)
        {
            return boolObj;
        }
        return true;
    }

    private Object Evaluate(Expr expr)
    {
        return expr.Accept(this);
    }

    private static bool IsEqual(object? left, object? right)
    {
        if(left == null && right == null)
        {
            return true;
        }
        
        if(left == null)
        {
            return false;
        }

        return left.Equals(right);
    }

    private void CheckNumberOperand(Token op, object operand)
    {
        if(operand is double doubleOperand)
        {
            return;
        }

        throw new RuntimeError(op, "Operand must be a number.");
    }

    private void CheckNumberOperands(Token op, object left, object right)
    {
        if(left is double leftOperand && right is double rightOperand)
        {
            return;
        }

        throw new RuntimeError(op, "Operands must be a numbers.");
    }

    private static void IsNotDivisedByZero(Token op, object right)
    {
        if(op.tokenType == TokenType.SLASH && (double)right == 0)
        {
            throw new RuntimeError(op, "You cannot divide by zero");
        }

        return;
    }

    private static string Stringify(object value)
    {
        if(value is null)
        {
            return "nil";
        }

        if(value is double doubleValue)
        {
            string text = doubleValue.ToString();

            if (text.EndsWith(".0"))
            {
                text = text.Substring(0, text.Length - 2);
            }

            return text;
        }

        return value.ToString();
    }
}