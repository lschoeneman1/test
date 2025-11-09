namespace Compiler
{
    /// <summary>
    /// All token types in the language
    /// </summary>
    public enum TokenType
    {
        // Literals
        INTEGER_LITERAL,
        CHAR_LITERAL,
        STRING_LITERAL,
        TRUE,
        FALSE,

        // Identifiers and Keywords
        IDENTIFIER,

        // Keywords
        INT,
        CHAR,
        STRING,
        BOOL,
        VOID,
        VAR,
        IF,
        ELSE,
        WHILE,
        RETURN,

        // Operators
        PLUS,           // +
        MINUS,          // -
        STAR,           // *
        SLASH,          // /
        PERCENT,        // %

        EQUAL,          // =
        EQUAL_EQUAL,    // ==
        BANG,           // !
        BANG_EQUAL,     // !=
        LESS,           // <
        LESS_EQUAL,     // <=
        GREATER,        // >
        GREATER_EQUAL,  // >=

        AND_AND,        // &&
        OR_OR,          // ||

        // Delimiters
        LEFT_PAREN,     // (
        RIGHT_PAREN,    // )
        LEFT_BRACE,     // {
        RIGHT_BRACE,    // }
        LEFT_BRACKET,   // [
        RIGHT_BRACKET,  // ]
        SEMICOLON,      // ;
        COMMA,          // ,
        COLON,          // :

        // Special
        EOF
    }

    /// <summary>
    /// Represents a single token in the source code
    /// </summary>
    public class Token
    {
        public TokenType Type { get; }
        public string Lexeme { get; }
        public object? Literal { get; }
        public int Line { get; }
        public int Column { get; }

        public Token(TokenType type, string lexeme, object? literal, int line, int column)
        {
            Type = type;
            Lexeme = lexeme;
            Literal = literal;
            Line = line;
            Column = column;
        }

        public override string ToString()
        {
            return $"{Type} '{Lexeme}' {(Literal != null ? $"({Literal})" : "")} at {Line}:{Column}";
        }
    }
}
