// Common contract for user-defined and native subroutines.
interface ICallable {
    // Number of arguments required by the callable.
    int Arity { get; }

    // Execute the callable with evaluated arguments.
    object? Call(Evaluator evaluator, IReadOnlyList<object?> arguments, Token callToken);
}
