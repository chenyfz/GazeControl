from __future__ import annotations
import logging
from typing import TYPE_CHECKING, Any
import json
from datetime import datetime

if TYPE_CHECKING:
    from .data_structures import Context, PointingTaskSequence, ScreenInfo

def _get_pos_pct_from_event(event_data: dict[str, Any], key: str) -> tuple[float, float] | None:
    """Safely extracts a percentage position tuple (x, y) from an event dictionary."""
    if not isinstance(event_data, dict) or key not in event_data or not isinstance(event_data[key], dict):
        return None
    
    pos_data = event_data[key]
    x = pos_data.get('PercentageX')
    y = pos_data.get('PercentageY')

    if x is None or y is None:
        return None
    
    return float(x), float(y)

def handle_screen_info(event: dict[str, Any], context: Context) -> ScreenInfo:
    """Handles the ScreenInfo event, updating the context."""
    from .data_structures import ScreenInfo
    
    source_dict = None
    if 'data' in event and isinstance(event.get('data'), dict):
        source_dict = event['data']
    elif 'ScreenInfo' in event and isinstance(event.get('ScreenInfo'), dict):
        source_dict = event['ScreenInfo']
    elif event.get('Type') == 'ScreenInfo':
        source_dict = event
    
    if source_dict is None:
        raise ValueError(f"Could not find a valid ScreenInfo data dictionary in the event: {event}")

    # Construct the ScreenInfo object, trying both new and old keys to be robust
    def _to_float(v):
        try:
            return float(v) if v is not None else None
        except (TypeError, ValueError):
            return None

    screen_info = ScreenInfo(
        width_px=int(float(source_dict.get('width_px') or source_dict.get('LogicalScreenWidth'))) if (source_dict.get('width_px') or source_dict.get('LogicalScreenWidth')) is not None else None,
        height_px=int(float(source_dict.get('height_px') or source_dict.get('LogicalScreenHeight'))) if (source_dict.get('height_px') or source_dict.get('LogicalScreenHeight')) is not None else None,
        width_mm=_to_float(source_dict.get('width_mm') or source_dict.get('PhysicalScreenWidth')),
        height_mm=_to_float(source_dict.get('height_mm') or source_dict.get('PhysicalScreenHeight')),
        px_per_degree=_to_float(source_dict.get('px_per_degree') or source_dict.get('LogicalPxPerDegree'))
    )

    if not all([screen_info.width_px, screen_info.height_px, screen_info.width_mm, screen_info.height_mm]):
        raise ValueError(f"ScreenInfo is missing required fields. Final constructed values are None. Source dict: {source_dict}")

    context.screen_info = screen_info
    return screen_info

def handle_controller_event(event: dict[str, Any], context: Context):
    """
    Handles events originating from a controller (wrapped in 'CtrlEvt').
    This is the primary handler for starting and populating pointing sequences.
    """
    # Process controller events only within Task1 phase to avoid mixing with Trial data.
    if not context.task1_active:
        return

    ctrl_evt = event.get('CtrlEvt')
    if not isinstance(ctrl_evt, dict):
        return

    # For consistency with main-backup.py, 'evt' is nested inside 'CtrlEvt'.
    inner_evt = ctrl_evt.get('evt') or ctrl_evt.get('Evt')
    if not isinstance(inner_evt, dict):
        return

    kind = inner_evt.get('Kind') or inner_evt.get('kind')
    if not kind:
        return

    method = _normalize_controller_name(ctrl_evt.get('Controller'))
    ts_iso = inner_evt.get('Timestamp') or event.get('@t')

    if kind == 'MagnifyBegin':
        start_pos = _get_pos_pct_from_event(inner_evt, key='refPoint') or \
                    _get_pos_pct_from_event(inner_evt, key='RefPoint')

        if start_pos is None:
            logging.warning("MagnifyBegin event at %s is missing a valid RefPoint. Cannot start sequence.", ts_iso)
            return

        if not context.current_sequence:
            context.start_sequence(
                method=method,
                start_time=ts_iso,
                start_pos=start_pos
            )

    elif kind == 'MagnifyUpdate' and context.current_sequence:
        pos = _get_pos_pct_from_event(inner_evt, key='refPoint') or \
              _get_pos_pct_from_event(inner_evt, key='RefPoint')

        if pos is None:
            logging.warning("MagnifyUpdate event missing RefPoint at %s", ts_iso)
            return

        try:
            start_dt = datetime.fromisoformat(context.current_sequence.start_time.rstrip('Z'))
            current_dt = datetime.fromisoformat(ts_iso.rstrip('Z'))
            dt_ms = round((current_dt - start_dt).total_seconds() * 1000, 2)
        except (ValueError, TypeError) as e:
            logging.warning("Could not parse timestamps to calculate delta: %s. Start: %s, Current: %s", e, context.current_sequence.start_time, ts_iso)
            return

        context.current_sequence.updates.append((dt_ms, pos[0], pos[1]))

    elif kind == 'GazeStreaming' and context.current_sequence:
        pos = _get_pos_pct_from_event(inner_evt, key='refPoint') or \
              _get_pos_pct_from_event(inner_evt, key='RefPoint') or \
              _get_pos_pct_from_event(inner_evt, key='gazePoint') or \
              _get_pos_pct_from_event(inner_evt, key='GazePoint')

        if pos is None:
            return

        try:
            start_dt = datetime.fromisoformat(context.current_sequence.start_time.rstrip('Z'))
            current_dt = datetime.fromisoformat(ts_iso.rstrip('Z'))
            dt_ms = round((current_dt - start_dt).total_seconds() * 1000, 2)
        except (ValueError, TypeError) as e:
            logging.warning("Could not parse timestamps to calculate delta: %s. Start: %s, Current: %s", e, context.current_sequence.start_time, ts_iso)
            return

        context.current_sequence.stream.append((dt_ms, pos[0], pos[1]))

def handle_gaze_streaming(event: dict[str, Any], context: Context):
    """Handles top-level GazeStreaming events to track last known gaze position."""
    # This might be useful for other purposes, but for pointing tasks,
    # the gaze points within CtrlEvt are what matter.
    pos = _get_pos_pct_from_event(event, key='data')
    if pos:
        context.last_gaze_pos = pos

def handle_pointing_task_start(event: dict[str, Any], context: Context):
    """
    This event signals the presentation of a target, but the actual pointing
    sequence timing starts with MagnifyBegin. We can ignore this for sequence creation.
    """
    pass

def handle_magnify_end(event: dict[str, Any], context: Context):
    """
    Handles MagnifyEnd. In the current logic, this event does not trigger any state
    changes in the sequence processing. It's preserved as a hook for potential future logic.
    """
    pass

def handle_pointing_task_end(event: dict[str, Any], context: Context) -> PointingTaskSequence | None:
    """
    Handles the end of a pointing task, which is signified by the presence of
    an 'EndEvt' key in the log record. This handler finalizes the current 
    pointing sequence by setting its target and checking for success.
    """
    timestamp = event.get("@t")
    end_evt_data = event.get("EndEvt")
    
    if timestamp is None or not isinstance(end_evt_data, dict):
        logging.warning(f"Skipping PointingTaskEnd because 'EndEvt' data is missing or invalid: {event}")
        return None

    # There must be an active sequence started by a controller event
    if not context.current_sequence:
        # This is normal if an EndEvt appears without a preceding MagnifyBegin
        return None
        
    # Set the definitive target position from the End event's 'Target' field
    target_pos = _get_pos_pct_from_event(end_evt_data, key='Target')
    if not target_pos:
        logging.warning("PointingTaskEnd's 'EndEvt' is missing a 'Target'. Discarding sequence.")
        context.current_sequence = None
        return None
        
    context.current_sequence.target_pos = target_pos
    
    method_name_for_count = context.current_sequence.method or "Unknown"
    context.pointing_end_counts[method_name_for_count] = context.pointing_end_counts.get(method_name_for_count, 0) + 1

    return context.end_sequence(end_time=timestamp)

# --- Accuracy Assessment Handlers (from main-backup.py) ---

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

def _extract_percentage(sp: dict) -> list[float | None]:
    """Convert ScreenPoint-like dict -> [x_pct, y_pct]."""
    if not isinstance(sp, dict):
        raise ValueError(f"Input must be a ScreenPoint-like dictionary, but got: {sp!r}")
    x = sp.get("PercentageX")
    y = sp.get("PercentageY")
    if x is None or y is None:
        raise ValueError(f"ScreenPoint is missing percentage coordinates: {sp}")
    return [x, y]


def _simplify_accuracy_point(raw_pt: dict) -> dict:
    """Convert verbose assessment record to compact format."""
    tgt = _extract_percentage(raw_pt.get("Target", {}))
    samp_raw = raw_pt.get("Samples", [])
    samples = []
    for s in samp_raw:
        unfiltered = s.get("Unfiltered") or {}
        samples.append(_extract_percentage(unfiltered))
    return {"Target": tgt, "Samples": samples}


def _parse_scaled_residual_summary_str(s: str) -> dict | None:
    if "ScaledResidualInit" not in s:
        return None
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
    out: dict[str, Any] = {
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
    if isinstance(summary_raw, dict):
        return summary_raw
    if isinstance(summary_raw, str):
        try:
            return json.loads(summary_raw)
        except json.JSONDecodeError:
            return _parse_scaled_residual_summary_str(summary_raw)
    return None

def handle_accuracy_assessment_begin(event: dict, ctx: Context) -> None:
    # Accuracy assessment begins – Task1 phase is ending. Reset related state.
    ctx.current_accuracy_points.clear()
    ctx.task1_active = False
    ctx._reset_target_state()

def handle_accuracy_assessment_update(event: dict, ctx: Context) -> None:
    pts = event.get("Assessment", {}).get("Points", [])
    ctx.current_accuracy_points[:] = [_simplify_accuracy_point(p) for p in pts]

def handle_scaled_residual_summary_init(event: dict, ctx: Context) -> None:
    summary_obj = _parse_summary_field(event.get("Summary"))
    if not summary_obj:
        logging.debug("Skip scaled residual event – malformed Summary field: %s", event.get("Summary"))
        return

    controller_name_raw = summary_obj.get("Controller")
    if not controller_name_raw:
        logging.warning("Scaled residual summary missing controller name.")
        return

    controller_name = _normalize_controller_name(controller_name_raw)
    assessment = ctx.accuracy_assessments.setdefault(controller_name, {})
    
    assessment["PreMeanErrDeg"] = summary_obj.get("PreMeanErrDeg")
    assessment["TargetDeg"] = summary_obj.get("TargetDeg")
    assessment["ScaleFactor"] = summary_obj.get("ScaleFactor")
    assessment["Points"] = ctx.current_accuracy_points.copy()

# --- Task1 (Precise Pointing) Start Handler ---

def handle_task1_start(event: dict[str, Any], ctx: Context) -> None:
    """Marks the beginning of the Precise Pointing Task (Task1).

    When this event is detected, previous sequences (e.g., from Trial) are discarded
    and the context is set to accept controller events for Task1 only.
    """
    ctx.task1_active = True
    ctx._reset_target_state() 