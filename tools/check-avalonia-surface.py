"""Report declared public type-name overlap, not Avalonia feature or WinUI parity."""

import argparse
from collections import defaultdict
import json
from pathlib import Path
import re


ROOT = Path(__file__).resolve().parent.parent
IDENT = re.compile(r"@?(?!\d)\w+")
RAW = re.compile(r'\$*("{3,})')
QUOTED = re.compile(r'''(?:\$@|@\$|@|\$)?"|' ''', re.VERBOSE)
TYPE_WORDS = {"class", "struct", "interface", "enum", "record", "delegate"}
MODIFIERS = {"abstract", "sealed", "static", "partial", "readonly", "ref", "unsafe", "new", "file"}


def skip_comment(source, i):
    if source.startswith("//", i):
        end = source.find("\n", i + 2)
        return len(source) if end < 0 else end
    if source.startswith("/*", i):
        end = source.find("*/", i + 2)
        return len(source) if end < 0 else end + 2
    return i


def skip_interpolation(source, i):
    level = 1
    while i < len(source):
        end = skip_comment(source, i)
        if end != i:
            i = end
            continue
        end = skip_literal(source, i)
        if end != i:
            i = end
            continue
        if source[i] == "{":
            level += 1
        elif source[i] == "}":
            level -= 1
            if not level:
                return i + 1
        i += 1
    return i


def skip_literal(source, i):
    raw = RAW.match(source, i)
    if raw:
        end = source.find(raw[1], raw.end())
        return len(source) if end < 0 else end + len(raw[1])
    match = QUOTED.match(source, i)
    if not match:
        return i
    opener = match[0]
    quote = opener[-1]
    verbatim = "@" in opener
    interpolated = "$" in opener
    i = match.end()
    while i < len(source):
        char = source[i]
        if not verbatim and char == "\\":
            i += 2
        elif char == quote:
            if verbatim and source.startswith(quote * 2, i):
                i += 2
            else:
                return i + 1
        elif interpolated and source.startswith("{{", i):
            i += 2
        elif interpolated and char == "{":
            i = skip_interpolation(source, i + 1)
        else:
            i += 1
    return i


def tokens(source):
    i = 0
    while i < len(source):
        char = source[i]
        if char.isspace():
            i += 1
            continue
        end = skip_comment(source, i)
        if end != i:
            i = end
            continue
        if char == "#" and not source[source.rfind("\n", 0, i) + 1:i].strip():
            line_end = source.find("\n", i + 1)
            i = len(source) if line_end < 0 else line_end
            continue
        end = skip_literal(source, i)
        if end != i:
            yield "«literal»"
            i = end
            continue
        ident = IDENT.match(source, i)
        if ident:
            yield ident[0]
            i = ident.end()
        else:
            yield char
            i += 1


def is_identifier(tok):
    return IDENT.fullmatch(tok) is not None


def generic_tail(parts, start):
    if start >= len(parts) or parts[start] != "<":
        return 0, start
    level, arity = 0, 1
    for i in range(start, len(parts)):
        tok = parts[i]
        if tok == "<":
            level += 1
        elif tok == ">":
            level -= 1
            if level == 0:
                return arity, i + 1
        elif tok == "," and level == 1:
            arity += 1
        elif tok in {"{", "}", ";"}:
            break
    return 0, start


def delegate_tail(parts, start):
    # A tuple return type can start with ( and contain a nested type argument.
    level = 0
    for i in range(start, len(parts) - 1):
        tok = parts[i]
        if tok in {"{", "}", ";"}:
            return None
        if tok == "(":
            level += 1
        elif tok == ")":
            level -= 1
        elif level == 0 and is_identifier(tok):
            arity, end = generic_tail(parts, i + 1)
            if end < len(parts) and parts[end] == "(":
                return tok.lstrip("@"), arity
    return None


def declaration_after_public(parts, start):
    modifiers = set()
    while start < len(parts) and parts[start] in MODIFIERS:
        modifiers.add(parts[start])
        start += 1
    if start >= len(parts) or "file" in modifiers:
        return None
    kind = parts[start]
    if kind not in TYPE_WORDS:
        return None
    start += 1
    if kind == "delegate":
        return delegate_tail(parts, start)
    if kind == "record" and start < len(parts) and parts[start] in {"class", "struct"}:
        start += 1
    if start < len(parts) and is_identifier(parts[start]):
        arity, _ = generic_tail(parts, start + 1)
        return parts[start].lstrip("@"), arity
    return None


def public_types(source, namespace_root):
    """Yield namespace, short name, arity for namespace-level source declarations."""
    parts = list(tokens(source))
    file_namespace = ""
    scopes = []
    non_namespace_depth = 0
    i = 0
    while i < len(parts):
        tok = parts[i]
        if non_namespace_depth == 0 and tok == "namespace":
            j = i + 1
            names = []
            while j < len(parts) and is_identifier(parts[j]):
                names.append(parts[j].lstrip("@"))
                j += 1
                if j >= len(parts) or parts[j] != ".":
                    break
                j += 1
            if names and j < len(parts) and parts[j] in {";", "{"}:
                namespace = ".".join(names)
                if parts[j] == ";":
                    file_namespace = namespace
                else:
                    scopes.append(namespace)
                i = j + 1
                continue
        if non_namespace_depth == 0 and tok == "public":
            declared = declaration_after_public(parts, i + 1)
            namespace = ".".join(filter(None, (file_namespace, *scopes)))
            if declared and (namespace == namespace_root or namespace.startswith(namespace_root + ".")):
                yield namespace, *declared
        if tok == "{":
            scopes.append(None)
            non_namespace_depth += 1
        elif tok == "}" and scopes and scopes.pop() is None:
            non_namespace_depth -= 1
        i += 1


def collect(project, namespace_root):
    by_key = defaultdict(set)
    files = 0
    project = project.resolve()
    for path in sorted(project.rglob("*.cs")):
        if not path.resolve().is_relative_to(project):
            continue
        rel = path.relative_to(project)
        if (
            any(s in {"bin", "obj", "generated"} or s.startswith(".") for s in rel.parts[:-1])
        ):
            continue
        files += 1
        group = rel.parts[0] if len(rel.parts) > 1 else "(root)"
        for namespace, name, arity in public_types(path.read_text(encoding="utf-8-sig"), namespace_root):
            by_key[name, arity].add((namespace, group, rel.as_posix()))
    return by_key, files


def show_key(key):
    name, arity = key
    return f"{name}\x60{arity}" if arity else name


def report(source, port):
    known, source_files = collect(source, "AwA.FluentUI")
    observed, port_files = collect(port, "AwA.FluentUI.Avalonia")
    overlap = known.keys() & observed.keys()
    categories = defaultdict(set)
    for key, usages in known.items():
        for _, group, _ in usages:
            categories[group].add(key)

    def details(table, keys):
        return {
            show_key(key): [
                {"namespace": namespace, "category": group, "file": rel}
                for namespace, group, rel in sorted(table[key])
            ]
            for key in sorted(keys)
        }

    return {
        "scope": "Public namespace-level type declarations in the project source trees, matched by short name and generic arity.",
        "limitations": (
            "Lexical source scan only. No compilation, conditional-symbol evaluation, member/inheritance checks, "
            "functional tests, platform verification, or WinUI visual parity."
        ),
        "sourceFilesScanned": source_files,
        "avaloniaFilesScanned": port_files,
        "sourcePublicNames": len(known),
        "avaloniaPublicNames": len(observed),
        "matchedNames": len(overlap),
        "sourceNamesNotObserved": len(known.keys() - observed.keys()),
        "avaloniaOnlyNames": len(observed.keys() - known.keys()),
        "functionalityVerifiedByThisTool": False,
        "categories": {
            group: {"sourcePublicNames": len(keys), "matchedNames": len(keys & overlap)}
            for group, keys in sorted(categories.items())
        },
        "matchedAvaloniaDeclarations": details(observed, overlap),
        "unobservedSourceDeclarations": details(known, known.keys() - observed.keys()),
        "avaloniaOnlyDeclarations": details(observed, observed.keys() - known.keys()),
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, default=ROOT / "src" / "AwA.FluentUI")
    parser.add_argument("--avalonia", type=Path, default=ROOT / "src" / "AwA.FluentUI.Avalonia")
    parser.add_argument("--json", action="store_true", help="emit paths and unobserved names as structured JSON")
    args = parser.parse_args()
    try:
        for root in (args.source, args.avalonia):
            if not root.is_dir():
                raise ValueError(f"project source directory missing: {root}")
        result = report(args.source, args.avalonia)
    except (OSError, ValueError) as exc:
        parser.error(str(exc))
    if args.json:
        print(json.dumps(result, indent=2))
        return 0
    print(
        f"Names observed in both: {result['matchedNames']}/{result['sourcePublicNames']} original "
        f"({result['sourceNamesNotObserved']} original names not observed). "
        f"Avalonia declares {result['avaloniaPublicNames']} names "
        f"({result['avaloniaOnlyNames']} not in original)."
    )
    for group, row in result["categories"].items():
        print(f"  {group}: {row['matchedNames']}/{row['sourcePublicNames']} names")
    print("Matched Avalonia names:", ", ".join(result["matchedAvaloniaDeclarations"]) or "(none)")
    print("Source declarations only. Functionality and WinUI visual parity are not verified by this tool.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

