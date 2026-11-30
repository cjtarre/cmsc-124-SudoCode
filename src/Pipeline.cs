using SudoCode;

// Define the supported execution modes.
enum Stage { Tokenize, Parse, Eval, Program, Repl }

static class Pipeline {
    // Process source code according to the selected execution stage.
    public static ExitCode Run(
        string source,
        Stage stage,
        SudoEnvironment? environment = null
    ) {
		// if (Gate(Code) is {} stageErr) return stageErr; >> exits upon error
		// if (stage == ...)  >> benchmark stage


		// error-handling:
        var e = new ErrorHandler();
        ExitCode? Gate(ExitCode failcon) => e.HasErrors ? Finish(e, failcon) : null;

        var tokens = new Scanner(source, e).Run(); // scan source
        if (Gate(ExitCode.StaticError) is {} scanFailed) return scanFailed;
        if (stage == Stage.Tokenize) return Finish(tokens);

        if (stage is Stage.Program or Stage.Repl) { // Lab 4
            // REPL allows and prints bare expressions 
            bool isRepl = stage == Stage.Repl;

            var statements = new Parser(tokens, e).RunStatements(isRepl);
            if (Gate(ExitCode.StaticError) is {} parseFailed) return parseFailed;

            var evaluator = new Evaluator(statements, e, environment);
            NativeFunctions.Register(evaluator.Environment); // Register natives once in environment
			
            evaluator.RunStatements(printExpressions: isRepl);

            if (Gate(ExitCode.RuntimeError) is {} evalFailed) return evalFailed;
            return ExitCode.Success;
        }

        // Labs 2+3: preserve existing expression pipeline
        var ast = new Parser(tokens, e).Run();
        if (Gate(ExitCode.StaticError) is {} legacyParseFailed) return legacyParseFailed;
        if (stage == Stage.Parse) return Finish(Expr.Print(ast));

        var results = new Evaluator(ast, e).Run();
        Finish(results.Select(Utils.StringMe).ToList());
        if (Gate(ExitCode.RuntimeError) is {} legacyEvalFailed) return legacyEvalFailed;

        return ExitCode.Success;
    }

    // error printer finish
    private static ExitCode Finish(ErrorHandler e, ExitCode failcon) {
        // Print diagnostics to stderr instead of normal program output.
        foreach (var error in e.Items) Console.Error.WriteLine(error);
        return e.HasErrors ? failcon : ExitCode.Success;
    }

    // string printer finish
    private static ExitCode Finish(string output) {
        Console.WriteLine(output);
        return ExitCode.Success;
    }

    // generic printer finish
    private static ExitCode Finish<T>(IReadOnlyList<T> items) {
        // Print each token, expression result, or other output item.
        foreach (var item in items) Console.WriteLine(item);
        return ExitCode.Success;
    }
}