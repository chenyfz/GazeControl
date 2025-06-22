from __future__ import annotations
import logging
from dataclasses import dataclass, field
from pathlib import Path
from typing import Any
from datetime import datetime

SUCCESS_THRESHOLD_DEGREES = 4.0

SampleTuple = tuple[float, float, float] # (dt_ms, x_pct, y_pct)

@dataclass
class ScreenInfo:
    width_px: int
    height_px: int
    width_mm: float
    height_mm: float
    px_per_degree: float | None = None

@dataclass
class PointingTaskSequence:
    start_time: str | None = None
    end_time: str | None = None
    start_pos: tuple[float, float] | None = None
    end_pos: tuple[float, float] | None = None
    target_pos: tuple[float, float] | None = None
    updates: list[SampleTuple] = field(default_factory=list)
    stream: list[SampleTuple] = field(default_factory=list)
    method: str | None = None
    success: bool | None = None
    end_dt: float | None = None

    def is_valid(self) -> bool:
        """A sequence is valid if it has a start, end, target, and method."""
        return all([
            self.start_time is not None,
            self.end_time is not None,
            self.start_pos is not None,
            self.end_pos is not None,
            self.target_pos is not None,
            self.method is not None
        ])

    def to_dict(self) -> dict[str, Any]:
        return {
            "start_time_s": self.start_time,
            "end_time_s": self.end_time,
            "duration_ms": self.end_dt,
            "start_pos_x": self.start_pos[0] if self.start_pos else None,
            "start_pos_y": self.start_pos[1] if self.start_pos else None,
            "end_pos_x": self.end_pos[0] if self.end_pos else None,
            "end_pos_y": self.end_pos[1] if self.end_pos else None,
            "target_pos_x": self.target_pos[0] if self.target_pos else None,
            "target_pos_y": self.target_pos[1] if self.target_pos else None,
            "method": self.method,
            "success": self.success,
            "updates": self.updates,
            "stream": self.stream,
        }

    def check_and_set_success(self, screen_info: ScreenInfo):
        from .utils import calculate_distance_in_degrees

        if not self.is_valid() or not screen_info:
            self.success = False
            return

        if not self.target_pos or not self.end_pos:
            self.success = False
            return

        if not screen_info.px_per_degree:
            logging.warning("Cannot check success, px_per_degree is not available in ScreenInfo.")
            self.success = False
            return
            
        distance = calculate_distance_in_degrees(
            self.end_pos,
            self.target_pos,
            screen_info
        )
        self.success = distance <= SUCCESS_THRESHOLD_DEGREES

@dataclass
class Output:
    file_path: Path
    screen_info: ScreenInfo | None
    sequences: list[PointingTaskSequence] = field(default_factory=list)
    accuracy_assessments: dict = field(default_factory=dict)
    pointing_end_counts: dict[str, int] = field(default_factory=dict)

    def to_dict(self) -> dict[str, Any]:
        return {
            "file_path": str(self.file_path),
            "screen_info": self.screen_info.__dict__ if self.screen_info else None,
            "sequences": [seq.to_dict() for seq in self.sequences],
            "accuracy_assessments": self.accuracy_assessments,
            "pointing_end_counts": self.pointing_end_counts,
        }

@dataclass
class Context:
    file_path: Path
    screen_info: ScreenInfo | None = None
    
    # Global state
    last_gaze_pos: tuple[float, float] | None = None
    
    # State for the current pointing sequence
    current_sequence: PointingTaskSequence | None = None

    # State for accuracy assessment
    accuracy_assessments: dict = field(default_factory=dict)
    current_accuracy_points: list = field(default_factory=list)

    # 记录每种方法触发的 EndEvt 次数
    pointing_end_counts: dict[str, int] = field(default_factory=dict)

    # Flag indicating whether we are currently within the "Task1" precise pointing phase.
    task1_active: bool = False

    def start_sequence(self, method: str, start_time: str, start_pos: tuple[float, float] | None, target_pos: tuple[float, float] | None = None):
        if self.current_sequence:
            logging.warning(f"Starting a new pointing sequence for method '{method}' without a proper end to the previous one. Discarding previous.")

        self.current_sequence = PointingTaskSequence(
            target_pos=target_pos,
            method=method,
            start_time=start_time,
            start_pos=start_pos
        )

    def add_gaze_point(self, pos: tuple[float, float]):
        self.last_gaze_pos = pos
        if self.current_sequence:
            # This is a fallback and should ideally not be the primary source of points
            # The main logic in handle_controller_event now populates the stream directly
            pass

    def end_sequence(self, end_time: str) -> PointingTaskSequence | None:
        if not self.current_sequence:
            return None
            
        # A sequence is only valid if it has gaze data in the stream.
        if not self.current_sequence.stream:
            logging.debug("Discarding sequence for method '%s' because it has no GazeStreaming data.", self.current_sequence.method)
            self.current_sequence = None
            return None

        # 将 ISO 时间戳转换为 datetime 对象；解析失败立即抛错（快速失败）
        try:
            start_dt = datetime.fromisoformat(self.current_sequence.start_time.rstrip('Z'))
            end_dt_obj = datetime.fromisoformat(end_time.rstrip('Z'))
        except (ValueError, TypeError) as e:
            raise ValueError(f"Invalid ISO timestamp when finalizing sequence: start={self.current_sequence.start_time}, end={end_time}") from e

        end_evt_ms = round((end_dt_obj - start_dt).total_seconds() * 1000, 2)

        # 选择与 EndEvt 时间戳最接近的 streaming 采样点；如无法找到则抛错
        if not self.current_sequence.stream:
            raise ValueError("Streaming data unexpectedly empty during end_sequence despite earlier check.")

        chosen_sample = min(
            self.current_sequence.stream,
            key=lambda s: abs(s[0] - end_evt_ms)
        )

        self.current_sequence.end_dt, end_x, end_y = chosen_sample
        self.current_sequence.end_pos = (end_x, end_y)
        self.current_sequence.end_time = end_time

        if self.current_sequence.is_valid():
            if self.screen_info:
                self.current_sequence.check_and_set_success(self.screen_info)
        else:
            logging.warning("Discarding an invalid sequence due to missing data after finalization.")
            self.current_sequence = None
            return None
        
        final_sequence = self.current_sequence
        self.current_sequence = None # Reset for the next sequence
        return final_sequence

    def _reset_target_state(self):
        self.current_sequence = None 