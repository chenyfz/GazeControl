"""
Interactively visualizes pointing task trajectories from summary JSON files.

Usage: `python screen_scatter.py [path_to_summary.json ...]`

If no paths are provided, it searches for JSON files in `output/*.json`.
"""

from __future__ import annotations

import json
import sys
from pathlib import Path
from typing import Dict, List

import plotly.graph_objects as go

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

def build_figure(summary_paths: List[Path]) -> go.Figure:
    fig = go.Figure()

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

                start = pct_to_px(start_pct, screen_w, screen_h)
                end = pct_to_px(end_pct, screen_w, screen_h)
                target = pct_to_px(target_pct, screen_w, screen_h)

                # Determine if we need to split the trajectory at an update point
                updates = seq.get("updates") or []
                draw_split = method in ("ZoomCenter", "ZoomPursuit") and len(updates) > 0

                if draw_split:
                    # Use the last update sample as the split point
                    _, upd_x_pct, upd_y_pct = updates[-1]
                    update_px = pct_to_px([upd_x_pct, upd_y_pct], screen_w, screen_h)

                    # Segment 1: start -> update
                    fig.add_trace(
                        go.Scatter(
                            x=[start[0], update_px[0]],
                            y=[start[1], update_px[1]],
                            mode="lines+markers",
                            line=dict(color="lightgray", width=1),
                            marker=dict(size=2, color="lightgray"),
                            opacity=0.3,
                            showlegend=False,
                            legendgroup=f"{spath.stem}_{method}",
                            hoverinfo="skip",
                        )
                    )

                    # Segment 2: update -> end
                    fig.add_trace(
                        go.Scatter(
                            x=[update_px[0], end[0]],
                            y=[update_px[1], end[1]],
                            mode="lines+markers",
                            line=dict(color="lightgray", width=1),
                            marker=dict(size=2, color="lightgray"),
                            opacity=0.3,
                            showlegend=False,
                            legendgroup=f"{spath.stem}_{method}",
                            hoverinfo="skip",
                        )
                    )

                    # Mark update point with a subtle red dot
                    upd_name = "Update Point"
                    already_upd = any(t.name == upd_name for t in fig.data)
                    fig.add_trace(
                        go.Scatter(
                            x=[update_px[0]],
                            y=[update_px[1]],
                            mode="markers",
                            marker=dict(size=2, color="red"),
                            opacity=0.4,
                            name=upd_name if not already_upd else upd_name + " hidden",
                            showlegend=not already_upd,
                            legendgroup="updatepoints",
                            hovertemplate="Update: (%{x:.0f}, %{y:.0f})<extra></extra>",
                        )
                    )
                else:
                    # Trajectory line (default behaviour)
                    fig.add_trace(
                        go.Scatter(
                            x=[start[0], end[0]],
                            y=[start[1], end[1]],
                            mode="lines+markers",
                            line=dict(color="lightgray", width=1),
                            marker=dict(size=2, color="lightgray"),
                            opacity=0.3,
                            showlegend=False,
                            legendgroup=f"{spath.stem}_{method}",
                            hoverinfo="skip",
                        )
                    )

                global_start_x.append(start[0])
                global_start_y.append(start[1])

                # End point marker
                success = seq.get("success")
                marker_symbol = "circle" if success else "x"
                end_name = f"{method} ({'Success' if success else 'Failure'})"
                already = any(t.name == end_name for t in fig.data)
                fig.add_trace(
                    go.Scatter(
                        x=[end[0]],
                        y=[end[1]],
                        mode="markers",
                        marker=dict(size=3, symbol=marker_symbol, color=color, line=dict(color="black", width=0.8)),
                        opacity=0.3,
                        name=end_name if not already else end_name + " hidden",
                        showlegend=not already,
                        legendgroup=end_name,
                        hovertemplate=f"End: (%{{x:.0f}}, %{{y:.0f}})<br>success={success} <extra>{method}</extra>",
                    )
                )

                global_targets.add(target)
                if px_per_deg:
                    target_rings.setdefault((target[0], target[1]), px_per_deg)

    # Plot all start points, toggleable via legend.
    if global_start_x:
        fig.add_trace(
            go.Scatter(
                x=global_start_x,
                y=global_start_y,
                mode="markers",
                marker=dict(size=2, color="lightgray"),
                name="Start Points",
                opacity=0.3,
                legendgroup="startpoints",
                hoverinfo="skip",
            )
        )

    # Plot unique target locations as crosses.
    if global_targets:
        txs, tys = zip(*global_targets)
        fig.add_trace(
            go.Scatter(
                x=list(txs),
                y=list(tys),
                mode="markers",
                marker=dict(size=5, symbol="cross", color="black"),
                name="Targets (+)",
                legendgroup="targets",
                showlegend=False,
                hovertemplate="Target: (%{x:.0f}, %{y:.0f})",
            )
        )

    # Add concentric rings (0.5°-2°) around each target, subtle gray lines
    if target_rings:
        for (cx, cy), pxd in target_rings.items():
            for deg in (0.5, 1.0, 1.5, 2.0):
                r = pxd * deg
                fig.add_shape(
                    type="circle",
                    xref="x", yref="y",
                    x0=cx - r, x1=cx + r,
                    y0=cy - r, y1=cy + r,
                    line=dict(color="rgba(128,128,128,0.15)", width=1),
                    layer="below",
                )

    fig.update_yaxes(autorange="reversed", title_text="Screen Y (pixels)")
    fig.update_xaxes(title_text="Screen X (pixels)")
    fig.update_layout(title="Pointing Task Trajectories (Interactive)", legend_title_text="Legend")
    fig.update_layout(template="plotly_white", hovermode="closest")

    return fig


def main():
    # Use paths from CLI arguments if provided, otherwise search the default pattern.
    paths_from_cli = [Path(p) for p in sys.argv[1:]]
    if paths_from_cli:
        summary_files = paths_from_cli
    else:
        summary_files = list(DEFAULT_PATTERN.parent.glob(DEFAULT_PATTERN.name))
        if not summary_files:
            print(f"No summary files found under {DEFAULT_PATTERN.parent}")
            sys.exit(1)

    fig = build_figure(summary_files)
    fig.show()


if __name__ == "__main__":
    main() 