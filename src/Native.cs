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

internal class ConvertString : ICallable {
    public int Arity => 1;

    public object? Call(Evaluator evaluator, IReadOnlyList<object?> arguments, Token callToken) {
        return Utils.StringMe(arguments[0]);		
    }

    public override string ToString() => "<native tostring>";
}

internal static class NativeFunctions {
    public static void Register(SudoEnvironment env) {
        Define(env, "TYPEOF", new TypeOf());
		Define(env, "TOSTRING", new ConvertString());
    }

    // Idempotent: silently skip if already defined (allows REPL re-entry)
    private static void Define(SudoEnvironment env, string name, ICallable fn) {
        env.TryDefine(name, fn);
    }
}