using System;
using System.Collections.Generic;
using System.Text;

namespace Compiler
{
    /// <summary>
    /// Lexical analyzer that converts source code into tokens
    /// </summary>
    public class Lexer
    {
        private readonly string source;
        private readonly List<Token> tokens = new List<Token>();
        private int start = 0;
        private int current = 0;
        private int line = 1;
        private int column = 1;

        private static readonly Dictionary<string, TokenType> keywords = new Dictionary<string, TokenType>
        {
            { "int", TokenType.INT },
            { "char", TokenType.CHAR },
            { "string", TokenType.STRING },
            { "bool", TokenType.BOOL },
            { "void", TokenType.VOID },
            { "var", TokenType.VAR },
            { "if", TokenType.IF },
            { "else", TokenType.ELSE },
            { "while", TokenType.WHILE },
            { "return", TokenType.RETURN },
            { "true", TokenType.TRUE },
            { "false", TokenType.FALSE }
        };

        public Lexer(string source)
        {
            this.source = source;
        }

        public List<Token> ScanTokens()
        {
            while (!IsAtEnd())
            {
                start = current;
                ScanToken();
            }

            tokens.Add(new Token(TokenType.EOF, "", null, line, column));
            return tokens;
        }

        private void ScanToken()
        {
            char c = Advance();

            switch (c)
            {
                // Single character tokens
                case '(': AddToken(TokenType.LEFT_PAREN); break;
                case ')': AddToken(TokenType.RIGHT_PAREN); break;
                case '{': AddToken(TokenType.LEFT_BRACE); break;
                case '}': AddToken(TokenType.RIGHT_BRACE); break;
                case '[': AddToken(TokenType.LEFT_BRACKET); break;
                case ']': AddToken(TokenType.RIGHT_BRACKET); break;
                case ',': AddToken(TokenType.COMMA); break;
                case ';': AddToken(TokenType.SEMICOLON); break;
                case ':': AddToken(TokenType.COLON); break;
                case '+': AddToken(TokenType.PLUS); break;
                case '-': AddToken(TokenType.MINUS); break;
                case '*': AddToken(TokenType.STAR); break;
                case '%': AddToken(TokenType.PERCENT); break;

                // Two character tokens
                case '!':
                    AddToken(Match('=') ? TokenType.BANG_EQUAL : TokenType.BANG);
                    break;
                case '=':
                    AddToken(Match('=') ? TokenType.EQUAL_EQUAL : TokenType.EQUAL);
                    break;
                case '<':
                    AddToken(Match('=') ? TokenType.LESS_EQUAL : TokenType.LESS);
                    break;
                case '>':
                    AddToken(Match('=') ? TokenType.GREATER_EQUAL : TokenType.GREATER);
                    break;
                case '&':
                    if (Match('&'))
                        AddToken(TokenType.AND_AND);
                    else
                        Error(line, column, "Unexpected character '&'. Did you mean '&&'?");
                    break;
                case '|':
                    if (Match('|'))
                        AddToken(TokenType.OR_OR);
                    else
                        Error(line, column, "Unexpected character '|'. Did you mean '||'?");
                    break;

                // Comments
                case '/':
                    if (Match('/'))
                    {
                        // Comment goes until end of line
                        while (Peek() != '\n' && !IsAtEnd())
                            Advance();
                    }
                    else
                    {
                        AddToken(TokenType.SLASH);
                    }
                    break;

                // Whitespace
                case ' ':
                case '\r':
                case '\t':
                    // Ignore whitespace
                    break;

                case '\n':
                    line++;
                    column = 1;
                    break;

                // String literals
                case '"':
                    ScanString();
                    break;

                // Char literals
                case '\'':
                    ScanChar();
                    break;

                default:
                    if (IsDigit(c))
                    {
                        ScanNumber();
                    }
                    else if (IsAlpha(c))
                    {
                        ScanIdentifier();
                    }
                    else
                    {
                        Error(line, column - 1, $"Unexpected character '{c}'");
                    }
                    break;
            }
        }

        private void ScanString()
        {
            int startLine = line;
            int startColumn = column - 1;
            StringBuilder value = new StringBuilder();

            while (Peek() != '"' && !IsAtEnd())
            {
                if (Peek() == '\n')
                {
                    line++;
                    column = 0;
                }

                if (Peek() == '\\')
                {
                    Advance(); // consume backslash
                    if (IsAtEnd())
                    {
                        Error(startLine, startColumn, "Unterminated string literal");
                        return;
                    }

                    char escaped = Advance();
                    switch (escaped)
                    {
                        case 'n': value.Append('\n'); break;
                        case 't': value.Append('\t'); break;
                        case 'r': value.Append('\r'); break;
                        case '\\': value.Append('\\'); break;
                        case '"': value.Append('"'); break;
                        case '\'': value.Append('\''); break;
                        case '0': value.Append('\0'); break;
                        default:
                            Error(line, column - 1, $"Invalid escape sequence '\\{escaped}'");
                            break;
                    }
                }
                else
                {
                    value.Append(Advance());
                }
            }

            if (IsAtEnd())
            {
                Error(startLine, startColumn, "Unterminated string literal");
                return;
            }

            // Closing "
            Advance();

            AddToken(TokenType.STRING_LITERAL, value.ToString());
        }

        private void ScanChar()
        {
            int startLine = line;
            int startColumn = column - 1;

            if (IsAtEnd())
            {
                Error(startLine, startColumn, "Unterminated character literal");
                return;
            }

            char value;

            if (Peek() == '\\')
            {
                Advance(); // consume backslash
                if (IsAtEnd())
                {
                    Error(startLine, startColumn, "Unterminated character literal");
                    return;
                }

                char escaped = Advance();
                value = escaped switch
                {
                    'n' => '\n',
                    't' => '\t',
                    'r' => '\r',
                    '\\' => '\\',
                    '\'' => '\'',
                    '"' => '"',
                    '0' => '\0',
                    _ => throw new Exception($"Invalid escape sequence '\\{escaped}' at {line}:{column - 1}")
                };
            }
            else
            {
                value = Advance();
            }

            if (IsAtEnd() || Peek() != '\'')
            {
                Error(startLine, startColumn, "Unterminated character literal");
                return;
            }

            // Closing '
            Advance();

            AddToken(TokenType.CHAR_LITERAL, value);
        }

        private void ScanNumber()
        {
            while (IsDigit(Peek()))
                Advance();

            int value = int.Parse(source.Substring(start, current - start));
            AddToken(TokenType.INTEGER_LITERAL, value);
        }

        private void ScanIdentifier()
        {
            while (IsAlphaNumeric(Peek()))
                Advance();

            string text = source.Substring(start, current - start);
            TokenType type = keywords.ContainsKey(text) ? keywords[text] : TokenType.IDENTIFIER;

            // For true/false, store the boolean value as the literal
            object? literal = null;
            if (type == TokenType.TRUE)
                literal = true;
            else if (type == TokenType.FALSE)
                literal = false;

            AddToken(type, literal);
        }

        // Helper methods
        private bool Match(char expected)
        {
            if (IsAtEnd()) return false;
            if (source[current] != expected) return false;

            current++;
            column++;
            return true;
        }

        private char Peek()
        {
            if (IsAtEnd()) return '\0';
            return source[current];
        }

        private char PeekNext()
        {
            if (current + 1 >= source.Length) return '\0';
            return source[current + 1];
        }

        private bool IsAlpha(char c)
        {
            return (c >= 'a' && c <= 'z') ||
                   (c >= 'A' && c <= 'Z') ||
                   c == '_';
        }

        private bool IsAlphaNumeric(char c)
        {
            return IsAlpha(c) || IsDigit(c);
        }

        private bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        private bool IsAtEnd()
        {
            return current >= source.Length;
        }

        private char Advance()
        {
            column++;
            return source[current++];
        }

        private void AddToken(TokenType type, object? literal = null)
        {
            string text = source.Substring(start, current - start);
            tokens.Add(new Token(type, text, literal, line, column - (current - start)));
        }

        private void Error(int line, int column, string message)
        {
            throw new Exception($"Lexer error at {line}:{column}: {message}");
        }
    }
}
