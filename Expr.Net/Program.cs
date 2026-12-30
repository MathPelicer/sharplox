internal class Program
{
    private static void Main(string[] args)
    {
        if(args.Length != 1)
        {
            Console.WriteLine("Usage GenerateAST <output directory>");
            Environment.Exit(64);
        }

        string outputDir = args[0];

        DefineAst(outputDir, "Expr", [
            "Assign : Token name, Expr value",
            "Binary : Expr left, Token op, Expr right",
            "Call : Expr callee, Token paren, List<Expr> arguments",
            "Get: Expr obj, Token name",
            "Set: Expr obj, Token name, Expr value",
            "Super: Token keyword, Token method",
            "This: Token keyword",
            "Grouping: Expr expression",
            "Literal: Object value",
            "Logical: Expr left, Token op, Expr right",
            "Unary: Token op, Expr right",
            "Variable: Token name"
        ]);

        DefineAst(outputDir, "Stmt", [
            "Block: List<Stmt> statements",
            "Class: Token name, Expr.Variable superclass, List<Stmt.Function> methods",
            "Expression : Expr expression",
            "Function: Token name, List<Token> parameters, List<Stmt> body", 
            "If: Expr condition, Stmt thenBranch, Stmt elseBranch",
            "Print: Expr expression",
            "While: Expr condition, Stmt body",
            "Var: Token name, Expr initializer",
            "Return: Token keyword, Expr value"
        ]);
    }

    private static void DefineAst(string outputDir, string baseName, List<string> types)
    {
        string path = $"{outputDir}/{baseName}.cs";

        var writer = new StreamWriter(path);

        writer.WriteLine("namespace sharplox.Expressions;");
        writer.WriteLine();
        writer.WriteLine($"public abstract class {baseName}" + "{");

        writer.WriteLine();
        writer.WriteLine("    public abstract T Accept<T>(IVisitor<T> visitor);");
        writer.WriteLine();

        DefineVisitor(writer, baseName, types);

        foreach(var type in types)
        {
            string className = type.Split(":")[0].Trim();
            string fields = type.Split(":")[1].Trim();

            DefineType(writer, baseName, className, fields);
        }

        writer.WriteLine("}");
        writer.Flush();
    }

    public static void DefineType(StreamWriter writer, string baseName, string className, string fieldList)
    {
        writer.WriteLine($"    public class {className}({fieldList}) : {baseName}");
        writer.WriteLine("    {");

        string[] fields = fieldList.Split(", ");

        foreach(var field in fields)
        {
            string type = field.Split(" ")[0];
            string name = field.Split(" ")[1];
            writer.WriteLine($"        public readonly {type} _{name} = {name};");
        }

        writer.WriteLine("");
        writer.WriteLine("        public override T Accept<T>(IVisitor<T> visitor){");
        writer.WriteLine($"            return visitor.Visit{className}{baseName}(this);");
        writer.WriteLine("        }");
        

        writer.WriteLine("    }");
    }

    public static void DefineVisitor(StreamWriter writer, string baseName, List<string> types)
    {
        writer.WriteLine("    public interface IVisitor<T>{");

        foreach(var type in types)
        {
            string typeName = type.Split(":")[0].Trim();
            writer.WriteLine($"        T Visit{typeName}{baseName}({typeName} {baseName.ToLower()});");    
        }

        writer.WriteLine("    }");
        writer.WriteLine();
    }
}