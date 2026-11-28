// Represent a user-defined function or procedure at runtime.
class UserCallable {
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

    public override string ToString() =>
        $"<{Declaration.Type.ToString().ToLowerInvariant()} {Declaration.Name.Lexeme}>";
}
