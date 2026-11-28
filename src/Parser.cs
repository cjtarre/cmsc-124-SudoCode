class Parser {
    // fields and properties
    private readonly IReadOnlyList<Token> _tokens = [];
    private readonly ErrorHandler _error;

    // Track the current token and expression boundaries.
    private int _current = 0;
    private int? _expressionLine = null; // Restrict legacy expressions to one line.

    // constructor
    public Parser(IReadOnlyList<Token> tokens, ErrorHandler error) {
        _tokens = tokens;
        _error = error;
    }

    // error handling
    private class ParseError : Exception { public ParseError(string message) : base(message) {} }
    private ParseError Error(string message, Token token) {
        _error.Report("Parse", message, token);
        return new ParseError(message);
    }
    
    // helper methods
    private bool Match (params TokenType[] types) { // checks and advances if true
        // do not consume tokens belonging to the next expression
        if (_expressionLine != null && Peek().Line != _expressionLine) {
            return false;
        }

        foreach (TokenType type in types) {
            if (Check(type)) {
                Advance();
                return true;
            }
        }
        return false;
    }
    private bool IsAtEnd() => Peek().Type == TokenType.EOF;
    private bool Check(TokenType type) => Peek().Type == type;
    private Token Peek(int offset = 0) => _tokens[Math.Min(_current + offset, _tokens.Count - 1)];
    private Token Previous() => _tokens[_current - 1];  // returns the most recently consumed token
    private Token Advance() {
        if (!IsAtEnd()) _current++;
        return Previous();
    }
    private Token Consume(TokenType type, string message) {
        if (_expressionLine != null && Peek().Line != _expressionLine)
            throw Error(message, Peek());
        
        if (Check(type)) return Advance();
        throw Error(message, Peek());
    }

    // core parsing methods
    public Expr Run() {
        List<Expr> _expr = [];
        while (!IsAtEnd()) {
            try {
                _expressionLine = Peek().Line;
                _expr.Add(Expression());

                // only one expression is allowed per line
                if (!IsAtEnd() && Peek().Line == _expressionLine) {
                    throw Error("Expected end of expression.", Peek());
                }
            }
            // attempt to recover at the next line
            catch (ParseError) { Synchronize(); }
        }
        return new Expr.Sequence(_expr);
    }

    // Parse a complete Lab 4 program.
    // Allow bare expressions only when running in REPL mode.
    public IReadOnlyList<Statement> RunStatements(bool allowExpressions = false) {
        List<Statement> statements = [];

        // Allow Lab 4 expressions to span multiple lines.
        _expressionLine = null;

        while (!IsAtEnd()) {
            int start = _current;

            try {
                statements.Add(ParseStatement(allowExpressions));
            }
            catch (ParseError) {
                // Ensure recovery always makes progress.
                if (_current == start && !IsAtEnd())
                    Advance();

                // Continue parsing to collect additional syntax errors.
                SynchronizeStatements();
            }
        }

        return statements;
    }

    // Identify the statement from its opening keyword.
    private Statement ParseStatement(bool allowExpressions = false) {
        if (Match(TokenType.IF))
            return ParseIf();

        if (Match(TokenType.WHILE))
            return ParseWhile();

        if (Match(TokenType.FOR))
            return ParseFor();

        if (Match(TokenType.REPEAT))
            return ParseRepeat();

        if (Match(TokenType.FUNCTION))
            return ParseSubroutine(Statement.SubroutineType.Function);

        if (Match(TokenType.PROCEDURE))
            return ParseSubroutine(Statement.SubroutineType.Procedure);

        if (Match(TokenType.RETURN))
            return ParseReturn();

        if (Match(TokenType.INITIALIZE))
            return ParseInitialize();

        if (Match(TokenType.SET))
            return ParseSet();

        if (Match(TokenType.PRINT, TokenType.OUTPUT))
            return new Statement.Print(Expression());

        // BEGIN creates a new nested scope.
        if (Match(TokenType.BEGIN))
            return ParseBlock();

        if (Check(TokenType.IDENTIFIER) && Peek(1).Type == TokenType.ASSIGN)
            return new Statement.Expression(Expression());

        // Allow standalone subroutine calls in statement programs.
        if (!allowExpressions &&
            Check(TokenType.IDENTIFIER) &&
            Peek(1).Type == TokenType.LEFT_PAREN) {
            Token start = Peek();
            Expr expression = Expression();

            if (expression is not Expr.Call)
                throw Error("Expected a standalone subroutine call.", start);

            return new Statement.Expression(expression);
        }

        // Treat bare expressions as statements only in REPL mode.
        if (allowExpressions)
            return new Statement.Expression(Expression());

        throw Error("Expected a statement.", Peek());
    }

    // Parse a variable declaration:
    // INITIALIZE variable <- expression
    private Statement ParseInitialize() {
        // Read the variable name after INITIALIZE.
        Token name = Consume(
            TokenType.IDENTIFIER,
            "Expected variable name after INITIALIZE."
        );

        // Require the assignment operator before the initial value.
        Consume(
            TokenType.ASSIGN,
            "Expected '<-' after variable name."
        );

        // Parse the initial value and create the declaration node.
        return new Statement.Initialize(name, Expression());
    }

    // Parse an assignment to an existing variable:
    // SET variable <- expression
    private Statement ParseSet() {
        // Read the variable name after SET.
        Token name = Consume(
            TokenType.IDENTIFIER,
            "Expected variable name after SET."
        );

        // Require the assignment operator before the new value.
        Consume(
            TokenType.ASSIGN,
            "Expected '<-' after variable name."
        );

        // Parse the new value and create the assignment node.
        return new Statement.Set(name, Expression());
    }

    // Parse IF condition THEN ... [ELSE ...] END IF.
    private Statement ParseIf() {
        Expr condition = Expression();
        Consume(TokenType.THEN, "Expected THEN after condition.");

        // The THEN body ends at ELSE or END.
        Statement thenBranch =
            new Statement.Block(ParseBody(TokenType.ELSE, TokenType.END));

        // ELSE is optional.
        Statement? elseBranch = null;

        if (Match(TokenType.ELSE))
            elseBranch = new Statement.Block(ParseBody(TokenType.END));

        Consume(TokenType.END, "Expected END IF.");
        Consume(TokenType.IF, "Expected IF after END.");

        return new Statement.If(condition, thenBranch, elseBranch);
    }

    // Parse WHILE condition DO ... END WHILE.
    private Statement ParseWhile() {
        Expr condition = Expression();
        Consume(TokenType.DO, "Expected DO after condition.");

        Statement body =
            new Statement.Block(ParseBody(TokenType.END));

        Consume(TokenType.END, "Expected END WHILE.");
        Consume(TokenType.WHILE, "Expected WHILE after END.");

        return new Statement.While(condition, body);
    }

    // Parse FOR variable IN start TO end [STEP step] DO ... END FOR.
    private Statement ParseFor() {
        Token variable = Consume(TokenType.IDENTIFIER, "Expected loop variable.");
        Consume(TokenType.IN, "Expected IN after loop variable.");

        Expr start = Expression();
        Consume(TokenType.TO, "Expected TO after starting value.");

        Expr end = Expression();
        // Leave STEP unspecified so the evaluator can use its default.
        Expr? step = null;

        if (Match(TokenType.STEP))
            step = Expression();

        Consume(TokenType.DO, "Expected DO after loop range.");

        Statement body =
            new Statement.Block(ParseBody(TokenType.END));

        Consume(TokenType.END, "Expected END FOR.");
        Consume(TokenType.FOR, "Expected FOR after END.");

        return new Statement.For(variable, start, end, step, body);
    }

    // Parse REPEAT ... UNTIL condition END REPEAT.
    private Statement ParseRepeat() {
        // Unlike WHILE, REPEAT places its condition after the body.
        Statement body =
            new Statement.Block(ParseBody(TokenType.UNTIL, TokenType.END));

        Consume(TokenType.UNTIL, "Expected UNTIL after repeat body.");

        Expr condition = Expression();

        Consume(TokenType.END, "Expected END REPEAT.");
        Consume(TokenType.REPEAT, "Expected REPEAT after END.");

        return new Statement.Repeat(body, condition);
    }

    // Parse a function or procedure declaration.
    private Statement ParseSubroutine(Statement.SubroutineType type) {
        Token name = Consume(TokenType.IDENTIFIER, "Expected subroutine name.");
        Consume(TokenType.LEFT_PAREN, "Expected '(' after subroutine name.");

        // Collect zero or more comma-separated parameter names.
        List<Token> parameters = [];

        if (!Check(TokenType.RIGHT_PAREN)) {
            do {
                parameters.Add(
                    Consume(TokenType.IDENTIFIER, "Expected parameter name.")
                );
            } while (Match(TokenType.COMMA));
        }

        Consume(TokenType.RIGHT_PAREN, "Expected ')' after parameters.");

        List<Statement> body = ParseBody(TokenType.END);

        // Require the closing keyword to match the declaration type.
        TokenType closingType = type == Statement.SubroutineType.Function
            ? TokenType.FUNCTION
            : TokenType.PROCEDURE;

        Consume(TokenType.END, "Expected END after subroutine body.");
        Consume(closingType, $"Expected {closingType} after END.");

        return new Statement.Subroutine(type, name, parameters, body);
    }

    // Parse RETURN with an optional expression.
    private Statement ParseReturn() {
        Token keyword = Previous();
        Expr? value = null;

        // A return value must begin on the same line as RETURN.
        // Do not consume the next statement or block terminator.

        if (!IsAtEnd() &&
            Peek().Line == keyword.Line &&
            !IsStatementStart() &&
            !Check(TokenType.END) &&
            !Check(TokenType.ELSE) &&
            !Check(TokenType.UNTIL)) {
            value = Expression();
        }

        return new Statement.Return(keyword, value);
    }

    // Parse statements inside BEGIN ... END.
    private Statement ParseBlock() {
        List<Statement> statements = ParseBody(TokenType.END);

        // Every BEGIN must have a matching END.
        Consume(TokenType.END, "Expected END after block.");

        return new Statement.Block(statements);
    }

    // Parse a statement body until a specified terminator.
    private List<Statement> ParseBody(params TokenType[] terminators) {
        List<Statement> statements = [];

        // Leave the terminator for the enclosing parser to consume.
        while (!IsAtEnd() && !terminators.Any(Check)) {
            int start = _current;

            try {
                statements.Add(ParseStatement());
            }
            catch (ParseError) {
                // Avoid repeatedly parsing the same invalid token.
                if (_current == start && !IsAtEnd())
                    Advance();

                SynchronizeStatements();
            }
        }

        return statements;
    }

    private void Synchronize() {
        Advance();                  // consume the erroneous token
        while (!IsAtEnd()) {        // keep advancing until we find a statement boundary (by line for now)
            if (Previous().Line != Peek().Line) return;
            Advance();
        }
    }

    // Identify valid statement starting tokens.
    private bool IsStatementStart() =>
        Check(TokenType.IF) ||
        Check(TokenType.WHILE) ||
        Check(TokenType.FOR) ||
        Check(TokenType.REPEAT) ||
        Check(TokenType.FUNCTION) ||
        Check(TokenType.PROCEDURE) ||
        Check(TokenType.RETURN) ||
        Check(TokenType.INITIALIZE) ||
        Check(TokenType.SET) ||
        Check(TokenType.PRINT) ||
        Check(TokenType.OUTPUT) ||
        Check(TokenType.BEGIN);

    // Recover at the next statement or block boundary.
    private void SynchronizeStatements() {
        // Skip invalid tokens until a valid boundary is found.
        while (!IsAtEnd()) {
            if (IsStatementStart() || Check(TokenType.END) ||
                Check(TokenType.ELSE) || Check(TokenType.UNTIL))
                return;

            Advance();
        }
    }

    // grammar rules (operations ordered by precedence from lowest to highest)
    private Expr Expression() => Assignment();  // entry point for parsing expressions
    private Expr Assignment() {
        Expr expr = LogicalOr();                // drop down to the highest precedence level first
        if (Match(TokenType.ASSIGN)) {          // right associative
            Token op = Previous();              // consume the assignment operator
            Expr value = Assignment();          // recursively calls itself to parse the right-hand side of the assignment first
            if (expr is Expr.Variable v) {      // check if the left-hand side is a valid assignment target (a variable)
                return new Expr.Assignment(v.Name, value);
            }
            throw Error("Invalid assignment target.", op);  // if the left-hand side is not a variable, throw an error
        }
        return expr;
    }
    private Expr LogicalOr() {
        Expr expr = LogicalAnd();
        while (Match(TokenType.OR, TokenType.XOR)) {    // left associative
            Token op = Previous();
            Expr right = LogicalAnd();                  // drop down to the next precedence level to parse the right-hand side of the logical operation
            // OR short-circuits, while XOR requires both operands.
            expr = op.Type == TokenType.OR
                ? new Expr.Logical(expr, op, right)
                : new Expr.Binary(expr, op, right);
        }
        return expr;
    }
    private Expr LogicalAnd() {
        Expr expr = LogicalNot();
        while (Match(TokenType.AND)) {
            Token op = Previous();
            Expr right = LogicalNot();
            expr = new Expr.Logical(expr, op, right);
        }
        return expr;
    }
    private Expr LogicalNot() {
        if (Match(TokenType.NOT)) {
            Token op = Previous();
            Expr right = LogicalNot();
            return new Expr.Unary(op, right);
        }
        return Comparison();
    }
    private Expr Comparison() {
        Expr expr = Term();
        while (Match(TokenType.GREATER, TokenType.GREATER_EQUAL, TokenType.LESSER, TokenType.LESSER_EQUAL, TokenType.EQUAL, TokenType.NOT_EQUAL)) {
            Token op = Previous();
            Expr right = Term();
            expr = new Expr.Binary(expr, op, right);
        }
        return expr;
    }
    private Expr Term() {
        Expr expr = Factor();
        while (Match(TokenType.PLUS, TokenType.MINUS)) {
            Token op = Previous();
            Expr right = Factor();
            expr = new Expr.Binary(expr, op, right);
        }
        return expr;
    }
    private Expr Factor() {
        Expr expr = UnaryMinus();
        while (Match(TokenType.STAR, TokenType.SLASH, TokenType.MOD)) {
            Token op = Previous();
            Expr right = UnaryMinus();
            expr = new Expr.Binary(expr, op, right);
        }
        return expr;
    }
    private Expr UnaryMinus() {
        if (Match(TokenType.MINUS)) {
            Token op = Previous();
            Expr right = UnaryMinus();
            return new Expr.Unary(op, right);
        }
        return Power();
    }
    private Expr Power() {
        // Calls bind more tightly than exponentiation.
        Expr expr = Call();
        if (Match(TokenType.EXP)) {
            Token op = Previous();
            Expr right = Power(); 
            expr = new Expr.Binary(expr, op, right);
        }
        return expr;
    }

    // Parse subroutine calls after the callee expression.
    private Expr Call() {
        Expr expr = Primary();

        // Repeated parentheses allow chained call expressions.
        while (Match(TokenType.LEFT_PAREN))
            expr = FinishCall(expr);

        return expr;
    }

    // Parse the argument list and closing parenthesis.
    private Expr FinishCall(Expr callee) {
        // Arguments are expressions, not just literal values.
        List<Expr> args = [];

        if (!Check(TokenType.RIGHT_PAREN)) {
            do {
                args.Add(Expression());
            } while (Match(TokenType.COMMA));
        }

        Token paren = Consume(TokenType.RIGHT_PAREN, "Expected ')' after arguments.");

        return new Expr.Call(callee, paren, args);
    }

    // evaluates the atomic items in the grammar (literals, identifiers, and parenthesized expressions)
    private Expr Primary() {
        if (Match(TokenType.FALSE))     return new Expr.Literal(false);
        if (Match(TokenType.TRUE))      return new Expr.Literal(true);
        if (Match(TokenType.NIL))       return new Expr.Literal(null);
        if (Match(TokenType.NUMBER, TokenType.STRING)) {
            return new Expr.Literal(Previous().Literal);
        }
        if (Match(TokenType.IDENTIFIER)) {
            return new Expr.Variable(Previous());
        }
        if (Match(TokenType.LEFT_PAREN)) {
            Expr expr = Expression();
            Consume(TokenType.RIGHT_PAREN, "Expected ')' after expression.");
            return new Expr.Grouping(expr);
        }
        throw Error("Expected expression.", Peek());
    }
}