#!/usr/bin/env python3
"""Parse Serilog `.jsonL` experiment logs and export a compact JSON summary.

Key features:
• Screen info, accuracy-assessment, pointing-task extraction
• Per-participant output saved to `output/*.json`
"""
from __future__ import annotations
import json, re, sys, logging
from dataclasses import dataclass, asdict, field
from pathlib import Path
from typing import Callable, Any, Iterator, NamedTuple, Optional, List, Tuple, TypedDict, TypeAlias
from math import sqrt

DATA_DIR = Path(__file__).parent / "data"
FILENAME_RE = re.compile(r"Information_P(\d+)\.jsonL$", re.I)
LOG_LEVEL = "INFO"
OUTPUT_DIR = Path(__file__).parent / "output"
OUTPUT_DIR.mkdir(parents=True, exist_ok=True)

# ---------- type aliases ----------
PercentCoord: TypeAlias = List[Optional[float]]            # [x_pct, y_pct]
SampleTuple: TypeAlias = Tuple[float, Optional[float], Optional[float]]  # (dt_ms, x_pct, y_pct)

# TypedDict for accuracy assessment record (compact)

class AccuracyRecord(TypedDict):
    Target: PercentCoord
    Samples: List[PercentCoord]

###############################################################################
# 1) tools to read jsonL files
# ###############################################################################
def iter_jsonl_files() -> list[Path]:
    """Return all `*.jsonL` files under *DATA_DIR*.

    Raises
    ------
    FileNotFoundError
        If the directory does not exist or contains no matching files.
    """
    if not DATA_DIR.exists():
        raise FileNotFoundError(f"Data directory does not exist: {DATA_DIR}")

    files = sorted(DATA_DIR.glob("*.jsonL"))
    if not files:
        raise FileNotFoundError(f"No *.jsonL files found in {DATA_DIR}")
    return files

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
class PointingSeq:
    """One target sequence inside the precise pointing task."""

    target: PercentCoord                # nearest task point
    start_ts: str                       # ISO time when MagnifyBegin
    start_pos: PercentCoord             # actual refPoint at MagnifyBegin
    updates: List[SampleTuple] = field(default_factory=list)  # MagnifyUpdate snapshots
    stream: List[SampleTuple] = field(default_factory=list)   # GazeStreaming snapshots
    end: Optional[PercentCoord] = None
    end_dt: Optional[float] = None  # milliseconds since start

@dataclass
class MethodStats:
    sequences: list[PointingSeq] = field(default_factory=list)

@dataclass
class Context:
    accuracy_assessments: dict = field(
        default_factory=lambda: {
            "ZoomPursuit": {},
            "ZoomCenter": {},
            "ZoomPad": {},
        }
    )
    screen_info: dict | None = None
    pointing_stats: dict[str, MethodStats] = field(default_factory=dict)  # key=Controller
    current_method: str | None = None
    current_seq: PointingSeq | None = None
    radius_sq_threshold: float | None = None  # computed after screen info
    pid: str | None = None
    pointing_end_counts: dict[str, int] = field(default_factory=dict)

###############################################################################
# 3) Handlers for a single log record
###############################################################################
def handle_initialized(record: dict, ctx: Context):
    ctx.pid = record['ParticipantId']

def handle_accuracy_assessment_begin(record: dict, ctx: Context) -> None:
    # Clear the transient point buffer (no need for `global` when mutating)
    _current_accuracy_points.clear()

def handle_accuracy_assessment_update(record: dict, ctx: Context) -> None:
    # Replace contents of the shared buffer in-place with simplified version
    pts = record.get("Assessment", {}).get("Points", [])
    _current_accuracy_points[:] = [_simplify_accuracy_point(p) for p in pts]

def _parse_scaled_residual_summary_str(s: str) -> dict | None:
    """Parse the *Serilog* message-template formatted string for ScaledResidualInit.

    Example input: "{ Type = ScaledResidualInit, Controller = ZoomCenter, PreMeanErrDeg = 1.15, TargetDeg = 1, ScaleFactor = 0.86, ExpectedPostMeanDeg = 1 }"
    Returns a dict with corresponding keys (all values remain strings except the numeric ones are cast to float where possible).
    """
    if "ScaledResidualInit" not in s:
        return None
    # Remove enclosing braces if present
    s = s.strip()
    if s.startswith("{") and s.endswith("}"):
        s = s[1:-1]
    pairs = [p.strip() for p in s.split(",")]
    kv: dict[str, str] = {}
    for p in pairs:
        if "=" not in p:
            continue
        k, v = [t.strip() for t in p.split("=", 1)]
        kv[k] = v
    if kv.get("Type") != "ScaledResidualInit":
        return None
    # Convert to proper types
    out: dict[str, object] = {
        "Type": kv["Type"],
        "Controller": kv.get("Controller"),
    }
    for num_key in ("PreMeanErrDeg", "TargetDeg", "ScaleFactor", "ExpectedPostMeanDeg"):
        if num_key in kv:
            try:
                out[num_key] = float(kv[num_key])
            except ValueError:
                out[num_key] = kv[num_key]
    return out

def _parse_summary_field(summary_raw: Any) -> dict | None:
    """Return the summary object irrespective of its serialized form.

    Depending on how Serilog was called ({Summary} vs {@Summary}), *summary_raw* may
    already be a dict or just a JSON-encoded string.  If both attempts fail,
    return *None* so that the caller can handle the mismatch.
    """
    if isinstance(summary_raw, dict):
        return summary_raw
    if isinstance(summary_raw, str):
        try:
            return json.loads(summary_raw)
        except json.JSONDecodeError:
            # Fallback: parse "key = value" string
            return _parse_scaled_residual_summary_str(summary_raw)
    return None

def handle_scaled_residual_summary_init(record: dict, ctx: Context) -> None:
    summary_obj = _parse_summary_field(record.get("Summary"))
    if not summary_obj:
        logging.debug("Skip scaled residual event – malformed Summary field: %s", record.get("Summary"))
        return

    assessment = ctx.accuracy_assessments.setdefault(summary_obj.get("Controller"), {})
    assessment["PreMeanErrDeg"] = summary_obj.get("PreMeanErrDeg")
    assessment["TargetDeg"] = summary_obj.get("TargetDeg")
    assessment["ScaleFactor"] = summary_obj.get("ScaleFactor")
    # Attach any collected points (might be empty)
    assessment["Points"] = _current_accuracy_points.copy()

def handle_default(record: dict, ctx: Context) -> None:
    pass

###############################################################################
# 4) Dispatcher: rules are declared once in a table, eliminating repetitive
#    if/elif chains when adding new message types.
###############################################################################
# A handler receives the raw *record* and shared *ctx*.
Handler = Callable[[dict, Context], None]

class EventRule(NamedTuple):
    predicate: Callable[[dict], bool]
    handler: Handler

# Rules are evaluated top-to-bottom; the first matching predicate wins.
EVENT_RULES: list[EventRule] = [
    EventRule(lambda r: "Logging initialized." in r.get("@mt", ""), handle_initialized),
    EventRule(lambda r: "Starting per-method accuracy assessment" in r.get("@mt", ""), handle_accuracy_assessment_begin),
    EventRule(lambda r: "@Assessment" in r.get("@mt", ""), handle_accuracy_assessment_update),
    EventRule(lambda r: _is_scaled_residual_init(r), handle_scaled_residual_summary_init),
]

def dispatch(record: dict, ctx: Context) -> None:
    """Find the first rule whose predicate matches *record* and invoke it."""
    for rule in EVENT_RULES:
        if rule.predicate(record):
            rule.handler(record, ctx)
            return
    # Fallback if no rule matched
    handle_default(record, ctx)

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

    _log_pointing_summary(ctx)

def main() -> None:
    logging.basicConfig(level=LOG_LEVEL, format="%(levelname)s: %(message)s")

    for fp in iter_jsonl_files():
        ctx = Context()
        process_file(fp, ctx)

        out_path = OUTPUT_DIR / f"{fp.stem}.json"
        with out_path.open("w", encoding="utf-8") as f:
            json.dump(asdict(ctx), f, ensure_ascii=False)

        logging.info("Stats written → %s", out_path)

# Transient buffer for accuracy assessment points (cleared per file)
_current_accuracy_points: list = []

# ---------------- Helper predicates -------------------------------------------------

def _is_scaled_residual_init(record: dict) -> bool:
    """Return *True* iff this log record corresponds to *ScaledResidualInit*."""
    summary_obj = _parse_summary_field(record.get("Summary"))
    if not summary_obj:
        return False
    return summary_obj.get("Type") == "ScaledResidualInit"

# ----------------------- Simplification helpers ---------------------------------

def _extract_percentage(sp: dict) -> PercentCoord:
    """Convert ScreenPoint-like dict -> [x_pct, y_pct]."""
    return [sp.get("PercentageX"), sp.get("PercentageY")]

def _simplify_accuracy_point(raw_pt: dict) -> AccuracyRecord:
    """Convert verbose assessment record to compact AccuracyRecord."""
    tgt = _extract_percentage(raw_pt.get("Target", {}))
    samp_raw = raw_pt.get("Samples", [])
    samples: List[PercentCoord] = []
    for s in samp_raw:
        unfiltered = s.get("Unfiltered") or {}
        samples.append(_extract_percentage(unfiltered))
    return {"Target": tgt, "Samples": samples}

# ---------------------------- Task-1 (Pointing) extraction ----------------------------

# Pre-compute 20 layout points (percentage space) using same algorithm as C#

def _generate_task_points() -> list[tuple[float, float]]:
    total_cols, total_rows = 7, 6
    inner_cols, inner_rows = total_cols - 2, total_rows - 2
    step_x, step_y = 1 / total_cols, 1 / total_rows
    pts: list[tuple[float, float]] = []
    for y in range(inner_rows):
        for x in range(inner_cols):
            px = step_x + (x + 0.5) * step_x
            py = step_y + (y + 0.5) * step_y
            pts.append((px, py))
    return pts

_TASK_POINTS = _generate_task_points()  # exactly 20 points

# -------------- Shared util -----------------

def _dist_sq_pct(a: tuple[float, float], b: tuple[float, float]) -> float:
    dx = a[0] - b[0]
    dy = a[1] - b[1]
    return dx * dx + dy * dy

# ---------------- ScreenInfo handling -----------------

def handle_screen_info(record: dict, ctx: Context):
    # There are two possible forms: 1) explicit field 'ScreenInfo' holding object; 2) object serialized in 'ScreenInfo' key when Type == 'ScreenInfo'.
    info_obj = record.get('ScreenInfo')
    if not info_obj and record.get('Type') == 'ScreenInfo':
        info_obj = {k: record.get(k) for k in (
            'LogicalScreenWidth', 'LogicalScreenHeight',
            'PhysicalScreenWidth', 'PhysicalScreenHeight',
            'LogicalPxPerDegree', 'DegreePerLogicalPx', 'DpiScalingFactor') if k in record}
    if not info_obj:
        return
    ctx.screen_info = info_obj
    # compute radius threshold (4°) in percentage space once
    try:
        px_per_deg = float(info_obj['LogicalPxPerDegree'])
        radius_px = px_per_deg * 4.0
        logical_w = float(info_obj['LogicalScreenWidth'])
        threshold_pct = radius_px / logical_w
        ctx.radius_sq_threshold = threshold_pct * threshold_pct
        logging.debug("Radius threshold pct^2 = %.6f", ctx.radius_sq_threshold)
    except (KeyError, ValueError, TypeError):
        pass

# ==================== post-process summary per file =====================

def _log_pointing_summary(ctx: Context):
    summary = ", ".join(
        f"{m}={len(stat.sequences)}" for m, stat in ctx.pointing_stats.items()
    )
    logging.info("Completed – %s", summary)

# ----------- ControllerEvent parsing -------------

def handle_controller_event(rec: dict, ctx: Context):
    ctrl_info = rec.get('CtrlEvt')
    if not ctrl_info:
        return
    controller_name = _normalize_controller_name(ctrl_info.get('Controller'))
    evt = ctrl_info.get('evt')
    if not evt:
        return
    kind = evt.get('Kind') or evt.get('kind')
    ts_iso = evt.get('Timestamp') or rec.get('@t')
    ref_pt = evt.get('RefPoint') or evt.get('refPoint')
    if ref_pt:
        pt_pct = (ref_pt.get('PercentageX'), ref_pt.get('PercentageY'))
    else:
        pt_pct = None

    # Ensure method key exists
    mstats = ctx.pointing_stats.setdefault(controller_name, MethodStats())

    if kind == 'MagnifyBegin':
        if pt_pct is None: return
        # choose nearest task point; no distance filtering here
        tgt, _ = min(((p, _dist_sq_pct(pt_pct, p)) for p in _TASK_POINTS), key=lambda x: x[1])
        ctx.current_seq = PointingSeq(target=list(tgt), start_ts=ts_iso, start_pos=list(pt_pct))
        ctx.current_method = controller_name
    elif kind == 'MagnifyUpdate' and ctx.current_seq:
        if pt_pct is None:
            return
        from datetime import datetime
        dt_ms = round((datetime.fromisoformat(ts_iso.rstrip('Z')) - datetime.fromisoformat(ctx.current_seq.start_ts.rstrip('Z'))).total_seconds() * 1000, 2)
        ctx.current_seq.updates.append((dt_ms, pt_pct[0], pt_pct[1]))
    elif kind == 'GazeStreaming' and ctx.current_seq:
        # choose position: use RefPoint if present else GazePoint
        if pt_pct is None:
            gaze_pt = evt.get('GazePoint') or evt.get('gazePoint')
            if gaze_pt:
                pt_pct = (gaze_pt.get('PercentageX'), gaze_pt.get('PercentageY'))
        if pt_pct is None:
            return
        from datetime import datetime
        dt_ms = round((datetime.fromisoformat(ts_iso.rstrip('Z')) - datetime.fromisoformat(ctx.current_seq.start_ts.rstrip('Z'))).total_seconds() * 1000, 2)
        ctx.current_seq.stream.append((dt_ms, pt_pct[0], pt_pct[1]))
    elif kind == 'MagnifyEnd' and ctx.current_seq:
        if pt_pct is None:
            return
        from datetime import datetime
        dt_ms = round((datetime.fromisoformat(ts_iso.rstrip('Z')) - datetime.fromisoformat(ctx.current_seq.start_ts.rstrip('Z'))).total_seconds() * 1000, 2)
        ctx.current_seq.end = list(pt_pct)
        ctx.current_seq.end_dt = dt_ms
        # Do NOT append yet; wait for PointingTaskEnd (EndEvt) which contains precise Target info.

# ---------------- Controller name normalization -----------------

def _normalize_controller_name(name: str | None) -> str:
    if not name:
        return "Unknown"
    n = name.lower().replace(" ", "")
    if "zoompad" in n:
        return "ZoomPad"
    if "zoomcenter" in n:
        return "ZoomCenter"
    if "zoompursuit" in n:
        return "ZoomPursuit"
    return name.strip()

# ------------- PointingTaskEnd handler (logs from PrecisePointingTaskWindow) ------------

def handle_pointing_task_end(rec: dict, ctx: Context):
    end_evt = rec.get('EndEvt')
    if not end_evt:
        return

    # Normalize controller name from Serilog LogContext
    ctrl_name_raw = rec.get('ExperimentCondition') or rec.get('ControllerName')
    method = _normalize_controller_name(ctrl_name_raw)

    # Default to ctx.current_method if method detection failed
    if method == "Unknown" and ctx.current_method:
        method = ctx.current_method

    # Ensure MethodStats bucket exists using resolved method
    mstats = ctx.pointing_stats.setdefault(method, MethodStats())

    seq = ctx.current_seq
    if seq is None:
        return  # no active sequence to close

    # Override with accurate target / final pos from EndEvt
    target_sp = end_evt.get('Target')
    final_pos = end_evt.get('FinalPos') or end_evt.get('finalPos')
    if target_sp:
        seq.target = _extract_percentage(target_sp)
    if final_pos:
        seq.end = _extract_percentage(final_pos)

    # Accept only if final position within 4° radius
    accept = True
    if seq.end is not None and ctx.screen_info is not None:
        try:
            px_per_deg = float(ctx.screen_info['LogicalPxPerDegree'])
            logical_w = float(ctx.screen_info['LogicalScreenWidth'])
        except (KeyError, ValueError):
            px_per_deg = None
        if px_per_deg:
            dx_pct = seq.end[0] - seq.target[0]
            dy_pct = seq.end[1] - seq.target[1]
            dist_deg = ( (dx_pct * logical_w)**2 + (dy_pct * logical_w)**2 ) ** 0.5 / px_per_deg
            accept = dist_deg <= 4.0
            if not accept:
                logging.debug("Reject %s target=%s end=%s distDeg=%.2f>4", method, seq.target, seq.end, dist_deg)
        else:
            # fallback to pct^2 threshold if px_per_deg unavailable
            if ctx.radius_sq_threshold is not None:
                dist_sq = _dist_sq_pct(tuple(seq.target), tuple(seq.end))
                accept = dist_sq <= ctx.radius_sq_threshold
                if not accept:
                    logging.debug("Reject %s target=%s end=%s distPct=%.4f", method, seq.target, seq.end, dist_sq**0.5)

    if accept:
        # Skip if the immediately previous accepted EndEvt had the same target (consecutive duplicate)
        if mstats.sequences and mstats.sequences[-1].target == seq.target:
            logging.debug("Skip duplicate consecutive EndEvt for %s target=%s", method, seq.target)
        else:
            mstats.sequences.append(seq)

        # Track EndEvt count per method
        ctx.pointing_end_counts[method] = ctx.pointing_end_counts.get(method, 0) + 1

        # If task repeated, keep the most recent 20 sequences (i.e., last completed run)
        if len(mstats.sequences) > 20:
            mstats.sequences = mstats.sequences[-20:]

    # Clear current_seq for next cycle
    ctx.current_seq = None
    ctx.current_method = None

# Register the EndEvt rule

if __name__ == "__main__":
    EVENT_RULES.extend([
        EventRule(lambda r: 'ScreenInfo' in r or r.get('Type') == 'ScreenInfo' or '@ScreenInfo' in r.get('@mt', ''), handle_screen_info),
        EventRule(lambda r: 'CtrlEvt' in r, handle_controller_event),
        EventRule(lambda r: 'EndEvt' in r, handle_pointing_task_end),
    ])
    main()
