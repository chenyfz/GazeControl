"""
Interactively visualizes pointing task trajectories from summary JSON files.

Usage: `python screen_scatter.py [path_to_summary.json ...]`

If no paths are provided, it searches for JSON files in `output/*.json`.
"""

from __future__ import annotations

import json
from pathlib import Path
from typing import Dict, List

import matplotlib.pyplot as plt
import seaborn as sns

SCRIPT_DIR = Path(__file__).parent.resolve()
# Default search pattern: output/*.json in the script's directory.
DEFAULT_PATTERN = SCRIPT_DIR / "output" / "*.json"

# Colors for different pointing methods
METHOD_COLORS = {
    "ZoomCenter": "blue",
    "ZoomPad": "red",
    "ZoomPursuit": "green",
    "Unknown": "gray",
}

def pct_to_px(pos_pct: List[float | None], w: float, h: float) -> tuple[float, float] | None:
    if pos_pct[0] is None or pos_pct[1] is None:
        return None
    return pos_pct[0] * w, pos_pct[1] * h


def load_summary(fp: Path) -> Dict:
    with fp.open("r", encoding="utf-8") as f:
        return json.load(f)

def build_figure(summary_paths: List[Path]):
    sns.set_theme(style="whitegrid")
    fig, ax = plt.subplots(figsize=(12, 8), dpi=150)

    # Collect all start points and unique targets
    global_start_x: List[float] = []
    global_start_y: List[float] = []
    global_targets: set[tuple[float, float]] = set()

    # Use dict to deduplicate by center coordinate
    target_rings: dict[tuple[float, float], float] = {}

    for spath in summary_paths:
        data = load_summary(spath)

        screen_info = data.get("screen_info", {})
        screen_w = screen_info.get("width_px") or screen_info.get("LogicalScreenWidth")
        screen_h = screen_info.get("height_px") or screen_info.get("LogicalScreenHeight")
        if not (screen_w and screen_h):
            print(f"[WARN] {spath.name}: missing screen dimensions, skip.")
            continue

        # Determine px-per-degree for this summary (skip rings if unavailable)
        px_per_deg = screen_info.get("px_per_degree") or screen_info.get("LogicalPxPerDegree")
        try:
            px_per_deg = float(px_per_deg) if px_per_deg is not None else None
        except (TypeError, ValueError):
            px_per_deg = None

        stats = data.get("pointing_stats", {})

        for method, stat in stats.items():
            seqs = stat.get("sequences", [])
            color = METHOD_COLORS.get(method, METHOD_COLORS["Unknown"])

            for seq in seqs:
                # Extract positions
                start_pct = [seq.get("start_pos_x"), seq.get("start_pos_y")]
                end_pct = [seq.get("end_pos_x"), seq.get("end_pos_y")]
                target_pct = [seq.get("target_pos_x"), seq.get("target_pos_y")]

                if None in start_pct or None in end_pct or None in target_pct:
                    continue

                # 计算屏幕宽/高对应的视觉角
                if not px_per_deg:
                    continue  # 缺少关键转换参数

                w_deg = screen_w / px_per_deg
                h_deg = screen_h / px_per_deg

                def pct_to_deg(pct):
                    return pct[0] * w_deg, pct[1] * h_deg

                start = pct_to_deg(start_pct)
                end = pct_to_deg(end_pct)
                target = pct_to_deg(target_pct)

                # Determine if we need to split the trajectory at an update point
                updates = seq.get("updates") or []
                draw_split = method in ("ZoomCenter", "ZoomPursuit") and len(updates) > 0

                if draw_split:
                    # Use the last update sample as the split point
                    _, upd_x_pct, upd_y_pct = updates[-1]
                    update_px = pct_to_deg([upd_x_pct, upd_y_pct])

                    # Segment 1: start -> update
                    ax.plot([start[0], update_px[0]], [start[1], update_px[1]], color="lightgray", linewidth=1, alpha=0.3)

                    # Segment 2: update -> end
                    ax.plot([update_px[0], end[0]], [update_px[1], end[1]], color="lightgray", linewidth=1, alpha=0.3)

                    # Mark update point with a subtle red dot
                    ax.plot([update_px[0]], [update_px[1]], marker="o", markersize=2, color="red", alpha=0.4)
                else:
                    # Trajectory line (default behaviour)
                    ax.plot([start[0], end[0]], [start[1], end[1]], color="lightgray", linewidth=1, alpha=0.3)

                global_start_x.append(start[0])
                global_start_y.append(start[1])

                # End point marker
                success = seq.get("success")
                marker_symbol = "o" if success else "x"
                ax.plot([end[0]], [end[1]], marker=marker_symbol, markersize=3, color=color, alpha=0.3)

                global_targets.add(target)
                if px_per_deg:
                    target_rings.setdefault((target[0], target[1]), 1.0)  # 半径单位直接用度

    # Plot all start points, toggleable via legend.
    if global_start_x:
        ax.scatter(global_start_x, global_start_y, s=2, color="lightgray", alpha=0.3)

    # Plot unique target locations as crosses.
    if global_targets:
        txs, tys = zip(*global_targets)
        ax.scatter(txs, tys, marker="x", s=5, color="black")

    # Add concentric rings (0.5°-2°) around each target, subtle gray lines
    if target_rings:
        for (cx, cy), _ in target_rings.items():
            for deg in (0.5, 1.0, 1.5, 2.0):
                r = deg
                circle = plt.Circle((cx, cy), r, color="gray", fill=False, linewidth=1, alpha=0.15)
                ax.add_artist(circle)

    ax.set_xlabel("Horizontal visual angle (deg)")
    ax.set_ylabel("Vertical visual angle (deg)")
    ax.set_title("Pointing Task Trajectories (visual angle)")

    # 设定坐标范围 0 到整屏视觉角
    if 'w_deg' in locals() and 'h_deg' in locals():
        ax.set_xlim(0, w_deg)
        ax.set_ylim(h_deg, 0)

    sns.despine()

    return fig


def main():
    # 简化：始终扫描默认 output 目录
    summary_files = list(DEFAULT_PATTERN.parent.glob(DEFAULT_PATTERN.name))
    if not summary_files:
        print(f"No summary files found under {DEFAULT_PATTERN.parent}")
        return

    fig = build_figure(summary_files)
    plt.show()


if __name__ == "__main__":
    main() 