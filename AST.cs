using System.Collections.Generic;

namespace Compiler
{
    // ============================================================================
    // Base AST Node
    // ============================================================================

    public abstract class ASTNode
    {
        public int Line { get; set; }
        public int Column { get; set; }
    }

    // ============================================================================
    // Program (Root)
    // ============================================================================

    public class Program : ASTNode
    {
        public List<Declaration> Declarations { get; set; }

        public Program(List<Declaration> declarations)
        {
            Declarations = declarations;
        }
    }

    // ============================================================================
    // Declarations
    // ============================================================================

    public abstract class Declaration : ASTNode { }

    public class VarDeclaration : Declaration
    {
        public TypeNode Type { get; set; }          // null if using 'var'
        public string Name { get; set; }
        public Expression? Initializer { get; set; }
        public bool IsInferred { get; set; }        // true if using 'var'

        public VarDeclaration(TypeNode type, string name, Expression? initializer, bool isInferred = false)
        {
            Type = type;
            Name = name;
            Initializer = initializer;
            IsInferred = isInferred;
        }
    }

    public class ArrayDeclaration : Declaration
    {
        public TypeNode ElementType { get; set; }
        public string Name { get; set; }
        public int Size { get; set; }
        public List<Expression>? Initializer { get; set; }

        public ArrayDeclaration(TypeNode elementType, string name, int size, List<Expression>? initializer = null)
        {
            ElementType = elementType;
            Name = name;
            Size = size;
            Initializer = initializer;
        }
    }

    public class FunctionDeclaration : Declaration
    {
        public TypeNode ReturnType { get; set; }
        public string Name { get; set; }
        public List<Parameter> Parameters { get; set; }
        public BlockStatement Body { get; set; }

        public FunctionDeclaration(TypeNode returnType, string name, List<Parameter> parameters, BlockStatement body)
        {
            ReturnType = returnType;
            Name = name;
            Parameters = parameters;
            Body = body;
        }
    }

    public class Parameter : ASTNode
    {
        public TypeNode Type { get; set; }
        public string Name { get; set; }
        public bool IsArray { get; set; }

        public Parameter(TypeNode type, string name, bool isArray = false)
        {
            Type = type;
            Name = name;
            IsArray = isArray;
        }
    }

    // ============================================================================
    // Type Node
    // ============================================================================

    public class TypeNode : ASTNode
    {
        public string Name { get; set; }  // "int", "char", "string", "bool", "void"

        public TypeNode(string name)
        {
            Name = name;
        }

        public override string ToString() => Name;
    }

    // ============================================================================
    // Statements
    // ============================================================================

    public abstract class Statement : ASTNode { }

    public class BlockStatement : Statement
    {
        public List<Statement> Statements { get; set; }

        public BlockStatement(List<Statement> statements)
        {
            Statements = statements;
        }
    }

    public class ExpressionStatement : Statement
    {
        public Expression Expression { get; set; }

        public ExpressionStatement(Expression expression)
        {
            Expression = expression;
        }
    }

    public class IfStatement : Statement
    {
        public Expression Condition { get; set; }
        public Statement ThenBranch { get; set; }
        public Statement? ElseBranch { get; set; }

        public IfStatement(Expression condition, Statement thenBranch, Statement? elseBranch = null)
        {
            Condition = condition;
            ThenBranch = thenBranch;
            ElseBranch = elseBranch;
        }
    }

    public class WhileStatement : Statement
    {
        public Expression Condition { get; set; }
        public Statement Body { get; set; }

        public WhileStatement(Expression condition, Statement body)
        {
            Condition = condition;
            Body = body;
        }
    }

    public class ReturnStatement : Statement
    {
        public Expression? Value { get; set; }

        public ReturnStatement(Expression? value)
        {
            Value = value;
        }
    }

    // Variable and array declarations can also appear as statements
    public class VarDeclStatement : Statement
    {
        public VarDeclaration Declaration { get; set; }

        public VarDeclStatement(VarDeclaration declaration)
        {
            Declaration = declaration;
        }
    }

    public class ArrayDeclStatement : Statement
    {
        public ArrayDeclaration Declaration { get; set; }

        public ArrayDeclStatement(ArrayDeclaration declaration)
        {
            Declaration = declaration;
        }
    }

    // ============================================================================
    // Expressions
    // ============================================================================

    public abstract class Expression : ASTNode { }

    public class BinaryExpression : Expression
    {
        public Expression Left { get; set; }
        public Token Operator { get; set; }
        public Expression Right { get; set; }

        public BinaryExpression(Expression left, Token op, Expression right)
        {
            Left = left;
            Operator = op;
            Right = right;
        }
    }

    public class UnaryExpression : Expression
    {
        public Token Operator { get; set; }
        public Expression Right { get; set; }

        public UnaryExpression(Token op, Expression right)
        {
            Operator = op;
            Right = right;
        }
    }

    public class LiteralExpression : Expression
    {
        public object Value { get; set; }

        public LiteralExpression(object value)
        {
            Value = value;
        }
    }

    public class IdentifierExpression : Expression
    {
        public string Name { get; set; }

        public IdentifierExpression(string name)
        {
            Name = name;
        }
    }

    public class AssignmentExpression : Expression
    {
        public string Name { get; set; }
        public Expression Value { get; set; }

        public AssignmentExpression(string name, Expression value)
        {
            Name = name;
            Value = value;
        }
    }

    public class CallExpression : Expression
    {
        public string FunctionName { get; set; }
        public List<Expression> Arguments { get; set; }

        public CallExpression(string functionName, List<Expression> arguments)
        {
            FunctionName = functionName;
            Arguments = arguments;
        }
    }

    public class IndexExpression : Expression
    {
        public Expression Object { get; set; }
        public Expression Index { get; set; }

        public IndexExpression(Expression obj, Expression index)
        {
            Object = obj;
            Index = index;
        }
    }

    public class SliceExpression : Expression
    {
        public Expression Object { get; set; }
        public Expression Start { get; set; }
        public Expression End { get; set; }

        public SliceExpression(Expression obj, Expression start, Expression end)
        {
            Object = obj;
            Start = start;
            End = end;
        }
    }

    public class ArrayAssignmentExpression : Expression
    {
        public string ArrayName { get; set; }
        public Expression Index { get; set; }
        public Expression Value { get; set; }

        public ArrayAssignmentExpression(string arrayName, Expression index, Expression value)
        {
            ArrayName = arrayName;
            Index = index;
            Value = value;
        }
    }

    public class GroupingExpression : Expression
    {
        public Expression Expression { get; set; }

        public GroupingExpression(Expression expression)
        {
            Expression = expression;
        }
    }
}
