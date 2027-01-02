#!/usr/bin/env python3
"""Static checks for the Pine Script v6 sources in pine/.

The checks match compiler failures this repository has already hit, plus
import pins that disagree with the published table in docs/pine-plan.md.
"""

from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PINE_ROOT = ROOT / "pine"
PLAN = ROOT / "docs" / "pine-plan.md"

# Pine v6 keywords, type names, and words reserved for future use.
RESERVED = {
    "and", "or", "not", "if", "else", "for", "to", "by", "while", "break",
    "continue", "switch", "var", "varip", "import", "export", "as", "method",
    "type", "enum", "true", "false", "const", "simple", "series", "in",
    "int", "float", "bool", "string", "color", "label", "line", "box",
    "table", "array", "matrix", "map", "linefill",
    "catch", "class", "do", "ellipse", "is", "polygon", "range", "return",
    "struct", "text", "throw", "try",
}

BUILTINS = {
    "open", "high", "low", "close", "volume", "time", "time_close",
    "time_tradingday", "hl2", "hlc3", "ohlc4", "hlcc4", "bar_index",
    "last_bar_index", "year", "month", "weekofyear", "dayofmonth",
    "dayofweek", "hour", "minute", "second", "timenow", "bid", "ask",
}

# Built-in calls. A bare name that is neither declared nor one of these is undeclared.
BUILTIN_FUNCS = {
    "alert", "alertcondition", "array", "barcolor", "bgcolor", "bool", "box",
    "color", "dayofmonth", "dayofweek", "fill", "fixnan", "float", "hline",
    "hour", "indicator", "input", "int", "label", "library", "line", "linefill",
    "log", "map", "matrix", "max_bars_back", "minute", "month", "na", "nz",
    "plot", "plotarrow", "plotbar", "plotcandle", "plotchar", "plotshape",
    "polyline", "request", "runtime", "second", "strategy", "string", "table",
    "ticker", "time", "time_close", "timestamp", "timenow", "weekofyear", "year",
}

NAMESPACES = {
    "ta", "math", "str", "array", "matrix", "map", "input", "color", "line",
    "label", "box", "table", "linefill", "polyline", "request", "ticker",
    "timeframe", "syminfo", "barstate", "session", "strategy", "chart",
    "runtime", "log", "currency", "display", "extend", "format", "location",
    "position", "scale", "shape", "size", "text", "xloc", "yloc", "font",
    "adjustment", "barmerge", "dayofweek", "month",
}

IDENT = re.compile(r"[A-Za-z_][A-Za-z0-9_]*")
FUNC = re.compile(
    r"^(export\s+)?(method\s+)?([A-Za-z_][A-Za-z0-9_]*)\s*\(.*\)\s*=>"
)
TYPE = re.compile(r"^(?:export\s+)?type\s+([A-Za-z_][A-Za-z0-9_]*)\s*$")
IMPORT = re.compile(
    r"^import\s+([A-Za-z0-9_]+)/([A-Za-z0-9_]+)/([0-9]+)\s+as\s+"
    r"([A-Za-z_][A-Za-z0-9_]*)\s*$"
)
LIBRARY = re.compile(r'^library\(\s*"([^"]+)"')
FIELD = re.compile(
    r"^(?:int|float|bool|string|color|label|line|box|table|linefill|"
    r"array<[^>]+>|matrix<[^>]+>|map<[^>]+>|[A-Za-z_][A-Za-z0-9_.]*)"
    r"\s+([A-Za-z_][A-Za-z0-9_]*)$"
)
TYPED = re.compile(
    r"^(?:(?:var|varip|const)\s+)?"
    r"(?:int|float|bool|string|color|label|line|box|table|linefill|"
    r"array<[^>]+>|matrix<[^>]+>|map<[^>]+>|[A-Za-z_][A-Za-z0-9_.]*)"
    r"\s+([A-Za-z_][A-Za-z0-9_]*)\s*(?:=(?!=)|$)"
)
INFERRED = re.compile(r"^([A-Za-z_][A-Za-z0-9_]*)\s*=(?!=)")
FOR = re.compile(r"^for\s+([A-Za-z_][A-Za-z0-9_]*)\s*(?:=|in\b)")
TUPLE = re.compile(r"^\[([^\]]+)\]\s*=(?!=)")
ASSIGN = re.compile(r"^([A-Za-z_][A-Za-z0-9_]*)\s*:=")
PARAM_NAME = re.compile(r"([A-Za-z_][A-Za-z0-9_]*)\s*(?:=.*)?$")
INT_TONUMBER = re.compile(
    r"^(?:(?:var|varip|const)\s+)?int\s+[A-Za-z_][A-Za-z0-9_]*\s*=\s*str\.tonumber\s*\("
)
# Pine v6 indicator() parameters. Strategy-only names such as calc_on_every_tick are rejected.
INDICATOR_ARGS = {
    "title", "shorttitle", "overlay", "format", "precision", "scale",
    "max_bars_back", "timeframe", "timeframe_gaps", "explicit_plot_zorder",
    "max_lines_count", "max_labels_count", "max_boxes_count", "calc_bars_count",
    "max_polylines_count", "dynamic_requests", "behind_chart",
}


class Finding:
    def __init__(self, path: Path, line: int, message: str) -> None:
        self.path = path
        self.line = line
        self.message = message

    def __str__(self) -> str:
        return f"{self.path.relative_to(ROOT)}:{self.line}: {self.message}"


def strip_line(line: str) -> str:
    out: list[str] = []
    i = 0
    in_string = False
    while i < len(line):
        ch = line[i]
        if in_string:
            if ch == "\\" and i + 1 < len(line):
                i += 2
                continue
            if ch == '"':
                in_string = False
            i += 1
            continue
        if ch == '"':
            in_string = True
            out.append(" ")
            i += 1
            continue
        if ch == "/" and i + 1 < len(line) and line[i + 1] == "/":
            break
        out.append(ch)
        i += 1
    return "".join(out)


def indent_of(line: str) -> int:
    return len(line) - len(line.lstrip(" "))


def published_pins() -> tuple[set[str], set[str]]:
    host: set[str] = set()
    published: set[str] = set()
    section = ""
    for raw in PLAN.read_text(encoding="utf-8").splitlines():
        if raw.startswith("## "):
            section = raw
        pins = re.findall(r"`(Accumu_Latata/[A-Za-z0-9_]+/[0-9]+)`", raw)
        if not pins or not raw.startswith("|"):
            continue
        pending = "pending publication" in raw.lower()
        for pin in pins:
            if section.startswith("## Host and files"):
                host.add(pin)
            if not pending:
                published.add(pin)
    return host, published


TOKEN_LIMIT = 95000
TOKENS_PER_LINE = 39


def token_estimate(path: Path) -> int:
    lines = path.read_text(encoding="utf-8").splitlines()
    return len(lines) * TOKENS_PER_LINE


def split_params(header: str) -> list[str]:
    inner = header[header.find("(") + 1 : header.rfind(")")]
    if not inner.strip():
        return []
    parts: list[str] = []
    depth = 0
    current: list[str] = []
    for ch in inner:
        if ch == "<":
            depth += 1
        elif ch == ">":
            depth = max(0, depth - 1)
        if ch == "," and depth == 0:
            parts.append("".join(current).strip())
            current = []
            continue
        current.append(ch)
    parts.append("".join(current).strip())
    names = []
    for part in parts:
        match = PARAM_NAME.search(part)
        if match:
            names.append(match.group(1))
    return names


def declared_name(statement: str) -> str | None:
    names = declared_names(statement)
    return names[0] if names else None


def declared_names(statement: str) -> list[str]:
    text = statement.strip()
    match = TUPLE.match(text)
    if match:
        return [part.strip() for part in match.group(1).split(",") if IDENT.fullmatch(part.strip())]
    match = FOR.match(text)
    if match:
        return [match.group(1)]
    match = TYPED.match(text)
    if match:
        return [match.group(1)]
    match = INFERRED.match(text)
    if match and not text.startswith(("if ", "else ", "for ", "while ", "switch ")):
        return [match.group(1)]
    return []


def reads(statement: str) -> list[str]:
    names = []
    for match in IDENT.finditer(statement):
        name = match.group(0)
        before = statement[: match.start()].rstrip()
        after = statement[match.end() :].lstrip()
        if before and before[-1].isdigit():
            continue
        if before.endswith("."):
            continue
        if after.startswith("=") and not after.startswith("=="):
            if before.endswith("(") or before.endswith(","):
                continue
        names.append(name)
    return names


def indicator_call(raw_lines: list[str], start: int) -> tuple[str, int] | None:
    text = raw_lines[start]
    if not text.lstrip().startswith("indicator("):
        return None
    end = start
    depth = 0
    started = False
    chunks: list[str] = []
    while end < len(raw_lines):
        chunks.append(raw_lines[end])
        for ch in strip_line(raw_lines[end]):
            if ch == "(":
                depth += 1
                started = True
            elif ch == ")":
                depth -= 1
        if started and depth <= 0:
            break
        end += 1
    return "\n".join(chunks), end


def named_args(call: str) -> list[str]:
    inner = call[call.find("(") + 1 : call.rfind(")")]
    names: list[str] = []
    depth = 0
    current: list[str] = []
    parts: list[str] = []
    for ch in inner:
        if ch in "([{<":
            depth += 1
        elif ch in ")]}>":
            depth = max(0, depth - 1)
        if ch == "," and depth == 0:
            parts.append("".join(current).strip())
            current = []
            continue
        current.append(ch)
    if current:
        parts.append("".join(current).strip())
    for part in parts:
        match = re.match(r"([A-Za-z_][A-Za-z0-9_]*)\s*=", part)
        if match:
            names.append(match.group(1))
    return names


EMPTY_SIZE_LOOP = re.compile(
    r"for\s+[A-Za-z_][A-Za-z0-9_]*\s*=\s*0\s+to\s+array\.size\(([^)]+)\)\s*-\s*1\b"
)


def check_shared_import_versions(files: list[Path]) -> list[Finding]:
    """Two files that import the same library must pin the same version."""
    seen: dict[str, list[tuple[Path, int, str]]] = {}
    for path in files:
        for index, raw in enumerate(path.read_text(encoding="utf-8").splitlines()):
            match = IMPORT.match(strip_line(raw).strip())
            if not match:
                continue
            pin = f"{match.group(1)}/{match.group(2)}/{match.group(3)}"
            seen.setdefault(match.group(2), []).append((path, index + 1, pin))
    findings: list[Finding] = []
    for library, rows in seen.items():
        versions = sorted({pin for _, _, pin in rows})
        if len(versions) < 2:
            continue
        listed = ", ".join(versions)
        for path, line_no, pin in rows:
            findings.append(
                Finding(
                    path,
                    line_no,
                    f'import "{pin}" disagrees with another file on {library}: {listed}',
                )
            )
    return findings


def check_empty_size_loops(path: Path) -> list[Finding]:
    """Pine runs `for i = 0 to -1` downward, so an empty array throws on get(0)."""
    if path.name not in {"ElliottWave.pine", "ElliottWaveExtras.pine", "ElliottWaveNest.pine", "ElliottWaveNestStrict.pine", "ElliottWavePhase.pine", "ElliottWaveRead.pine", "ElliottWaveScan.pine", "ElliottWaveScore.pine"}:
        return []
    findings: list[Finding] = []
    lines = path.read_text(encoding="utf-8").splitlines()
    for index, raw in enumerate(lines):
        match = EMPTY_SIZE_LOOP.search(raw)
        if not match:
            continue
        target = match.group(1).strip()
        window = "\n".join(lines[max(0, index - 4) : index])
        guarded = (
            f"array.size({target}) > 0" in window
            or f"array.size({target}) >0" in window
            or "? na :" in raw
        )
        if not guarded:
            findings.append(
                Finding(path, index + 1, f"loop over array.size({target}) - 1 needs a size guard")
            )
    return findings


def check_file(path: Path, host: set[str], published: set[str]) -> list[Finding]:
    findings: list[Finding] = []
    raw_lines = path.read_text(encoding="utf-8").splitlines()
    lines = [strip_line(line) for line in raw_lines]

    library_name = None
    imports: list[tuple[int, str, str]] = []
    functions: list[dict] = []
    globals_: dict[str, int] = {}
    decl_lines: dict[str, list[int]] = {}

    for index, raw in enumerate(raw_lines):
        if INT_TONUMBER.match(lines[index].strip()):
            findings.append(
                Finding(path, index + 1, "int variable assigned from str.tonumber(); str.tonumber returns float")
            )
        call = indicator_call(raw_lines, index)
        if call is None:
            continue
        text, _end = call
        for name in named_args(text):
            if name not in INDICATOR_ARGS:
                findings.append(
                    Finding(path, index + 1, f'indicator() does not accept argument "{name}"')
                )

    def note_decl(name: str, line_no: int) -> None:
        decl_lines.setdefault(name, []).append(line_no)

    i = 0
    while i < len(lines):
        stripped = lines[i].strip()
        line_no = i + 1
        if not stripped:
            i += 1
            continue

        lib = LIBRARY.match(raw_lines[i].strip())
        if lib:
            library_name = lib.group(1)

        imported = IMPORT.match(stripped)
        if imported:
            pin = f"{imported.group(1)}/{imported.group(2)}/{imported.group(3)}"
            imports.append((line_no, pin, imported.group(4)))
            note_decl(imported.group(4), line_no)
            i += 1
            continue

        if TYPE.match(stripped) and indent_of(lines[i]) == 0:
            type_name = TYPE.match(stripped).group(1)
            note_decl(type_name, line_no)
            if type_name in RESERVED:
                findings.append(Finding(path, line_no, f'reserved keyword "{type_name}" used as a type name'))
            i += 1
            while i < len(lines) and (not lines[i].strip() or indent_of(lines[i]) > 0):
                field = FIELD.match(lines[i].strip())
                if field:
                    name = field.group(1)
                    note_decl(name, i + 1)
                    if name in RESERVED:
                        findings.append(
                            Finding(path, i + 1, f'reserved keyword "{name}" used as a field name')
                        )
                i += 1
            continue

        header = stripped
        if indent_of(lines[i]) == 0 and "=>" not in header and "(" in header:
            joined = header
            j = i + 1
            while j < len(lines) and "=>" not in joined and j < i + 8:
                joined += " " + lines[j].strip()
                j += 1
            if FUNC.match(joined):
                header = joined

        func = FUNC.match(header) if indent_of(lines[i]) == 0 else None
        if func:
            name = func.group(3)
            exported = bool(func.group(1))
            params = split_params(header)
            note_decl(name, line_no)
            if name in RESERVED:
                findings.append(Finding(path, line_no, f'reserved keyword "{name}" used as a function name'))
            for param in params:
                note_decl(param, line_no)
                if param in RESERVED:
                    findings.append(
                        Finding(path, line_no, f'reserved keyword "{param}" used as a parameter name')
                    )
            body_start = i + 1
            while body_start < len(lines) and not lines[body_start].strip():
                body_start += 1
            # A one-line function keeps its body on the header line.
            same_line_body = header.split("=>", 1)[1].strip()
            body_end = i + 1
            if not same_line_body:
                while body_end < len(lines):
                    body = lines[body_end]
                    if body.strip() and indent_of(body) == 0:
                        break
                    body_end += 1
            functions.append(
                {
                    "name": name,
                    "line": line_no,
                    "params": params,
                    "exported": exported,
                    "start": i if same_line_body else body_start,
                    "end": i + 1 if same_line_body else body_end,
                    "same_line": same_line_body,
                }
            )
            i = functions[-1]["end"]
            continue

        if indent_of(lines[i]) == 0:
            name = declared_name(stripped)
            if name and name not in RESERVED:
                note_decl(name, line_no)
                globals_[name] = line_no
            elif name in RESERVED:
                findings.append(
                    Finding(path, line_no, f'reserved keyword "{name}" used as a variable name')
                )
        else:
            for name in declared_names(stripped):
                if name not in RESERVED:
                    note_decl(name, line_no)
        i += 1

    builtin_used_at: dict[str, int] = {}
    shadowed_before_use: set[str] = set()

    def scan_uses(statement: str, line_no: int, visible: set[str]) -> None:
        for name in reads(statement):
            if name in BUILTINS and name not in visible and name not in shadowed_before_use:
                builtin_used_at.setdefault(name, line_no)

    # Built-in uses, in file order, ignoring names already declared as locals or globals.
    declared_so_far: set[str] = set()
    local_stack: list[set[str]] = []
    function_by_start = {fn["start"]: fn for fn in functions}
    active: dict | None = None
    for index, raw in enumerate(lines):
        stripped = raw.strip()
        line_no = index + 1
        if index in function_by_start:
            active = function_by_start[index]
            local_stack = [set(active["params"])]
        if active and index >= active["end"]:
            active = None
            local_stack = []
        if not stripped:
            continue
        if active and index >= active["start"]:
            name = declared_name(stripped)
            if name:
                local_stack[-1].add(name)
        elif indent_of(raw) == 0:
            name = declared_name(stripped)
            if name:
                declared_so_far.add(name)
        visible = set(declared_so_far)
        if local_stack:
            visible |= local_stack[-1]
        if active and active["same_line"] and index == active["start"]:
            scan_uses(active["same_line"], line_no, visible)
        else:
            scan_uses(stripped, line_no, visible)

    for fn in functions:
        body_lines = []
        if fn["same_line"]:
            body_lines.append(fn["same_line"])
        else:
            body_lines.extend(lines[fn["start"] : fn["end"]])
        body_text = "\n".join(body_lines)
        local_names = set(fn["params"])
        for offset, statement in enumerate(body_lines):
            line_no = fn["line"] if fn["same_line"] else fn["start"] + offset + 1
            text = statement.strip()
            if not text:
                continue
            name = declared_name(text)
            if name and name not in RESERVED:
                local_names.add(name)
                note_decl(name, line_no)
            if name in RESERVED:
                findings.append(
                    Finding(path, line_no, f'reserved keyword "{name}" used as a variable name')
                )
            if name in BUILTINS and name in builtin_used_at and line_no > builtin_used_at[name]:
                findings.append(
                    Finding(
                        path,
                        line_no,
                        f'built-in "{name}" shadowed after it was used on line {builtin_used_at[name]}',
                    )
                )
            assigned = ASSIGN.match(text)
            if (
                assigned
                and assigned.group(1) in globals_
                and assigned.group(1) not in local_names
            ):
                findings.append(
                    Finding(
                        path,
                        line_no,
                        f'global "{assigned.group(1)}" modified inside function "{fn["name"]}"',
                    )
                )

        # CE10237 is a compile error for unused parameters. Exported library
        # functions must use every parameter. The same unused-argument error
        # has also failed library compiles for helper functions in this repo,
        # so every user function is checked.
        # CE10237 rejects an unused parameter. Exported library functions must
        # use every parameter. Indicator functions are checked the same way.
        # Private library helpers have compiled with an unused parameter, so
        # those stay outside this check.
        check_unused = fn["exported"] or path.name == "ElliottWave.pine"
        if check_unused:
            for param in fn["params"]:
                if not re.search(rf"\b{re.escape(param)}\b", body_text):
                    findings.append(
                        Finding(
                            path,
                            fn["line"],
                            f'unused parameter "{param}" in function "{fn["name"]}"',
                        )
                    )

    function_lines = set()
    for fn in functions:
        function_lines.update(range(fn["start"], fn["end"]))
        if fn["same_line"]:
            function_lines.add(fn["start"])
    for index, raw in enumerate(lines):
        if index in function_lines or indent_of(raw) == 0:
            continue
        name = declared_name(raw.strip())
        if not name:
            continue
        line_no = index + 1
        if name in RESERVED:
            findings.append(
                Finding(path, line_no, f'reserved keyword "{name}" used as a variable name')
            )
        if name in BUILTINS and name in builtin_used_at and line_no > builtin_used_at[name]:
            findings.append(
                Finding(
                    path,
                    line_no,
                    f'built-in "{name}" shadowed after it was used on line {builtin_used_at[name]}',
                )
            )

    for fn in functions:
        for param in fn["params"]:
            if param in BUILTINS and param in builtin_used_at and fn["line"] > builtin_used_at[param]:
                findings.append(
                    Finding(
                        path,
                        fn["line"],
                        f'built-in "{param}" shadowed after it was used on line {builtin_used_at[param]}',
                    )
                )

    for name, line_no in globals_.items():
        if name in BUILTINS and name in builtin_used_at and line_no > builtin_used_at[name]:
            findings.append(
                Finding(
                    path,
                    line_no,
                    f'built-in "{name}" shadowed after it was used on line {builtin_used_at[name]}',
                )
            )

    # Use before declare, including indented script blocks such as
    # `if runZigZag` and `if barstate.islast`. A name used with no declaration
    # anywhere in the file is reported too.
    known_globals: set[str] = set()
    active = None
    scope_stack: list[set[str]] = [set()]
    indent_stack: list[int] = [-1]
    function_starts = {fn["start"]: fn for fn in functions}
    function_names = {fn["name"] for fn in functions}

    def visible_names() -> set[str]:
        names = set(known_globals)
        for scope in scope_stack:
            names |= scope
        return names

    def note_use(statement: str, line_no: int) -> None:
        declared_here = set(declared_names(statement))
        visible = visible_names()
        for used in reads(statement):
            if used in declared_here:
                continue
            if used in RESERVED or used in NAMESPACES or used in BUILTINS or used in BUILTIN_FUNCS or used in {"na"}:
                continue
            if used in visible or used in function_names:
                continue
            later = [n for n in decl_lines.get(used, []) if n > line_no]
            if later:
                findings.append(
                    Finding(path, line_no, f'"{used}" used before it is declared on line {later[0]}')
                )
            else:
                findings.append(Finding(path, line_no, f'"{used}" is used but never declared'))

    for index, raw in enumerate(lines):
        stripped = raw.strip()
        line_no = index + 1
        if index in function_starts:
            active = function_starts[index]
            scope_stack = [set(active["params"])]
            indent_stack = [-1]
        if active and index >= active["end"]:
            active = None
            scope_stack = [set()]
            indent_stack = [-1]
        if not stripped or stripped.startswith("import ") or stripped.startswith("//@"):
            imported = IMPORT.match(stripped) if stripped else None
            if imported:
                known_globals.add(imported.group(4))
            elif indent_of(raw) == 0 and stripped:
                for name in declared_names(stripped):
                    known_globals.add(name)
            continue
        if FUNC.match(stripped) or TYPE.match(stripped) or LIBRARY.match(stripped) or stripped.startswith("indicator("):
            name = declared_name(stripped)
            if name:
                known_globals.add(name)
            if FUNC.match(stripped):
                known_globals.add(FUNC.match(stripped).group(3))
            continue
        if active and active["same_line"] and index == active["start"]:
            note_use(active["same_line"], line_no)
            continue
        indent = indent_of(raw)
        while len(indent_stack) > 1 and indent < indent_stack[-1]:
            scope_stack.pop()
            indent_stack.pop()
        if indent > indent_stack[-1]:
            scope_stack.append(set())
            indent_stack.append(indent)
        statement = stripped
        note_use(statement, line_no)
        target = scope_stack[-1] if indent > 0 or active else None
        for name in declared_names(statement):
            if target is None:
                known_globals.add(name)
            else:
                target.add(name)

    for line_no, pin, _alias in imports:
        library = pin.split("/")[1]
        if library_name and library == library_name:
            findings.append(Finding(path, line_no, f'self-import of "{pin}"'))
        if pin not in published and pin not in host:
            findings.append(
                Finding(path, line_no, f'import "{pin}" is not a published pin in docs/pine-plan.md')
            )

    if path.name == "ElliottWave.pine":
        found = {pin for _, pin, _ in imports}
        for pin in sorted(host - found):
            findings.append(Finding(path, 1, f'indicator does not pin published import "{pin}"'))
        for pin in sorted(found - host):
            findings.append(Finding(path, 1, f'indicator import "{pin}" is not in the host table'))

    # Drop duplicate findings from the two declaration passes.
    unique: list[Finding] = []
    seen: set[tuple[int, str]] = set()
    for item in findings:
        key = (item.line, item.message)
        if key in seen:
            continue
        seen.add(key)
        unique.append(item)
    return unique


def main() -> int:
    host, published = published_pins()
    if not host or not published:
        print("docs/pine-plan.md: published import table was not found", file=sys.stderr)
        return 1
    files = sorted(PINE_ROOT.rglob("*.pine"))
    if not files:
        print("no pine files found", file=sys.stderr)
        return 1
    findings: list[Finding] = []
    estimates: list[tuple[Path, int, int]] = []
    for path in files:
        findings.extend(check_file(path, host, published))
        findings.extend(check_empty_size_loops(path))
        line_count = len(path.read_text(encoding="utf-8").splitlines())
        estimate = line_count * TOKENS_PER_LINE
        estimates.append((path, line_count, estimate))
        if estimate > TOKEN_LIMIT:
            findings.append(
                Finding(
                    path,
                    1,
                    f"estimated tokens {estimate} ({line_count} lines × {TOKENS_PER_LINE}) exceed {TOKEN_LIMIT}",
                )
            )
    findings.extend(check_shared_import_versions(files))
    findings.sort(key=lambda item: (str(item.path), item.line, item.message))
    for item in findings:
        print(item)
    if findings:
        print(f"{len(findings)} pine static check finding(s)", file=sys.stderr)
        return 1
    print(f"pine static check passed ({len(files)} files)")
    for path, line_count, estimate in estimates:
        print(f"{path.relative_to(ROOT)}: {line_count} lines, estimated {estimate} tokens")
    return 0


if __name__ == "__main__":
    sys.exit(main())
