using System.Text;
using sharplox.Expressions;

namespace sharplox;

public class AstPrinter : Expr.IVisitor<string>
{
    public string Print(Expr expr)
    {
        return expr.Accept(this);    
    }

    public string VisitAssignExpr(Expr.Assign expr)
    {
        throw new NotImplementedException();
    }

    public string VisitBinaryExpr(Expr.Binary expr)
    {
        return Parenthesize(expr._op.lexeme, expr._left, expr._right);
    }

    public string VisitCallExpr(Expr.Call expr)
    {
        throw new NotImplementedException();
    }

    public string VisitGetExpr(Expr.Get expr)
    {
        throw new NotImplementedException();
    }

    public string VisitGroupingExpr(Expr.Grouping expr)
    {
        return Parenthesize("group", expr._expression);
    }

    public string VisitLiteralExpr(Expr.Literal expr)
    {
        if(expr._value == null)
        {
            return "nil";
        }

        return expr._value.ToString();
    }

    public string VisitLogicalExpr(Expr.Logical expr)
    {
        throw new NotImplementedException();
    }

    public string VisitSetExpr(Expr.Set expr)
    {
        throw new NotImplementedException();
    }

    public string VisitSuperExpr(Expr.Super expr)
    {
        throw new NotImplementedException();
    }

    public string VisitThisExpr(Expr.This expr)
    {
        throw new NotImplementedException();
    }

    public string VisitUnaryExpr(Expr.Unary expr)
    {
        return Parenthesize(expr._op.lexeme, expr._right);
    }

    public string VisitVariableExpr(Expr.Variable expr)
    {
        throw new NotImplementedException();
    }

    private string Parenthesize(string name, params Expr[] exprs)
    {
        StringBuilder stringBuilder = new();
        stringBuilder.Append('(').Append(name);

        foreach (Expr expr in exprs)
        {
            stringBuilder.Append(' ');
            stringBuilder.Append(expr.Accept(this));
        }

        stringBuilder.Append(')');

        return stringBuilder.ToString();
    }
}
