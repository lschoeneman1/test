using System;
using System.Collections.Generic;

namespace Compiler
{
    /// <summary>
    /// Recursive descent parser that builds an AST from tokens
    /// </summary>
    public class Parser
    {
        private readonly List<Token> tokens;
        private int current = 0;

        public Parser(List<Token> tokens)
        {
            this.tokens = tokens;
        }

        /// <summary>
        /// Parse the entire program
        /// program → declaration* EOF
        /// </summary>
        public Program Parse()
        {
            List<Declaration> declarations = new List<Declaration>();

            while (!IsAtEnd())
            {
                declarations.Add(ParseDeclaration());
            }

            return new Program(declarations);
        }

        // ====================================================================
        // Declarations
        // ====================================================================

        /// <summary>
        /// declaration → varDecl | arrayDecl | functionDecl
        /// </summary>
        private Declaration ParseDeclaration()
        {
            try
            {
                // Check for 'var' keyword (type inference)
                if (Match(TokenType.VAR))
                {
                    return ParseVarDeclarationInferred();
                }

                // Otherwise, must start with a type
                if (IsType())
                {
                    TypeNode type = ParseType();
                    string name = Consume(TokenType.IDENTIFIER, "Expected identifier").Lexeme;

                    // Array declaration: type name[size]
                    if (Match(TokenType.LEFT_BRACKET))
                    {
                        return ParseArrayDeclaration(type, name);
                    }
                    // Function declaration: type name(params)
                    else if (Match(TokenType.LEFT_PAREN))
                    {
                        return ParseFunctionDeclaration(type, name);
                    }
                    // Variable declaration: type name = expr;
                    else
                    {
                        return ParseVarDeclaration(type, name);
                    }
                }

                throw Error(Peek(), "Expected declaration");
            }
            catch (Exception ex)
            {
                // Synchronize on error
                Synchronize();
                throw ex;
            }
        }

        private VarDeclaration ParseVarDeclarationInferred()
        {
            Token nameToken = Consume(TokenType.IDENTIFIER, "Expected variable name after 'var'");
            Consume(TokenType.EQUAL, "Expected '=' in var declaration with type inference");
            Expression initializer = ParseExpression();
            Consume(TokenType.SEMICOLON, "Expected ';' after variable declaration");

            var decl = new VarDeclaration(null, nameToken.Lexeme, initializer, isInferred: true);
            decl.Line = nameToken.Line;
            decl.Column = nameToken.Column;
            return decl;
        }

        private VarDeclaration ParseVarDeclaration(TypeNode type, string name)
        {
            Expression? initializer = null;

            if (Match(TokenType.EQUAL))
            {
                initializer = ParseExpression();
            }

            Consume(TokenType.SEMICOLON, "Expected ';' after variable declaration");

            return new VarDeclaration(type, name, initializer);
        }

        private ArrayDeclaration ParseArrayDeclaration(TypeNode elementType, string name)
        {
            Expression sizeExpr = ParseExpression();
            Consume(TokenType.RIGHT_BRACKET, "Expected ']' after array size");

            // Check if size is a literal integer
            if (!(sizeExpr is LiteralExpression literal && literal.Value is int))
            {
                throw Error(Previous(), "Array size must be an integer literal");
            }

            int size = (int)literal.Value;

            List<Expression>? initializer = null;

            // Optional initialization: = {1, 2, 3}
            if (Match(TokenType.EQUAL))
            {
                Consume(TokenType.LEFT_BRACE, "Expected '{' for array initializer");
                initializer = new List<Expression>();

                if (!Check(TokenType.RIGHT_BRACE))
                {
                    do
                    {
                        initializer.Add(ParseExpression());
                    } while (Match(TokenType.COMMA));
                }

                Consume(TokenType.RIGHT_BRACE, "Expected '}' after array initializer");
            }

            Consume(TokenType.SEMICOLON, "Expected ';' after array declaration");

            return new ArrayDeclaration(elementType, name, size, initializer);
        }

        private FunctionDeclaration ParseFunctionDeclaration(TypeNode returnType, string name)
        {
            List<Parameter> parameters = new List<Parameter>();

            // Parse parameters
            if (!Check(TokenType.RIGHT_PAREN))
            {
                do
                {
                    TypeNode paramType = ParseType();
                    Token paramName = Consume(TokenType.IDENTIFIER, "Expected parameter name");

                    bool isArray = false;
                    if (Match(TokenType.LEFT_BRACKET))
                    {
                        Consume(TokenType.RIGHT_BRACKET, "Expected ']' after '[' in array parameter");
                        isArray = true;
                    }

                    parameters.Add(new Parameter(paramType, paramName.Lexeme, isArray));
                } while (Match(TokenType.COMMA));
            }

            Consume(TokenType.RIGHT_PAREN, "Expected ')' after parameters");

            // Parse function body
            BlockStatement body = ParseBlockStatement();

            return new FunctionDeclaration(returnType, name, parameters, body);
        }

        // ====================================================================
        // Statements
        // ====================================================================

        private Statement ParseStatement()
        {
            if (Match(TokenType.IF))
                return ParseIfStatement();

            if (Match(TokenType.WHILE))
                return ParseWhileStatement();

            if (Match(TokenType.RETURN))
                return ParseReturnStatement();

            if (Match(TokenType.LEFT_BRACE))
                return ParseBlockStatement();

            // Check for local variable/array declarations
            if (Match(TokenType.VAR))
            {
                var decl = ParseVarDeclarationInferred();
                return new VarDeclStatement(decl);
            }

            if (IsType())
            {
                TypeNode type = ParseType();
                string name = Consume(TokenType.IDENTIFIER, "Expected identifier").Lexeme;

                if (Match(TokenType.LEFT_BRACKET))
                {
                    var arrayDecl = ParseArrayDeclaration(type, name);
                    return new ArrayDeclStatement(arrayDecl);
                }
                else
                {
                    var varDecl = ParseVarDeclaration(type, name);
                    return new VarDeclStatement(varDecl);
                }
            }

            return ParseExpressionStatement();
        }

        private IfStatement ParseIfStatement()
        {
            Consume(TokenType.LEFT_PAREN, "Expected '(' after 'if'");
            Expression condition = ParseExpression();
            Consume(TokenType.RIGHT_PAREN, "Expected ')' after if condition");

            Statement thenBranch = ParseStatement();
            Statement? elseBranch = null;

            if (Match(TokenType.ELSE))
            {
                elseBranch = ParseStatement();
            }

            return new IfStatement(condition, thenBranch, elseBranch);
        }

        private WhileStatement ParseWhileStatement()
        {
            Consume(TokenType.LEFT_PAREN, "Expected '(' after 'while'");
            Expression condition = ParseExpression();
            Consume(TokenType.RIGHT_PAREN, "Expected ')' after while condition");

            Statement body = ParseStatement();

            return new WhileStatement(condition, body);
        }

        private ReturnStatement ParseReturnStatement()
        {
            Token keyword = Previous();
            Expression? value = null;

            if (!Check(TokenType.SEMICOLON))
            {
                value = ParseExpression();
            }

            Consume(TokenType.SEMICOLON, "Expected ';' after return statement");

            return new ReturnStatement(value);
        }

        private BlockStatement ParseBlockStatement()
        {
            List<Statement> statements = new List<Statement>();

            while (!Check(TokenType.RIGHT_BRACE) && !IsAtEnd())
            {
                statements.Add(ParseStatement());
            }

            Consume(TokenType.RIGHT_BRACE, "Expected '}' after block");

            return new BlockStatement(statements);
        }

        private ExpressionStatement ParseExpressionStatement()
        {
            Expression expr = ParseExpression();
            Consume(TokenType.SEMICOLON, "Expected ';' after expression");
            return new ExpressionStatement(expr);
        }

        // ====================================================================
        // Expressions
        // ====================================================================

        private Expression ParseExpression()
        {
            return ParseAssignment();
        }

        /// <summary>
        /// assignment → IDENTIFIER '=' assignment
        ///            | IDENTIFIER '[' expression ']' '=' assignment
        ///            | logicalOr
        /// </summary>
        private Expression ParseAssignment()
        {
            Expression expr = ParseLogicalOr();

            if (Match(TokenType.EQUAL))
            {
                Token equals = Previous();
                Expression value = ParseAssignment();

                if (expr is IdentifierExpression identExpr)
                {
                    return new AssignmentExpression(identExpr.Name, value);
                }
                else if (expr is IndexExpression indexExpr)
                {
                    // Array assignment: arr[i] = value
                    if (indexExpr.Object is IdentifierExpression arrIdent)
                    {
                        return new ArrayAssignmentExpression(arrIdent.Name, indexExpr.Index, value);
                    }
                }

                throw Error(equals, "Invalid assignment target");
            }

            return expr;
        }

        /// <summary>
        /// logicalOr → logicalAnd ( '||' logicalAnd )*
        /// </summary>
        private Expression ParseLogicalOr()
        {
            Expression expr = ParseLogicalAnd();

            while (Match(TokenType.OR_OR))
            {
                Token op = Previous();
                Expression right = ParseLogicalAnd();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        /// <summary>
        /// logicalAnd → equality ( '&&' equality )*
        /// </summary>
        private Expression ParseLogicalAnd()
        {
            Expression expr = ParseEquality();

            while (Match(TokenType.AND_AND))
            {
                Token op = Previous();
                Expression right = ParseEquality();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        /// <summary>
        /// equality → comparison ( ( '==' | '!=' ) comparison )*
        /// </summary>
        private Expression ParseEquality()
        {
            Expression expr = ParseComparison();

            while (Match(TokenType.EQUAL_EQUAL, TokenType.BANG_EQUAL))
            {
                Token op = Previous();
                Expression right = ParseComparison();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        /// <summary>
        /// comparison → term ( ( '<' | '<=' | '>' | '>=' ) term )*
        /// </summary>
        private Expression ParseComparison()
        {
            Expression expr = ParseTerm();

            while (Match(TokenType.LESS, TokenType.LESS_EQUAL, TokenType.GREATER, TokenType.GREATER_EQUAL))
            {
                Token op = Previous();
                Expression right = ParseTerm();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        /// <summary>
        /// term → factor ( ( '+' | '-' ) factor )*
        /// </summary>
        private Expression ParseTerm()
        {
            Expression expr = ParseFactor();

            while (Match(TokenType.PLUS, TokenType.MINUS))
            {
                Token op = Previous();
                Expression right = ParseFactor();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        /// <summary>
        /// factor → unary ( ( '*' | '/' | '%' ) unary )*
        /// </summary>
        private Expression ParseFactor()
        {
            Expression expr = ParseUnary();

            while (Match(TokenType.STAR, TokenType.SLASH, TokenType.PERCENT))
            {
                Token op = Previous();
                Expression right = ParseUnary();
                expr = new BinaryExpression(expr, op, right);
            }

            return expr;
        }

        /// <summary>
        /// unary → ( '!' | '-' ) unary | call
        /// </summary>
        private Expression ParseUnary()
        {
            if (Match(TokenType.BANG, TokenType.MINUS))
            {
                Token op = Previous();
                Expression right = ParseUnary();
                return new UnaryExpression(op, right);
            }

            return ParseCall();
        }

        /// <summary>
        /// call → postfix ( '(' arguments? ')' )?
        /// </summary>
        private Expression ParseCall()
        {
            Expression expr = ParsePostfix();

            if (Match(TokenType.LEFT_PAREN))
            {
                List<Expression> arguments = new List<Expression>();

                if (!Check(TokenType.RIGHT_PAREN))
                {
                    do
                    {
                        arguments.Add(ParseExpression());
                    } while (Match(TokenType.COMMA));
                }

                Consume(TokenType.RIGHT_PAREN, "Expected ')' after arguments");

                if (expr is IdentifierExpression identExpr)
                {
                    return new CallExpression(identExpr.Name, arguments);
                }

                throw Error(Previous(), "Can only call functions");
            }

            return expr;
        }

        /// <summary>
        /// postfix → primary ( '[' slice ']' )*
        /// slice → expression ( ':' expression )?
        /// </summary>
        private Expression ParsePostfix()
        {
            Expression expr = ParsePrimary();

            while (Match(TokenType.LEFT_BRACKET))
            {
                Expression index = ParseExpression();

                // Check for slice: [start:end]
                if (Match(TokenType.COLON))
                {
                    Expression end = ParseExpression();
                    Consume(TokenType.RIGHT_BRACKET, "Expected ']' after slice");
                    expr = new SliceExpression(expr, index, end);
                }
                else
                {
                    Consume(TokenType.RIGHT_BRACKET, "Expected ']' after index");
                    expr = new IndexExpression(expr, index);
                }
            }

            return expr;
        }

        /// <summary>
        /// primary → literal | IDENTIFIER | '(' expression ')'
        /// </summary>
        private Expression ParsePrimary()
        {
            if (Match(TokenType.TRUE))
                return new LiteralExpression(true);

            if (Match(TokenType.FALSE))
                return new LiteralExpression(false);

            if (Match(TokenType.INTEGER_LITERAL, TokenType.CHAR_LITERAL, TokenType.STRING_LITERAL))
            {
                return new LiteralExpression(Previous().Literal);
            }

            if (Match(TokenType.IDENTIFIER))
            {
                return new IdentifierExpression(Previous().Lexeme);
            }

            if (Match(TokenType.LEFT_PAREN))
            {
                Expression expr = ParseExpression();
                Consume(TokenType.RIGHT_PAREN, "Expected ')' after expression");
                return new GroupingExpression(expr);
            }

            throw Error(Peek(), "Expected expression");
        }

        // ====================================================================
        // Helper Methods
        // ====================================================================

        private TypeNode ParseType()
        {
            if (Match(TokenType.INT))
                return new TypeNode("int");
            if (Match(TokenType.CHAR))
                return new TypeNode("char");
            if (Match(TokenType.STRING))
                return new TypeNode("string");
            if (Match(TokenType.BOOL))
                return new TypeNode("bool");
            if (Match(TokenType.VOID))
                return new TypeNode("void");

            throw Error(Peek(), "Expected type");
        }

        private bool IsType()
        {
            return Check(TokenType.INT) || Check(TokenType.CHAR) ||
                   Check(TokenType.STRING) || Check(TokenType.BOOL) ||
                   Check(TokenType.VOID);
        }

        private bool Match(params TokenType[] types)
        {
            foreach (TokenType type in types)
            {
                if (Check(type))
                {
                    Advance();
                    return true;
                }
            }
            return false;
        }

        private bool Check(TokenType type)
        {
            if (IsAtEnd()) return false;
            return Peek().Type == type;
        }

        private Token Advance()
        {
            if (!IsAtEnd()) current++;
            return Previous();
        }

        private bool IsAtEnd()
        {
            return Peek().Type == TokenType.EOF;
        }

        private Token Peek()
        {
            return tokens[current];
        }

        private Token Previous()
        {
            return tokens[current - 1];
        }

        private Token Consume(TokenType type, string message)
        {
            if (Check(type)) return Advance();
            throw Error(Peek(), message);
        }

        private Exception Error(Token token, string message)
        {
            return new Exception($"Parse error at {token.Line}:{token.Column} near '{token.Lexeme}': {message}");
        }

        private void Synchronize()
        {
            Advance();

            while (!IsAtEnd())
            {
                if (Previous().Type == TokenType.SEMICOLON) return;

                switch (Peek().Type)
                {
                    case TokenType.INT:
                    case TokenType.CHAR:
                    case TokenType.STRING:
                    case TokenType.BOOL:
                    case TokenType.VOID:
                    case TokenType.VAR:
                    case TokenType.IF:
                    case TokenType.WHILE:
                    case TokenType.RETURN:
                        return;
                }

                Advance();
            }
        }
    }
}
