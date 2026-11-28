using System.Globalization;

class Evaluator {
    // Store either an expression program or a statement program.
    private readonly Expr? _AST;
    private readonly IReadOnlyList<Statement>? _statements;
    private readonly ErrorHandler _error;
    private readonly bool _allowImplicitAssignment;

    // Track the current scope during execution.
    private SudoEnvironment _environment;
    private int _callDepth = 0;

    // Store results for the existing expression evaluator.
    private readonly List<object?> _results = new();

    // Labs 2 and 3: evaluate expressions.
    public Evaluator(Expr ast, ErrorHandler error) {
        _AST = ast;
        _error = error;
        _allowImplicitAssignment = true;
        _environment = new SudoEnvironment();
    }

    // Lab 4: execute statements using a shared environment.
    public Evaluator(
        IReadOnlyList<Statement> statements,
        ErrorHandler error,
        SudoEnvironment? environment = null
    ) {
        _statements = statements;
        _error = error;
        _allowImplicitAssignment = false;
        _environment = environment ?? new SudoEnvironment();
    }


    // Carry a return value out of nested statements.
    private class ReturnSignal : Exception {
        public object? Value { get; }

        public ReturnSignal(object? value) {
            Value = value;
        }
    }

    // error handling
    private class RuntimeError : Exception { public RuntimeError(string message) : base(message) {} }
    private RuntimeError Error(string message, Token token) {
        _error.Report("Runtime", message, token);
        return new RuntimeError(message);
    }
    private RuntimeError Error(string message) {
        _error.Report("Runtime", message);
        return new RuntimeError(message);
    }

    // Labs 2 and 3: evaluate expressions and collect their results.
    public IReadOnlyList<object?> Run() {
        // Support both a sequence of expressions and a single expression.
        var _expr = _AST is Expr.Sequence s
            ? s.Expressions
            : _AST is not null ? [_AST] : [];

        foreach (Expr expr in _expr) {
            try {
                object? result = Evaluate(expr);
                _results.Add(result);
            }
            catch (RuntimeError) {
                // Stop evaluating after the first runtime error.
                break;
            }
        }

        return _results;
    }

    // Execute a complete Lab 4 statement program.
    public void RunStatements(bool printExpressions = false) {
        if (_statements is null) return;

        try {
            foreach (Statement statement in _statements) {
                // Print bare expression results only in REPL mode.
                if (printExpressions && statement is Statement.Expression expr) {
                    Console.WriteLine(StringMe(Evaluate(expr.Value)));
                }
                else {
                    Execute(statement);
                }
            }
        }
        catch (RuntimeError) {
            // Error already reported. Stop execution.
        }
    }

    // Execute one statement according to its type.
    private void Execute(Statement statement) {
        switch (statement) {
            case Statement.Initialize s:
                // Evaluate the initializer before creating the binding.
                if (!_environment.TryDefine(s.Name.Lexeme, Evaluate(s.Initializer)))
                    throw Error($"Variable '{s.Name.Lexeme}' is already initialized in this scope.", s.Name);
                break;

            case Statement.Set s:
                // SET must update an existing variable.
                object? value = Evaluate(s.Value);

                if (!_environment.TryAssign(s.Name.Lexeme, value))
                    throw Error($"Undefined variable '{s.Name.Lexeme}'", s.Name);

                break;

            case Statement.Print s:
                Console.WriteLine(StringMe(Evaluate(s.Value)));
                break;

            case Statement.Expression s:
                // Expression statements do not print in file mode.
                Evaluate(s.Value);
                break;

            // Execute only the selected conditional branch.
            case Statement.If s:
                if (IsTruthy(Evaluate(s.Condition)))
                    Execute(s.ThenBranch);
                else if (s.ElseBranch is not null)
                    Execute(s.ElseBranch);
                break;

            // Check the condition before each iteration.
            case Statement.While s:
                while (IsTruthy(Evaluate(s.Condition)))
                    Execute(s.Body);
                break;

            case Statement.For s:
                ExecuteFor(s);
                break;

            // Execute the body at least once before checking the condition.
            case Statement.Repeat s:
                do {
                    Execute(s.Body);
                } while (!IsTruthy(Evaluate(s.Condition)));
                break;

            case Statement.Subroutine s:
                var callable = new UserCallable(s, _environment);

                if (!_environment.TryDefine(s.Name.Lexeme, callable))
                    throw Error($"Subroutine '{s.Name.Lexeme}' is already defined in this scope.", s.Name);

                break;

            case Statement.Return s:
                if (_callDepth == 0)
                    throw Error("RETURN outside a subroutine.", s.Keyword);

                throw new ReturnSignal(
                    s.Value is null ? null : Evaluate(s.Value)
                );

            case Statement.Block s:
                ExecuteBlock(s.Statements);
                break;
        }
    }

    // Execute a numeric FOR loop in its own scope.
    private void ExecuteFor(Statement.For s) {
        // Evaluate the range and step once before entering the loop.
        object? startValue = Evaluate(s.Start);
        object? endValue = Evaluate(s.End);
        object? stepValue = s.Step is null ? 1.0 : Evaluate(s.Step);

        if (startValue is not double start ||
            endValue is not double end ||
            stepValue is not double step)
            throw Error("FOR range and STEP must be numbers.", s.Variable);

        // Reject non-finite values that could prevent normal termination.
        if (!double.IsFinite(start) ||
            !double.IsFinite(end) ||
            !double.IsFinite(step))
            throw Error("FOR range and STEP must be finite.", s.Variable);

        // A zero step cannot advance the loop counter.
        if (step == 0)
            throw Error("FOR STEP cannot be zero.", s.Variable);

        SudoEnvironment previous = _environment;

        try {
            _environment = new SudoEnvironment(previous);
            // Keep the loop variable local to the FOR scope.
            _environment.TryDefine(s.Variable.Lexeme, start);

            // Use an inclusive range in either direction.
            for (double i = start; step > 0 ? i <= end : i >= end;) {
                // Reuse the same loop binding across iterations.
                _environment.TryAssign(s.Variable.Lexeme, i);
                // The block creates a fresh child scope for its body.
                Execute(s.Body);

                if (i == end)
                    break;

                // Detect floating-point steps that cannot advance the counter.
                double next = i + step;

                if (next == i)
                    throw Error("FOR STEP does not advance the loop.", s.Variable);

                i = next;
            }
        }
        finally {
            // Restore the enclosing environment even if execution fails.
            _environment = previous;
        }
    }

    // Execute a subroutine using its defining environment.
    public object? ExecuteSubroutine(
        UserCallable callable,
        IReadOnlyList<object?> arguments
    ) {
        var declaration = callable.Declaration;
        SudoEnvironment previous = _environment;

        try {
            // Each call receives a fresh local environment.
            _environment = new SudoEnvironment(callable.Closure);
            _callDepth++;

            // Bind evaluated arguments to local parameters.
            for (int i = 0; i < declaration.Parameters.Count; i++) {
                Token parameter = declaration.Parameters[i];

                if (!_environment.TryDefine(parameter.Lexeme, arguments[i]))
                    throw Error($"Duplicate parameter '{parameter.Lexeme}'.", parameter);
            }

            foreach (Statement statement in declaration.Body)
                Execute(statement);

            // A subroutine without an explicit return produces nil.
            return null;
        }
        catch (ReturnSignal signal) {
            return declaration.Type == Statement.SubroutineType.Procedure
                ? null
                : signal.Value;
        }
        finally {
            // Restore the caller even after a return or runtime error.
            _callDepth--;
            _environment = previous;
        }
    }

    // Execute a block in a temporary child scope.
    private void ExecuteBlock(IReadOnlyList<Statement> statements) {
        SudoEnvironment previous = _environment;

        try {
            _environment = new SudoEnvironment(previous);

            foreach (Statement statement in statements)
                Execute(statement);
        }
        finally {
            // Restore the enclosing scope even after a runtime error.
            _environment = previous;
        }
    }

    // Evaluate an expression and return its resulting value.
    private object? Evaluate(Expr expr) {
        switch (expr) {
            case Expr.Literal l:    return l.Value;
            case Expr.Grouping g:   return Evaluate(g.Expression);

            case Expr.Variable v:
                if (_environment.TryGet(v.Name.Lexeme, out var envValue))
                    return envValue;

                throw Error($"Undefined variable '{v.Name.Lexeme}'", v.Name);


            case Expr.Call c:
            {
                object? callee = Evaluate(c.Callee);

                if (callee is not ICallable callable)
                    throw Error("Can only call functions and procedures.", c.Paren);

                if (c.Arguments.Count != callable.Arity)
                    throw Error(
                        $"Expected {callable.Arity} arguments but got {c.Arguments.Count}.",
                        c.Paren
                    );

                // Evaluate arguments in the caller's environment.
                List<object?> arguments = [];

                foreach (Expr argument in c.Arguments)
                    arguments.Add(Evaluate(argument));

                return callable.Call(this, arguments);
            }

            case Expr.Assignment a:
            {
                var assignedValue = Evaluate(a.Value);

                if (!_environment.TryAssign(a.Name.Lexeme, assignedValue)) {
                    if (!_allowImplicitAssignment)
                        throw Error($"Undefined variable '{a.Name.Lexeme}'", a.Name);

                    if (!_environment.TryDefine(a.Name.Lexeme, assignedValue))
                        throw Error($"Variable '{a.Name.Lexeme}' is already initialized in this scope.", a.Name);
                }

                return assignedValue;
            }
            
            case Expr.Unary u:
            {
                var right = Evaluate(u.Right);
                switch (u.Operator.Type)
                {
                    case TokenType.MINUS:   CheckNumberOperand(u.Operator, right);
                                            return -(double)right!;
                    case TokenType.NOT:     return !IsTruthy(right);
                    default:      
                    throw Error($"Unary operator not implemented: {u.Operator.Lexeme}", u.Operator);          
                }
            }


            case Expr.Logical l:
            {
                var left = Evaluate(l.Left);

                // AND skips the right operand when the left is false.
                // OR skips it when the left is true.
                if (l.Operator.Type == TokenType.AND)
                    return IsTruthy(left) && IsTruthy(Evaluate(l.Right));

                if (l.Operator.Type == TokenType.OR)
                    return IsTruthy(left) || IsTruthy(Evaluate(l.Right));

                throw Error($"Logical operator not implemented: {l.Operator.Lexeme}", l.Operator);
            }

            case Expr.Binary b:
            {
                var left = Evaluate(b.Left);
                var right = Evaluate(b.Right);
                switch (b.Operator.Type)
                {
                    // arithmetic
                    case TokenType.PLUS:
                        if (left is double lNum && right is double rNum)  return lNum + rNum;
                        if (left is string || right is string)  return StringMe(left) + StringMe(right);
                        throw Error($"Operands must be two numbers or two strings for operator '{b.Operator.Lexeme}'", b.Operator);
                    
                    case TokenType.MINUS:       CheckNumberOperands(b.Operator, left, right);
                                                return (double)left! - (double)right!;

                    case TokenType.STAR:        CheckNumberOperands(b.Operator, left, right);
                                                return (double)left! * (double)right!;
                                                
                    case TokenType.SLASH:       CheckNumberOperands(b.Operator, left, right);
                        if ((double)right! == 0) throw Error("Division by zero", b.Operator);
                                                return (double)left! / (double)right!;
                                                
                    case TokenType.MOD:         CheckNumberOperands(b.Operator, left, right);
                        if ((double)right! == 0) throw Error("Division by zero", b.Operator);
                                                return (double)left! % (double)right!;

                    // might return infinity or NaN, should prolly update README 
                    case TokenType.EXP:         CheckNumberOperands(b.Operator, left, right);
                                                return Math.Pow((double)left!, (double)right!);

                    // comparison
                    case TokenType.GREATER:     CheckNumberOperands(b.Operator, left, right);
                                                return (double)left! > (double)right!;

                    case TokenType.GREATER_EQUAL:CheckNumberOperands(b.Operator, left, right);
                                                return (double)left! >= (double)right!;

                    case TokenType.LESSER:      CheckNumberOperands(b.Operator, left, right);
                                                return (double)left! < (double)right!;

                    case TokenType.LESSER_EQUAL:CheckNumberOperands(b.Operator, left, right);
                                                return (double)left! <= (double)right!;

                    // equality
                    case TokenType.EQUAL:       return IsEqual(left, right);
                    case TokenType.NOT_EQUAL:   return !IsEqual(left, right);

                    // logical
                    case TokenType.AND:         return IsTruthy(left) && IsTruthy(right);
                    case TokenType.OR:          return IsTruthy(left) || IsTruthy(right);
                    case TokenType.XOR:         return IsTruthy(left) ^ IsTruthy(right);
                    
                    default: 
                    throw Error($"Binary operator not implemented: {b.Operator.Lexeme}", b.Operator);
                }
            }

            default:
            {   
                // flat out just dont include a line number for now
                throw Error($"Evaluation not implemented for expression type: {expr.GetType().Name}");
            }
        }
    }

    // Convert a runtime value into its printable representation.
    public static string StringMe(object? value) => value switch {
        null => "nil",
        bool b => b.ToString().ToLower(),
        double d => d.ToString("G", CultureInfo.InvariantCulture),
        _ => value.ToString()!
    };

    // Determine whether a value is treated as true in logical operations.
    private bool IsTruthy(object? value) {
        return value switch {
            null => false,
            bool b => b,
            _ => true
        };
    }

    // Compare two values, including nil.
    private bool IsEqual(object? left, object? right) {
        if (left is null && right is null) return true;
        if (left is null || right is null) return false;

        return left.Equals(right);
    }
    
    private void CheckNumberOperand(Token op, object? operand) {
        if (operand is double) return;
        throw Error($"Operand must be a number for operator '{op.Lexeme}'", op);
    }

    private void CheckNumberOperands(Token op, object? left, object? right) {
        if (left is double && right is double) return;
        throw Error($"Operands must be numbers for operator '{op.Lexeme}'", op);
    }
}