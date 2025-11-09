using System;
using System.Collections.Generic;

namespace Compiler
{
    class Program
    {
        static void Main(string[] args)
        {
            // Sample program to parse
            string source = @"
// Global variables
int globalCounter;
string appName = ""MyApp"";

// Simple function
int add(int a, int b) {
    return a + b;
}

// Function with array parameter
int sum(int arr[], int size) {
    var total = 0;
    var i = 0;
    while (i < size) {
        total = total + arr[i];
        i = i + 1;
    }
    return total;
}

// String manipulation
string greet(string name) {
    var greeting = ""Hello, "" + name + ""!"";
    return greeting;
}

// Main entry point
void main() {
    globalCounter = 0;

    // Type inference
    var result = add(5, 10);
    var message = greet(""World"");

    // Array
    int numbers[5] = {1, 2, 3, 4, 5};
    var total = sum(numbers, 5);

    // String operations
    var first = message[0];      // 'H'
    var slice = message[0:5];    // ""Hello""

    // Control flow
    if (result > 10) {
        globalCounter = globalCounter + 1;
    } else {
        globalCounter = 0;
    }

    // Char arithmetic
    var letter = 'A';
    var next = letter + 1;  // 'B'
}
";

            try
            {
                Console.WriteLine("=== LEXER OUTPUT ===\n");

                // Lexical analysis
                Lexer lexer = new Lexer(source);
                List<Token> tokens = lexer.ScanTokens();

                Console.WriteLine($"Generated {tokens.Count} tokens:\n");
                foreach (var token in tokens)
                {
                    if (token.Type != TokenType.EOF)
                    {
                        Console.WriteLine(token);
                    }
                }

                Console.WriteLine("\n=== PARSER OUTPUT ===\n");

                // Parsing
                Parser parser = new Parser(tokens);
                Program ast = parser.Parse();

                Console.WriteLine($"Successfully parsed program with {ast.Declarations.Count} declarations:\n");

                foreach (var decl in ast.Declarations)
                {
                    PrintDeclaration(decl, 0);
                }

                Console.WriteLine("\n=== SUCCESS ===");
                Console.WriteLine("Lexer and Parser completed successfully!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n=== ERROR ===");
                Console.WriteLine(ex.Message);
                return;
            }
        }

        static void PrintDeclaration(Declaration decl, int indent)
        {
            string indentation = new string(' ', indent * 2);

            if (decl is VarDeclaration varDecl)
            {
                if (varDecl.IsInferred)
                {
                    Console.WriteLine($"{indentation}var {varDecl.Name} = <expression>");
                }
                else
                {
                    Console.WriteLine($"{indentation}{varDecl.Type} {varDecl.Name}" +
                        (varDecl.Initializer != null ? " = <expression>" : ""));
                }
            }
            else if (decl is ArrayDeclaration arrDecl)
            {
                Console.WriteLine($"{indentation}{arrDecl.ElementType} {arrDecl.Name}[{arrDecl.Size}]" +
                    (arrDecl.Initializer != null ? " = {...}" : ""));
            }
            else if (decl is FunctionDeclaration funcDecl)
            {
                Console.Write($"{indentation}{funcDecl.ReturnType} {funcDecl.Name}(");
                for (int i = 0; i < funcDecl.Parameters.Count; i++)
                {
                    var param = funcDecl.Parameters[i];
                    Console.Write($"{param.Type} {param.Name}{(param.IsArray ? "[]" : "")}");
                    if (i < funcDecl.Parameters.Count - 1)
                        Console.Write(", ");
                }
                Console.WriteLine($") {{ {funcDecl.Body.Statements.Count} statements }}");
            }
        }
    }
}
