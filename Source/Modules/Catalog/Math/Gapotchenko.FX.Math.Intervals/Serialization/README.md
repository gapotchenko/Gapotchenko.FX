# Interval Text Serialization

## Interval Forms

- `[a,b]`, `[a,b)`, `(a,b]`, and `(a,b)` use square brackets for included bounds and parentheses for excluded bounds. European forms such as `]a,b[` are also accepted.
- `{}` and `∅` represent the empty interval. `{a}` represents a singleton.
- Unquoted `inf` and `∞` denote an unbounded upper end. A leading `+` is also accepted. Unquoted `-inf` and `-∞` denote an unbounded lower end. An unbounded end must be exclusive. `inf` is case-insensitive.
- A multi-interval joins complete intervals with `|` or `∪`. A lone `inf` or `∞` represents the entire domain.

The `G` format uses ASCII syntax. The `U` format uses `∅`, `∞`, and `∪` where applicable.

## Separators and Quoting

Exactly one unquoted semicolon can separate the two endpoints and permit commas in unquoted endpoint text. With no unquoted semicolon, a single unquoted comma is required. The formatter chooses `;` when either formatted endpoint contains a comma, so a decimal-comma interval can be written as `[1,5;2,75]`.

Double quotes can enclose an entire endpoint. Brackets, separators, and infinity spellings inside quotes are literal text. Quoted text recognizes two escape sequences.

- `\"` represents a double quote.
- `\\` represents a backslash.

Whitespace around an endpoint is ignored. Quoted text preserves whitespace and can be empty. The decoded text is interpreted as the interval's value type using the chosen culture.

```text
["a,b","x] | [y")
["a\"b","c\\d"]
{""}
```

The first example has the bounds `a,b` and `x] | [y`. The second has the bounds `a"b` and `c\d`. The third is a singleton whose value is the empty string.

## Null Bound Values

A blank endpoint represents a finite null value when the endpoint type admits null.
For example, `[,]` is a singleton containing null and `[,5]` has an inclusive null
lower bound. Quoted empty text (`""`) is converted as text, so for strings
`["",""]` is a singleton containing the empty string.

Use an explicit infinity token for an unbounded end, as in `(-inf,5]`.
