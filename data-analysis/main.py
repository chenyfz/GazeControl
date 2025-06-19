#!/usr/bin/env python3
# parse_jsonl_state_machine.py
"""
按行读取 data/*.jsonL
└─ 根据记录内容动态分派到专属处理函数（状态机 / dispatcher）

python parse_jsonl_state_machine.py
"""
from __future__ import annotations
import json, re, sys, logging
from collections import defaultdict
from dataclasses import dataclass, asdict
from pathlib import Path
from typing import Callable, Dict, Any, Iterator

DATA_DIR = Path(__file__).parent / "data"
FILENAME_RE = re.compile(r"Information_P(\d+)\.jsonL$", re.I)
LOG_LEVEL = "INFO"
OUTPUT_DIR = Path(__file__).parent / "output"

###############################################################################
# 1) tools to read jsonL files
# ###############################################################################
def iter_jsonl_files() -> list[Path]:
    return sorted(DATA_DIR.glob("*.jsonL"))

def extract_pid(fp: Path) -> str:
    m = FILENAME_RE.match(fp.name)
    if not m:
        raise ValueError(f"Bad filename: {fp.name}")
    return m.group(1)

def iter_jsonl_records(fp: Path) -> Iterator[dict[str, Any]]:
    with fp.open(encoding="utf-8") as f:
        for lineno, line in enumerate(f, 1):
            if not (line := line.strip()):
                continue
            try:
                yield json.loads(line)
            except json.JSONDecodeError as e:
                logging.warning("%s:%d JSONDecodeError: %s", fp.name, lineno, e)

###############################################################################
# 2) Context to share between handler
###############################################################################
@dataclass
class Context:
    pid: str | None = None

###############################################################################
# 3) Handlers for one line
###############################################################################
def handle_initialized(record: dict, ctx: Context):
    ctx.pid = record['ParticipantId']

def handle_accuracy_assessment_begin(record: dict, ctx: Context) -> None:
    pass

def handle_accuracy_assessment_update(record: dict, ctx: Context) -> None:
    pass

def handle_default(record: dict, ctx: Context) -> None:
    pass

###############################################################################
# 4)   Dispatcher: Route a line of json to handler
###############################################################################
Handler = Callable[[dict, Context], None]

def build_dispatch_table() -> Dict[str, Handler]:
    return {
        "initialized": handle_initialized,
        "accuracy_assessment_begin": handle_accuracy_assessment_begin,
        "accuracy_assessment_update":  handle_accuracy_assessment_update,
    }

DISPATCH: Dict[str, Handler] = build_dispatch_table()

def dispatch(record: dict, ctx: Context) -> None:
    if "Logging initialized." in record['@mt']:
        kind = "initialized"
    else:
        kind = "default"

    handler = DISPATCH.get(kind, handle_default)
    handler(record, ctx)

###############################################################################
# 5)   Main Procedure: Go through files → dispatch → summary
###############################################################################
def process_file(fp: Path, ctx: Context, max_lines: int | None = None) -> None:

    pid = extract_pid(fp)
    line_cnt = 0
    for record in iter_jsonl_records(fp):
        if max_lines is not None and line_cnt >= max_lines:
            break
        dispatch(record, ctx)
        line_cnt += 1
    logging.info("Done %-20s pid=%2s  lines=%d", fp.name, pid, line_cnt)

def main() -> None:
    logging.basicConfig(level=LOG_LEVEL, format="%(levelname)s: %(message)s")

    for fp in iter_jsonl_files():
        ctx = Context()
        process_file(fp, ctx)

        out_path = OUTPUT_DIR / f"{fp.stem}.json"
        with out_path.open("w", encoding="utf-8") as f:
            data = asdict(ctx)
            json.dump(data, f, ensure_ascii=False, indent=2)

        logging.info("Stats written → %s", out_path)

if __name__ == "__main__":
    main()
