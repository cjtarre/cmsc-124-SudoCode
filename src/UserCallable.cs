// Represent a user-defined function or procedure at runtime.
public class UserCallable : ICallable {
    public Statement.Subroutine Declaration { get; }

    // Retain the defining environment for lexical scope.
    public SudoEnvironment Closure { get; }

    public UserCallable(
        Statement.Subroutine declaration,
        SudoEnvironment closure
    ) {
        Declaration = declaration;
        Closure = closure;
    }

    public int Arity => Declaration.Parameters.Count;

    public object? Call(
        Evaluator evaluator,
        IReadOnlyList<object?> arguments,
        Token callToken
    ) => evaluator.ExecuteSubroutine(this, arguments);

    public override string ToString() =>
        $"<{Declaration.Type.ToString().ToLowerInvariant()} {Declaration.Name.Lexeme}>";
}
