# `SudoCode`

## Creators
- Gabrielle Sumergido ([`freshlybakedsnep`](https://github.com/freshlybakedsnep))
- Ma. Christie Jude Tarre ([`cjtarre`](https://github.com/cjtarre))

## Overview
`SudoCode` is a simplified dynamically-typed imperative language that helps programmers visualize algorithm behavior without being constrained by rigid syntactic overhead. It features a natural-language layout and a loosely structured design that mirrors classic academic pseudocode conventions. Writing in `SudoCode` should feel like drafting a flowchart or a textbook algorithm directly into an executable text file, allowing developers to focus entirely on core computational logic and sequence design rather than bracket tracking and type safety.

## Host language and build
- Host language: C# (.NET 10.0)
- Version metadata: `src/SudoCode.csproj` (Target Framework: `net10.0`)
- Build: `./build.sh`
- A fresh clone requires the host machine to have the .NET 10.0 SDK (or later) installed. Running `./build.sh` triggers `dotnet build --configuration Release`.

## Running it
| Command | What it does |
|---|---|
| `./run <file>` | Executes a `.sudo` program. |
| `./run --tokenize <file>` | Prints the token stream to standard output. |
| `./run --parse <file>` | Prints the parsed tree. |
| `./run --eval <file>` | Evaluates each top-level expression and prints its value. |
| `./run` | Starts the REPL; enter `exit` to leave. |

Exit codes:
- `0`: The selected operation completes without errors.
- `65`: A source, lexical, parse, or file-access error occurs.
- `70`: A runtime error occurs during evaluation.

## File extension
Language programs use the `.sudo` extension, which is a stylized abbreviation of the word '*pseudo*'.

## Lexical structure
### Keywords
All keywords in this language are defined and written in uppercase. Control flow and subroutine keywords are supported. Keywords for input, collection iteration, and CASE statements remain reserved for future implementation.
| Keyword | Purpose |
|---|---|
| `INITIALIZE` | Creates a variable in the current scope; it cannot redeclare a name in that scope, but can shadow an enclosing name. |
| `SET` | Modifies the nearest existing variable using `<-`; a bare `name <- value` is shorthand for `SET name <- value`. |
| `INPUT` | Receives raw input streams from the tracking host environment context. |
| `OUTPUT` / `PRINT` | Displays stringified evaluation representations to the standard stdout terminal stream. |
| `IF` / `THEN` / `ELSE` | Controls conditional multi-branch logical flow paths. |
| `FOR` / `IN` / `TO` / `STEP` | Handles counter and range-based loops. |
| `WHILE` / `DO` | Spawns traditional conditional execution iteration tracks. |
| `REPEAT` / `UNTIL` | Spawns standard bottom-driven boundary loop structures. |
| `FUNCTION` / `PROCEDURE` / `RETURN` | Formulates explicit modular routine structures and scope executions; invoke a routine with `identifier(arguments)`. |
| `BEGIN` | Opens a new local block scope. |
| `END` | Closes a block, control flow statement, or subroutine. |

### Unimplemented Keywords
| Keyword | Purpose |
|---|---|
| `INPUT` | Receiving raw input streams from the tracking host environment context. |
| `EACH` | Collections iteration loops. |
| `CASE` / `OF` / `DEFAULT` | Manages structural multi-option expression selections. |

### Master Token Registry
```
LEFT_PAREN  RIGHT_PAREN
LEFT_BRACKET  RIGHT_BRACKET
PLUS  MINUS  STAR  SLASH  MOD EXP
ASSIGN  EQUAL  NOT_EQUAL  LESSER  LESSER_EQUAL  GREATER  GREATER_EQUAL
IDENTIFIER  STRING  NUMBER
INITIALIZE  SET  INPUT  OUTPUT  PRINT
IF  THEN  ELSE  WHILE  DO  FOR  EACH  IN  TO  STEP  REPEAT  UNTIL
CASE  OF  DEFAULT  FUNCTION  PROCEDURE  RETURN  BEGIN  END
AND  OR  NOT  XOR  TRUE  FALSE  NIL
DOT  COLON  COMMA
EOF
```

### Operators
| Operator | Category | Operands | Associativity | Precedence |
|---|---|---|---|---|
| `(`, `)` | grouping / call | varies | — | 9 (*tightest*) |
| `^`, `**` | arithmetic | binary | right | 8 |
| `-` (unary) | arithmetic | unary | right | 7 |
| `*`, `/`, `%`, `MOD` | arithmetic | binary | left | 6 |
| `+`, `-` | arithmetic | binary | left | 5 |
| `=`, `>`, `>=`, `<`, `<=`, `!=` | comparison | binary | left | 4 |
| `NOT`, `!` | logical | unary | right | 3 |
| `AND`, `&&` | logical | binary | left | 2 |
| `OR`, `\|\|`, `XOR` | logical | binary | left | 1 |
| `<-` | assignment | binary | right | 0 (*loosest*) |

### Literals
| Kind | Syntax | Produces |
|---|---|---|
| `IDENTIFIER` | *see [`Identifiers`](#identifiers)* | A bound reference name to a stored variable context |
| `NUMBER` | Digits with optional single dot fractional notation (e.g., `42`, `3.14`) | IEEE 754 double-precision floating-point runtime values |
| `STRING` | Characters wrapped inside matching double quotation marks (e.g., `"hello"`) | UTF-16 character string runtime values |
| `BOOLEAN` | Case-sensitive Boolean keywords: `TRUE`, `FALSE` | Logic bit values (`true` / `false`) |
| `NIL` | The explicit empty value keyword `NIL` | Null pointer baseline references |

### Identifiers
- Start characters: Letters `a`-`z`, `A`-`Z`, or an underscore `_`
- Continue characters: Letters `a`-`z`, `A`-`Z`, numbers `0`-`9` or an underscore `_`
- Case-sensitive: **Yes**.
- Compound instructions like `END IF` or `ELSE IF` are scanned as independent tokens (`END` followed by `IF`) and handled at the grammar phase. 
- Variable names cannot perfectly match any singular keyword identifier list.
- String Boundaries: String literals must begin and end with explicit double quotes (`"`). Direct use of single quotes (`'`) are not recognized and will throw a lexical error.
- Multi-line Strings: String literals cannot span multiple lines. Hitting a newline character `\n` before finding the closing double quote will immediately terminate scanning and trigger an `Unterminated String` static error (Exit Code `65`).
- Escape Characters: `SudoCode` strings do not process backslash escape sequences (like `\n` or `\t`) within text literals. A backslash is treated as a literal text character.

### Comments
- Line comments: `>>`
- Block comments: Not supported
- Nesting: Not supported
- Harness note: `comment_prefix` in `tests/lab*/manifest.json` is set to "`>>`".

## Whitespace and termination
- Whitespace significant: **No**. Whitespace acts as a delimiter to distinguish individual words and symbols but does not dictate program structural grouping or indent validation.
- Statement terminator: **None**. During tokenization, newlines are treated as whitespace and are tracked through token line numbers. In `--parse` and `--eval` modes, each physical line may contain at most one top-level expression. In program mode, statements follow the statement grammar rather than newline boundaries.
- Block delimiters: **Marked explicitly** by `BEGIN` and `END`, or by matching control flow and subroutine keywords such as `IF ... END IF` and `FUNCTION ... END FUNCTION`. Blocks may be nested.
- Grouping delimiters: Standard parentheses `(` and `)` are used to force expression precedence and enclose function/procedure parameters.
- Token separators: 
  - Commas `,` are used to separate parameters in subroutine declarations and arguments in calls.
  - Colons `:`, brackets `[` and `]`, and dots `.` are recognized by the scanner but are not currently used by the grammar.

## Token output format
```
Token(type=INITIALIZE, lexeme=INITIALIZE, literal=null, line=1)
Token(type=IDENTIFIER, lexeme=counter, literal=null, line=1)
Token(type=ASSIGN, lexeme=<-, literal=null, line=1)
Token(type=NUMBER, lexeme=10, literal=10.0, line=1)
Token(type=EOF, lexeme=, literal=null, line=1)
```
- `type`: The internal enum categorization of the matched string token.
- `lexeme`: The literal exact substring sequence sliced directly from the `.sudo` raw file.
- `literal`: The interpreted object primitive representation (unboxed strings, parsed double precision values, or `null`).
- `line`: The tracker value pointing to the line number the token was detected on.

## Grammar
```
program         → statement* EOF

statement       → initializeStmt
                | setStmt
                | printStmt
                | block
                | assignmentStmt
                | ifStmt
                | whileStmt
                | forStmt
                | repeatStmt
                | functionDecl
                | procedureDecl
                | returnStmt
                | callStmt

initializeStmt  → "INITIALIZE" IDENTIFIER "<-" expression
setStmt         → "SET" IDENTIFIER "<-" expression
printStmt       → ( "PRINT" | "OUTPUT" ) expression
block           → "BEGIN" statement* "END"
assignmentStmt  → IDENTIFIER "<-" assignment
ifStmt          → "IF" expression "THEN" statement*
                  ( "ELSE" statement* )? "END" "IF"
whileStmt       → "WHILE" expression "DO" statement*
                  "END" "WHILE"
forStmt         → "FOR" IDENTIFIER "IN" expression "TO" expression
                  ( "STEP" expression )? "DO" statement* "END" "FOR"
repeatStmt      → "REPEAT" statement* "UNTIL" expression
                  "END" "REPEAT"
functionDecl    → "FUNCTION" IDENTIFIER "(" parameters? ")"
                  statement* "END" "FUNCTION"
procedureDecl   → "PROCEDURE" IDENTIFIER "(" parameters? ")"
                  statement* "END" "PROCEDURE"
parameters      → IDENTIFIER ( "," IDENTIFIER )*
returnStmt      → "RETURN" expression?
callStmt        → IDENTIFIER "(" arguments? ")"
                  ( "(" arguments? ")" )*
arguments       → expression ( "," expression )*
expression      → assignment
assignment      → logicalOr ( "<-" assignment )?
logicalOr       → logicalAnd ( ( "OR" | "||" | "XOR" ) logicalAnd )*
logicalAnd      → logicalNot ( ( "AND" | "&&" ) logicalNot )*
logicalNot      → ( "NOT" | "!" ) logicalNot | comparison
comparison      → term ( ( ">" | ">=" | "<" | "<=" | "=" | "!=" ) term )*
term            → factor ( ( "-" | "+" ) factor )*
factor          → unary ( ( "*" | "/" | "%" | "MOD" ) unary )*
unary           → "-" unary | power
power           → call ( ( "^" | "**" ) power )?
call            → primary ( "(" arguments? ")" )*
primary         → NUMBER | STRING | "TRUE" | "FALSE" | "NIL" | 
                  IDENTIFIER | "(" expression ")"
```
Notes on deviations from the textbook grammar:
- Expression-level `assignment` is right-associative and checked structurally rather than by looking ahead for `IDENTIFIER "<-"`: the parser parses the left side as a full `logicalOr` expression first, then verifies at parse time that the result is a valid assignment target (an `Expr.Variable`). An invalid target (e.g. `1 + 1 <- 5`) is a parse error, not a scan error.
- `^` and `**` (exponentiation) are right-associative, matching mathematical convention (`2^3^2` parses as `2^(3^2)`, not `(2^3)^2`).
- Unary `-` sits between `factor` and `power`, binding tighter than `*`/`/` but looser than `^`. This means `-2^2` parses as `-(2^2) = -4`, matching the reading Python and standard mathematical notation use, rather than `(-2)^2 = 4`.
- `NOT` sits above `comparison` (looser), not down near `factor`/`term`, so that `NOT a = b` parses as `NOT (a = b)` rather than `(NOT a) = b`.
- The grammar covers both expressions and statements, including variable initialization, assignment, output, and nested `BEGIN ... END` blocks. The `--parse` and `--eval` modes retain the earlier expression grammar, while the REPL accepts both statements and bare expressions. Program mode also supports conditional statements, loops, subroutine declarations, calls, and return statements.
- Call expressions bind more tightly than exponentiation and may be chained.
- Standalone calls must begin with an identifier. Other bare expressions are accepted only in REPL mode.
- An optional return expression must begin on the same physical line as its `RETURN` keyword.

## Parse output format
`--parse` prints one line per top-level expression parsed from the file, in prefix parenthesized form: the operator (or a fixed keyword) comes first, followed by its operands, all wrapped in parentheses.
```
Token(type=NUMBER, ...) + Token(type=NUMBER, ...) → (+ 1.0 1.0)

X <- 17 → (assign X 17.0)

(1 + 2) * 3 → (* (group (+ 1.0 2.0)) 3.0)

NOT 3 → (NOT 3.0)
```
- Binary expressions print as `(OPERATOR LEFT RIGHT)`, using the operator's lexeme (e.g. `+`, `-`, `=`, `AND`).
- Unary expressions print as `(OPERATOR OPERAND)`.
- Grouped expressions print as `(group INNER)` — the parentheses themselves are not part of the tree, so the printer reinserts a `group` marker to make the grouping visible in output.
- Assignments print as `(assign NAME VALUE)`.
- Variables print as their identifier name (bare, no wrapping).
- Numbers print using the same convention as token output: 
  - an integral double prints with one decimal place (`5` → `5.0`); 
  - a fractional double prints its natural decimal form (`5.25` → `5.25`).
- Booleans print as lowercase `true` / `false`.
- `NIL` prints as `nil`.
- File-splitting rule: Each physical line contains at most one top-level expression. A newline terminates the current top-level expression, and `--parse` prints one AST line for each valid expression. Multiple expressions on the same physical line are rejected as a syntax error.
- Rejections: a file containing a syntax error prints nothing to stdout, reports `[Line N] Parsing Error: ...` diagnostics to stderr, and exits with code `65`. The parser attempts to recover after each error by synchronizing to the next line so multiple errors in one file can be reported in a single run.
  
## Semantics

### Values and types
`SudoCode` supports four primitive runtime types and callable values, all managed dynamically in the host architecture:
- **Numbers**: Represented inside the host engine environment as native C# `double` precision variables for dynamic typing compatibility.
- **Strings**: Stored and tracked as native .NET `string` objects.
- **Booleans**: Represented via native C# `bool` flags (`true` and `false`).
- **Nil**: Represents the explicit absence of a value, mapped straight to a native C# `null` reference value.
- **Callable values**: Native functions and user-defined functions and procedures implement the `ICallable` interface. User-defined callables capture their defining environment.

### Value printing
- Numbers: Prints without trailing decimals if it is an integer representation (e.g., `5`), or with explicit fractional scales if a true floating-point value is maintained (e.g., `5.25`).
- Strings: Extracted and printed directly to standard output without surrounding quotation marks.
- Booleans: Prints explicitly as the lowercase textual literals `true` and `false`.
- Nil: Prints explicitly as the lowercase textual literal `nil`.
- Output: `PRINT` and `OUTPUT` evaluate an expression and print its value on a separate line to stdout.
- Standalone initialization and assignment produce no output in program mode.
- Standalone subroutine calls discard their return values in program mode. Explicit output inside the subroutine is still displayed.
- The REPL prints the results of bare expressions and preserves global bindings between inputs.

### Truthiness
`SudoCode` follows a strict truthiness evaluation rule:
- Only the Boolean flag value `FALSE` and the empty object state `NIL` are interpreted as falsy conditions.
- Every other initialized value type, object, number, or string (including an empty string) is resolved as **true**.

### Operator semantics
- Arithmetic: Requires both matching operands to be `NUMBER` types. Any alternative configuration throws a runtime error.
- `+`: Adds two numbers. If either operand is a string, it performs string concatenation (e.g., `"Value: " + 5` produces `"Value: 5"`).
- Mixed types: Triggers an operational type-mismatch error unless evaluated by string concatenation setups.
- Comparison: Allowed exclusively between numerical items.
- Equality across types: Comparing different types (e.g., matching a string to a number) resolves directly as `false` safely without triggering a system crash.
- Logical operators: `NOT`, `AND`, `OR`, and `XOR` evaluate operands according to SudoCode truthiness and produce Boolean results.
- Short-circuit evaluation: `AND` skips its right operand when the left operand is falsy. `OR` skips its right operand when the left operand is truthy. `XOR` evaluates both operands.
- Division or modulo by zero: Causes a runtime evaluation error with exit code `70`.

### Scope and bindings
- Lab 3 expression-evaluator behavior: The `<-` operator can create or update a variable binding. In Lab 4 programs and the REPL, `<-` is shorthand for `SET` and requires an existing variable.
- Redeclaration in the same scope: Attempting to `INITIALIZE` a variable that already exists in the current scope causes a runtime error exiting under code `70`.
- Uninitialized variables: Not supported. Every `INITIALIZE` declaration requires an initializer.
- Mutability: Variable bindings are mutable. Their values and runtime types may change through assignment.
- Scope: Lexical scope. Each `BEGIN ... END` block creates a local environment enclosed by its parent environment. Subroutine calls create fresh local environments enclosed by their defining environments rather than the caller's environment.
- Binding time: Bindings are created at runtime when `INITIALIZE` executes, after its initializer is evaluated.
- Storage lifetime: Global bindings persist throughout program execution or the REPL session. Local environments normally last for the duration of their block or subroutine call, but captured environments may remain accessible through callable objects.
- Shadowing: An inner declaration may shadow an enclosing binding with the same name. Lookup and assignment select the nearest existing binding.
- Undefined name: Referencing or assigning an undefined variable produces a line-numbered runtime error on stderr. Program execution stops with exit code `70`, while the REPL returns to its prompt.

### Control flow

- `IF ... THEN ... ELSE ... END IF`: Executes the selected branch according to the condition's truthiness. The `ELSE` branch is optional.
- `WHILE ... DO ... END WHILE`: Checks its condition before each iteration.
- `FOR ... IN ... TO ... STEP ... DO ... END FOR`: Iterates over an inclusive numeric range. The default step is `1`; negative steps are supported, while a zero step produces a runtime error. Non-finite range values and steps that cannot advance the loop counter also produce runtime errors.
- `REPEAT ... UNTIL ... END REPEAT`: Executes its body at least once and stops when the condition becomes truthy.
- Control flow bodies execute in local block environments.

### Functions and procedures

- Declaration: `FUNCTION` and `PROCEDURE` register named callable values in the current environment when their declarations execute.
- Arguments: Arguments are evaluated from left to right in the caller's environment and bound to local parameters.
- Execution: Each call creates a fresh local environment, allowing repeated calls to maintain separate local bindings.
- Lexical capture: A user-defined callable retains a reference to its defining environment. Names are resolved through this environment rather than the caller's environment.
- Loop capture: Closures created during a `FOR` loop share its loop variable binding. Escaping closures observe the final value of that binding.
- Return behavior: `RETURN` exits the current subroutine, including from nested control flow statements. A function without a return value produces `NIL`.
- Procedures: A procedure produces `NIL`, even when its return statement contains an expression.
- Context restoration: The caller's environment is restored after normal completion, an explicit return, or a runtime error.
- Arity mismatch: Passing the wrong number of arguments produces a runtime error with exit code `70`.
- Invalid calls: Attempting to call a non-callable value produces a runtime error with exit code `70`.
- Illegal return: Executing `RETURN` outside a subroutine produces a runtime error with exit code `70`.

## Native functions
Native functions are available in programs and the REPL. They are registered in
the global environment and may be called like user-defined functions.

| Name | Arguments | Returns | Notes |
|---|---|---|---|
| `TYPEOF(value)` | One value | `STRING` | Returns `NUMBER`, `STRING`, `BOOLEAN`, `NIL`, or `SUBROUTINE`. |
| `TOSTRING(value)` | One value | `STRING` | Converts a value to text; `NIL` becomes `nil`, Booleans are lowercase, and numbers use invariant-culture formatting. |
| `SUBSTRING(source, start, length)` | `STRING`, `NUMBER`, `NUMBER` | `STRING` | `start` is a 1-based whole number; `length` is a non-negative whole number. |

`SUBSTRING` reports a runtime error if `source` is not a string, either numeric argument is not a whole number, `start` is less than 1, `length` is negative, or the requested range exceeds the source. A zero-length slice is valid at any start from the first character through the position immediately after the last character, including for an empty source. Numeric ranges are validated before integer conversion to prevent overflow.

Native calls with the wrong arity or invalid arguments produce a runtime diagnostic at the call site, formatted as `[Line N] Runtime Error: ...`, and exit with code `70`.

## Errors and diagnostics
Message format:

```text
[Line 3] Lexical Error: Unexpected character '@' found in scan block.
[Line 5] Runtime Error: Division by zero
```

| Failure | Exit code |
|---|---|
| lexical error | `65` |
| syntax error | `65` |
| runtime error | `70` |


## Testing conventions
| Folder | Activity | Mode | Flag |
|---|---|---|---|
| tests/lab1 | Scanner | sidecar | `--tokenize` |
| tests/lab2 | Parser | sidecar | `--parse` |
| tests/lab3 | Evaluator | inline | `--eval` |
| tests/lab4 | Context | inline | none |
| tests/lab5 | Functions | inline | none |

Test catalogs below summarize coverage by group rather than listing every
individual case. Labs 1–4 keep their cases in the lab root; Lab 5 additionally
separates native-function, edge, and runtime-error cases into subfolders.

### Lab 1 Tests
| Test | Coverage |
|---|---|
| `00_keywords` | All keyword tokens in token registry are read by the scanner.  |
| `01_identifiers` | Scanner can read variations with variable names. |
| `02_operators` | All operator tokens in token registry are recognized for each symbol and operator. |
| `03_strings` | Scanner properly reads strings (treating backslashes as literal text). |
| `04_numbers` | All numbers are stored with the correct floating value, with ints defaulted to use 1 decimal place. |
| `05_comments` | Comments ignore all character following its lexeme.  |
| `06_whitespace` | Validates that spaces, tabs, and newlines do not generate tokens. Newlines only update line numbers. |
| `07_boundaries` | Reads the correct token based on different character combinations and boundaries (like `<-` vs `<`). |
| `08_empty` | Shows only `EOF` as the only token. |
| `09_sample` | Reads a sample code and returns the correct tokens |
| `10_escape_sequences` | Verifies that backslashes in strings are treated as literal text. |
| `err_invalid_char` | Should return nothing, with exit code `65` after detecting an invalid character.  |
| `err_string` | Should return nothing, with exit code `65` after an unclosed string instance |
| `err_multiline_string` | Should return nothing, with exit code `65` when a string spans multiple lines. |

### Lab 2 Tests
| Test | Coverage |
|---|---|
| `00_literals` | Covers integer and fractional numbers, strings (including empty strings), Boolean values, and `NIL`. |
| `01_precedence` | Verifies precedence across arithmetic, exponentiation, comparison, and logical levels, including alternate operator forms. |
| `02_associativity` | Verifies left associativity for subtraction, division, `%`, and `MOD`, and right associativity for exponentiation and assignment. |
| `03_grouping` | Verifies grouping expressions, including nested/redundant parentheses and grouping that changes expression structure. |
| `04_unary` | Covers unary minus, `NOT`/`!`, chained unary operators, and unary/exponentiation precedence. |
| `05_line_boundaries` | Verifies that each physical line is parsed as a separate top-level expression. |
| `06_logical` | Covers comparison, `NOT`, `AND`, `OR`, and `XOR` expressions and their precedence. |
| `07_assignment` | Covers variables, simple assignment, assignment precedence, and chained right-associative assignment. |
| `08_mixed` | Verifies a mixed expression spanning multiple precedence levels. |
| `09_empty` | Verifies that an empty source file produces no AST output and exits successfully. |
| `10_comment_only` | Verifies that a comment-only source file produces no AST output and exits successfully. |
| `err_invalid_char` | Rejects input containing a lexical error during parsing. |
| `err_invalid_assignment` | Rejects an assignment whose left-hand side is not a variable. |
| `err_invalid_expression` | Rejects a token that cannot begin an expression. |
| `err_missing_operand` | Rejects a binary operator with a missing right-hand operand. |
| `err_multiple_expressions` | Rejects multiple top-level expressions on the same physical line. |
| `err_unclosed_group` | Rejects a parenthesized expression missing its closing `)`. |
| `err_multiline_group` | Rejects a grouped expression whose closing parenthesis appears on a different physical line. |

### Lab 3 Tests
| Test | Coverage |
|---|---|
| `00_literals` | Evaluates numbers, strings, Boolean values, and `NIL`. |
| `01_arithmetic` | Evaluates arithmetic operators and arithmetic precedence. |
| `02_strings` | Evaluates string concatenation, including concatenation with other values. |
| `03_comparison` | Evaluates numerical comparison operators. |
| `04_equality` | Evaluates equality and inequality across same and different value types. |
| `05_logical` | Evaluates `NOT`, `AND`, `OR`, and `XOR` using SudoCode truthiness rules. |
| `06_grouping_mixed` | Evaluates grouping and expressions combining multiple operator types and precedence levels. |
| `07_assignment` | Evaluates variable lookup, assignment, reassignment, and chained assignment. |
| `err_arithmetic_string` | Reports a runtime error for invalid arithmetic operand types. |
| `err_comparison_types` | Reports a runtime error for invalid comparison operand types. |
| `err_division_zero` | Reports a runtime error for division by zero and stops further evaluation. |
| `err_negate_nonnumber` | Reports a runtime error when unary negation is applied to a non-number. |
| `err_static` | Reports a syntax error before evaluation for malformed input. |
| `err_undefined_variable` | Reports a runtime error when an undefined variable is referenced. |

### Lab 4 Tests
| Test | Coverage |
|---|---|
| `00_initialization` | Declares values and prints initialized numbers, strings, booleans, and `NIL`; covers `PRINT` and `OUTPUT`. |
| `01_set_updates` | Updates existing variables with both `SET` and its `<-` shorthand, confirming other bindings retain their values. |
| `02_block_shadowing` | Verifies nested scopes shadow bindings, and assignments update only the nearest shadowed binding. |
| `03_block_outer_assignment` | Verifies `SET` and `<-` shorthand update the nearest enclosing binding while declarations remain local to the block. |
| `04_variable_to_variable` | Covers variable-to-variable initialization and updates using both `SET` and `<-`, including value-copy behavior. |
| `05_no_output` | Verifies that initialization and assignment produce no output. |
| `06_assignment_expression` | Verifies assignment within an expression and the updated variable value. |
| `err_initialize_redeclaration` | Reports a runtime error when `INITIALIZE` redeclares a name in the same scope. |
| `err_initialize_redeclaration_block` | Reports a runtime error when a block redeclares a name in that same block scope. |
| `err_scope_leak` | Reports a runtime error when a block-local variable is referenced after its scope ends. |
| `err_undefined_set` | Reports a runtime error when `SET` targets an undefined variable. |
| `err_undefined_assignment` | Reports a runtime error when `<-` shorthand targets an undefined variable. |
| `err_undefined_assignment_value` | Reports a runtime error when an assignment value references an undefined variable. |
| `err_set_non_identifier` | Rejects a numeric literal as a `SET` target. |
| `err_initialize_non_identifier` | Rejects a string literal as an `INITIALIZE` target. |
| `err_set_keyword_target` | Rejects a reserved keyword as a `SET` target. |
| `err_unclosed_block` | Rejects a `BEGIN` block missing its closing `END`. |

### Lab 5 Tests
The numbered core suites are at the Lab 5 root and run consecutively from `00` through `14`. Boundary and special-case suites use the unnumbered `extra+edge/` folder; native-function suites are grouped under `natives/`; runtime errors remain under `errors/`.

| Group | Location | Coverage |
|---|---|---|
| Core | `tests/lab5/` | Operators, control flow, functions, procedures, recursion, and calls. |
| Edge | `tests/lab5/extra+edge/` | Boundary ranges, empty/zero-argument behavior, unusual returns, shadowing, lexical scope, loop capture, and native substring boundaries. |
| TYPEOF | `tests/lab5/natives/typeof.sudo` | Primitive and subroutine types, expressions, variables, and nested calls. |
| TOSTRING | `tests/lab5/natives/tostring.sudo` | Primitive values, expressions, and subroutines. |
| SUBSTRING | `tests/lab5/natives/substring.sudo` | Source slicing and expression arguments. |
| Runtime errors | `tests/lab5/errors/` | Invalid calls, arguments, loop ranges, native-function inputs, and substring overflow boundaries. |

Run locally with:
```bash
curl -sSL https://raw.githubusercontent.com/WhiteLicorice/cmsc-124-harness/v1.1/run_tests.py -o run_tests.py
./build.sh
python3 run_tests.py tests/lab0
python3 run_tests.py tests/lab1
python3 run_tests.py tests/lab2
python3 run_tests.py tests/lab3
python3 run_tests.py tests/lab4
python3 run_tests.py tests/lab5
```

## Sample code

For a working example of variable initialization, assignment, and local scope, see [`examples/budget.sudo`](examples/budget.sudo).

Run with: `./run examples/budget.sudo`

### Even numbers

The following example demonstrates range-based repetition and conditional execution.

Source: [`examples/even_numbers.sudo`](examples/even_numbers.sudo)

Run with: `./run examples/even_numbers.sudo`

```text
INITIALIZE counter <- 1
FOR i IN 1 TO 5 DO
    IF i MOD 2 = 0 THEN
        PRINT i
        SET counter <- counter + 1
    END IF
END FOR
```

Expected output:
```text
2
4
```

### Prime numbers

This example uses `isPrime` to test divisors, then `printPrimes` to list primes through 20 and return their count. It demonstrates functions, loops, conditionals, and early returns.

Source: [`examples/prime_numbers.sudo`](examples/prime_numbers.sudo)

Run with: `./run examples/prime_numbers.sudo`

Expected output:
```text
Prime numbers up to 20:
2
3
5
7
11
13
17
19
Total primes: 8
```

### Functions and procedures

Functions return values that can be used within expressions, while procedures
can be invoked as standalone statements.

```text
FUNCTION add(a, b)
    RETURN a + b
END FUNCTION

PROCEDURE display(value)
    PRINT "Result: " + value
END PROCEDURE

display(add(3, 5))
```

Expected output:

```text
Result: 8
```

## Design rationale
`SudoCode` was intentionally designed to capture the structural clarity of classic academic pseudocode while eliminating C-style syntax clutter. We explicitly decoupled our keywords to follow simple, clean, individual token blocks (such as processing `END` and `IF` as separate tokens rather than a single compound lexeme), allowing our parser rules to safely establish scope logic. We distinguish declaration (`INITIALIZE`), which creates a binding in the current scope, from mutation (`SET`), which updates the nearest existing binding. In Lab 4, `x <- value` is a shorthand for `SET x <- value` and follows the same update rules.

Our most significant mid-design pivot was removing the dual assignment meaning of the `TO` keyword. Originally conceptualized for assignments (e.g., `SET x TO 5`), this created a parsing ambiguity with traditional `FOR i IN 1 TO 10` iteration limits. We resolved this conflict by adopting the universal pseudocode assignment arrow (`<-`) and reserving `TO` strictly for loop boundaries. We also opted out of using curly braces, leaning entirely into matching text boundaries (like `IF` paired with `END IF`) to keep program code clean, flowing, and readable. It was also decided to allow for alternative symbols such as `\|\|` and `&&` for shorthand input for more flexible code with the conceptualized language. 

## Known limitations
- Only line comments (`>>`) are supported; Standard multi-line block commenting structures are completely unsupported; documentation annotations are restricted strictly to single-line `>>` prefixes.
- Compact mutating expressions such as `++`, `--`, or `+=` are not supported; use `SET x <- x + 1` or `x <- x + 1`.
- Escape code literals (such as `\n` or `\t`) inside text strings are currently treated as uninterpreted character sets rather than active formatting commands.
- `INPUT`, `EACH`, `CASE`, `OF`, and `DEFAULT` are reserved and scanned as keywords but are not implemented as statements. Brackets and dots are also tokenized but have no grammar or runtime behavior.
- Multiline REPL input currently supports `BEGIN ... END` blocks but does not yet fully support compound control flow and subroutine declarations.
- Deep recursive calls are limited by the host runtime's call stack.

## Changelog
| Activity | What changed in the language |
|---|---|
| Lab 0 | Project setup, build and run scripts, initial test harness, and CI configuration established. |
| Lab 1 | Lexical specifications defined; scanner implementation and lexical rules for tokens, operators, literals, comments, and whitespace established. |
| Lab 2 | Expression grammar defined; parser, AST representation and printer, operator precedence and associativity, assignment and logical expressions, and syntax error handling established. |
| Lab 3 | Expression evaluation implemented; runtime values, truthiness, arithmetic, string concatenation, comparisons, equality, logical operations, variable assignment, and runtime error handling established. |
| Lab 4 | Statement execution and nested scopes established; `INITIALIZE` rejects same-scope redeclarations while allowing shadowing, and `SET` plus `<-` update the nearest existing binding. |
| Lab 5 | Short-circuit evaluation, conditional statements, loops, subroutine declarations, native functions (`TYPEOF`, `TOSTRING`, and `SUBSTRING`), callable execution, parameter binding, lexical environment capture, return handling, and standalone calls implemented. |
