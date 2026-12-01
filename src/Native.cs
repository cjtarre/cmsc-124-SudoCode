namespace SudoCode;

// Native function implementations for SudoCode

internal class TypeOf : ICallable {
    public int Arity => 1;

    public object? Call(Evaluator evaluator, IReadOnlyList<object?> arguments, Token callToken) {
        return arguments[0] switch {
            null => "NIL",
            bool => "BOOLEAN",
            double => "NUMBER",
            string => "STRING",
            ICallable => "SUBROUTINE",
            _ => "UNKNOWN"
        };
    }

    public override string ToString() => "<native typeof>";
}

internal static class NativeFunctions {
    public static void Register(SudoEnvironment env) {
        Define(env, "TYPEOF", new TypeOf());
    }

    // Idempotent: silently skip if already defined (allows REPL re-entry)
    private static void Define(SudoEnvironment env, string name, ICallable fn) {
        env.TryDefine(name, fn);
    }
}