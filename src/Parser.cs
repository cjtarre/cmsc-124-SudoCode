class Parser {
    // private fields and properties
    private readonly IReadOnlyList<Token> _tokens = [];
    private readonly ErrorHandler _error;

    private int _current = 0; // track current token and expression boundaries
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
        if (_expressionLine != null && Peek().Line != _expressionLine)
            return false;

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
                if (!IsAtEnd() && Peek().Line == _expressionLine)
                    throw Error("Expected end of expression.", Peek());
            } catch (ParseError) { Synchronize(); } // attempt to recover at the next line
        }
        return new Expr.Sequence(_expr);
    }

    // Parse a complete Lab 4 program.
    // Allow bare expressions only when running in REPL mode.
    public IReadOnlyList<Statement> RunStatements(bool allowExpressions = false) {
        List<Statement> statements = [];
        _expressionLine = null; // Lab 4: allow multi-line expressions

        while (!IsAtEnd()) {
            int start = _current;

            try { statements.Add(ParseStatement(allowExpressions)); }
            catch (ParseError) { // ensure recovery always makes progress
                if (_current == start && !IsAtEnd()) Advance();
                SynchronizeStatements(); // continue parse for additional syntax errors
            }
        }
        return statements;
    }

    // Identify the statement from its opening keyword.
    private Statement ParseStatement(bool allowExpressions = false) {
		// control flow
        if (Match(TokenType.IF)) 		return ParseIf();
        if (Match(TokenType.WHILE)) 	return ParseWhile();
        if (Match(TokenType.FOR)) 		return ParseFor();
        if (Match(TokenType.REPEAT)) 	return ParseRepeat();

        if (Match(TokenType.FUNCTION))	return ParseSubroutine(
										Statement.SubroutineType.Function);
        if (Match(TokenType.PROCEDURE))	return ParseSubroutine(
										Statement.SubroutineType.Procedure);
        if (Match(TokenType.RETURN)) 	return ParseReturn();

		// variables
        if (Match(TokenType.INITIALIZE)) return ParseInitialize();
        if (Match(TokenType.SET)) 		return ParseSet();

        if (Match(TokenType.PRINT, TokenType.OUTPUT))
            return new Statement.Print(Expression());

        // BEGIN creates a new nested scope.
        if (Match(TokenType.BEGIN)) 	return ParseBlock();

		// IDENTIFIER <- value
        if (Check(TokenType.IDENTIFIER) && Peek(1).Type == TokenType.ASSIGN)
            return new Statement.Expression(Expression());

        // Allow standalone subroutine calls in statement programs.
        if (!allowExpressions 
			&& Check(TokenType.IDENTIFIER)
			&& Peek(1).Type == TokenType.LEFT_PAREN) {
            
			Token start = Peek();
            Expr expression = Expression();
            if (expression is not Expr.Call)
                throw Error("Expected a standalone subroutine call.", start);
            return new Statement.Expression(expression);
        }

        // REPL: bare expressions as statements
        if (allowExpressions) return new Statement.Expression(Expression());
        throw Error("Expected a statement.", Peek());
    }

    // Parse a variable declaration:
    // INITIALIZE variable <- expression
    private Statement ParseInitialize() {
		// variable name
        Token name = Consume(TokenType.IDENTIFIER,
            "Expected variable name after INITIALIZE." );

        // assignment
        Consume(TokenType.ASSIGN, "Expected '<-' after variable name.");

        // initial value and create the declaration node
        return new Statement.Initialize(name, Expression());
    }

    // Parse an assignment to an existing variable:
    // SET variable <- expression
	// (same structure as ParseInitialize)
    private Statement ParseSet() {
        Token name = Consume(TokenType.IDENTIFIER,
            "Expected variable name after SET.");
        Consume(TokenType.ASSIGN, "Expected '<-' after variable name.");
        return new Statement.Set(name, Expression());
    }

    // Parse IF condition THEN ... [ELSE ...] END IF.
    private Statement ParseIf() {
        Expr condition = Expression();
        Consume(TokenType.THEN, "Expected THEN after condition.");

        // THEN body. ends at ELSE / END.
        Statement thenBranch = new Statement.Block(
			ParseBody(TokenType.ELSE, TokenType.END));

        Statement? elseBranch = null; // optional ELSE
        if (Match(TokenType.ELSE))
            elseBranch = new Statement.Block(ParseBody(TokenType.END));

        Consume(TokenType.END, "Expected END IF.");
        Consume(TokenType.IF, "Expected IF after END.");
        return new Statement.If(condition, thenBranch, elseBranch);
    }

    // Parse WHILE condition DO ... END WHILE.
	// condition before body
    private Statement ParseWhile() {
        Expr condition = Expression();
        Consume(TokenType.DO, "Expected DO after condition.");

        Statement body = new Statement.Block(ParseBody(TokenType.END));

        Consume(TokenType.END, "Expected END WHILE.");
        Consume(TokenType.WHILE, "Expected WHILE after END.");
        return new Statement.While(condition, body);
    }

    // Parse REPEAT ... UNTIL condition END REPEAT.
	// condition after body
    private Statement ParseRepeat() {
        Statement body = new Statement.Block(
			ParseBody(TokenType.UNTIL, TokenType.END));
        Consume(TokenType.UNTIL, "Expected UNTIL after repeat body.");
        
		Expr condition = Expression();

        Consume(TokenType.END, "Expected END REPEAT.");
        Consume(TokenType.REPEAT, "Expected REPEAT after END.");
        return new Statement.Repeat(body, condition);
    }

    // Parse FOR variable IN start TO end [STEP step] DO ... END FOR.
    private Statement ParseFor() {
        Token variable = Consume(TokenType.IDENTIFIER, "Expected loop variable.");
        Consume(TokenType.IN, "Expected IN after loop variable.");

        Expr start = Expression();
        Consume(TokenType.TO, "Expected TO after starting value.");

        Expr end = Expression();
        Expr? step = null; // STEP unspecified, evaluator uses default
        if (Match(TokenType.STEP)) step = Expression();

        Consume(TokenType.DO, "Expected DO after loop range.");
        Statement body = new Statement.Block(
			ParseBody(TokenType.END));

        Consume(TokenType.END, "Expected END FOR.");
        Consume(TokenType.FOR, "Expected FOR after END.");
        return new Statement.For(variable, start, end, step, body);
    }

    // Parse a function or procedure declaration.
    private Statement ParseSubroutine(Statement.SubroutineType type) {
        Token name = Consume(TokenType.IDENTIFIER, "Expected subroutine name.");
        Consume(TokenType.LEFT_PAREN, "Expected '(' after subroutine name.");

        // get parameters, if any: `(...)`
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

        // match closing keyword with correct type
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

        if (!IsAtEnd() &&
    		// return value must have same line as RETURN
            Peek().Line == keyword.Line &&
        	// don't consume next statement or terminator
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
        Consume(TokenType.END, "Expected END after block.");
        return new Statement.Block(statements);
    }

    // Parse a statement body until a specified terminator.
    private List<Statement> ParseBody(params TokenType[] terminators) {
        List<Statement> statements = [];

        // ignore terminator: enclosing parser consumes that
        while (!IsAtEnd() && !terminators.Any(Check)) {
            int start = _current;

            try { statements.Add(ParseStatement()); }
            catch (ParseError) { // prevent parsing same invalid token
                if (_current == start && !IsAtEnd()) Advance();
                SynchronizeStatements();
            }
        }
        return statements;
    }

    private void Synchronize() {
        Advance();                  // consume invalid token
        while (!IsAtEnd()) {        // advance until statement boundary (by line for now)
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
        while (!IsAtEnd()) { // skip invalid tokens until valid boundary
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
            } while(Match(TokenType.COMMA));
        }
        Token paren = Consume(TokenType.RIGHT_PAREN, "Expected ')' after arguments.");
        return new Expr.Call(callee, paren, args);
    }

    // evaluates the atomic items in the grammar (literals, identifiers, and parenthesized expressions)
    private Expr Primary() {
        if (Match(TokenType.FALSE))     return new Expr.Literal(false);
        if (Match(TokenType.TRUE))      return new Expr.Literal(true);
        if (Match(TokenType.NIL))       return new Expr.Literal(null);
        
		if (Match(TokenType.NUMBER, TokenType.STRING)) 
    		return new Expr.Literal(Previous().Literal);
        if (Match(TokenType.IDENTIFIER)) return new Expr.Variable(Previous());
        
        if (Match(TokenType.LEFT_PAREN)) {
            Expr expr = Expression();
            Consume(TokenType.RIGHT_PAREN, "Expected ')' after expression.");
            return new Expr.Grouping(expr);
        }
        throw Error("Expected expression.", Peek());
    }
}