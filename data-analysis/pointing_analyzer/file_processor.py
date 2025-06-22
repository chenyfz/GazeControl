import json
import logging
from pathlib import Path
from typing import Callable, Any, NamedTuple

from .data_structures import Context, Output
from . import event_handlers

# --- Predicate-based Event Dispatching ---

class EventRule(NamedTuple):
    predicate: Callable[[dict], bool]
    handler: Callable[[dict, Context], Any]

def _is_scaled_residual_init(event: dict) -> bool:
    """Predicate to check for the ScaledResidualInit summary event."""
    summary_raw = event.get("Summary")
    if isinstance(summary_raw, str):
        # A simple string check is faster than parsing JSON for every event.
        return "ScaledResidualInit" in summary_raw
    elif isinstance(summary_raw, dict):
        return summary_raw.get("Type") == "ScaledResidualInit"
    return False


# Rules are evaluated top-to-bottom; the first matching predicate wins.
EVENT_RULES: list[EventRule] = [
    # ScreenInfo must be handled first to initialize the context.
    EventRule(
        lambda e: 'ScreenInfo' in e or e.get('Type') == 'ScreenInfo' or '@ScreenInfo' in e.get('@mt', ''), 
        event_handlers.handle_screen_info
    ),

    # Accuracy Assessment Events (order matters).
    EventRule(
        lambda e: "Starting per-method accuracy assessment" in e.get("message", "") or \
                  "Starting per-method accuracy assessment" in e.get("@mt", ""),
        event_handlers.handle_accuracy_assessment_begin
    ),
    EventRule(
        lambda e: "Assessment" in e or "@Assessment" in e.get("@mt", ""),
        event_handlers.handle_accuracy_assessment_update
    ),
    EventRule(
        _is_scaled_residual_init,
        event_handlers.handle_scaled_residual_summary_init
    ),

    # Controller events handle sequence creation and population.
    EventRule(lambda e: 'CtrlEvt' in e, event_handlers.handle_controller_event),

    # Pointing Task End event finalizes a sequence.
    EventRule(lambda e: 'EndEvt' in e, event_handlers.handle_pointing_task_end),

    # Task1 (Precise Pointing) start – enables subsequent controller event processing.
    EventRule(
        lambda e: e.get("@mt", "").startswith("Task1 started for method"),
        event_handlers.handle_task1_start
    ),
]

def process_file(file_path: Path) -> Output:
    """
    Processes a single .jsonL log file.

    It reads the file event by event, uses a stateful context to track the user's
    actions, and extracts structured PointingTaskSequence data according to a
    predefined logic.

    Args:
        file_path: The path to the log file.

    Returns:
        An Output object containing the screen info and all extracted pointing sequences.
    
    Raises:
        ValueError: If the log file does not contain a ScreenInfo event, which is
                    essential for any calculations.
    """
    logging.info(f"Processing file: {file_path.name}")
    
    context = Context(file_path=file_path)
    output = Output(file_path=file_path, screen_info=None, sequences=[], accuracy_assessments={})

    with file_path.open('r', encoding='utf-8') as f:
        for line in f:
            try:
                event = json.loads(line)
            except json.JSONDecodeError:
                logging.warning(f"Skipping malformed JSON line in {file_path.name}")
                continue
            
            handler_found = False
            for rule in EVENT_RULES:
                if rule.predicate(event):
                    if rule.handler is event_handlers.handle_screen_info:
                        screen_info = rule.handler(event, context)
                        output.screen_info = screen_info
                        output.accuracy_assessments = context.accuracy_assessments
                    else:
                        # Before processing other events, ensure we have screen info.
                        if not context.screen_info:
                            continue
                        
                        result = rule.handler(event, context)

                        # PointingTaskEnd handler returns the finalized sequence.
                        if rule.handler is event_handlers.handle_pointing_task_end and result:
                            output.sequences.append(result)

                        output.pointing_end_counts = context.pointing_end_counts
                    
                    handler_found = True
                    break
            
    if not output.screen_info:
        raise ValueError(f"File {file_path.name} does not contain a 'ScreenInfo' event and cannot be processed.")
    
    logging.info(f"Finished processing {file_path.name}. Found {len(output.sequences)} pointing sequences.")
    return output 