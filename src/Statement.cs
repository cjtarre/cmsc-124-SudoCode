
public abstract record Statement
{
    // Evaluate an expression as a statement.
    public record Expression(Expr Value) : Statement;

    // Declare a variable with an initial value.
    public record Initialize(Token Name, Expr Initializer) : Statement;

    // Update an existing variable.
    public record Set(Token Name, Expr Value) : Statement;

    // Display the result of an expression.
    public record Print(Expr Value) : Statement;

    // Group statements within a nested scope.
    public record Block(IReadOnlyList<Statement> Statements) : Statement;

    // IF condition THEN ... [ELSE ...] END IF
    public record If(Expr Condition, Statement ThenBranch, Statement? ElseBranch) : Statement;

    // WHILE condition DO ... END WHILE
    public record While(Expr Condition, Statement Body) : Statement;

    // FOR variable IN start TO end [STEP step] DO ... END FOR
    public record For(Token Variable, Expr Start, Expr End, Expr? Step, Statement Body) : Statement;

    // REPEAT ... UNTIL condition END REPEAT
    public record Repeat(Statement Body, Expr Condition) : Statement;

    // FUNCTION/PROCEDURE name(params) ... END ...
    // Store the declaration separately from its runtime callable object.
    public record Subroutine(
        SubroutineType Type,
        Token Name,
        IReadOnlyList<Token> Parameters,
        IReadOnlyList<Statement> Body
    ) : Statement;

    // Distinguish function and procedure declarations.
    public enum SubroutineType { Function, Procedure }

    // RETURN [expression]
    // A null expression represents a bare RETURN statement.
    public record Return(Token Keyword, Expr? Value) : Statement;
}
