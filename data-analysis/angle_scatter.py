"""Interactive scatter plot of start-angle error vs. end-angle error.

Scans for `output/*.json` files and plots the angular deviation of start/end
points from the target. Hover to inspect sequence metadata.

X-axis: Angular deviation (degrees) between Start Position and Target
Y-axis: Angular deviation (degrees) between End Position and Target
Color:  Input method (ZoomCenter, ZoomPad, etc.)
"""
from __future__ import annotations

import json
import sys
from pathlib import Path
from typing import Dict, List

import plotly.express as px
import pandas as pd
import numpy as np
import plotly.graph_objects as go

SCRIPT_DIR = Path(__file__).parent.resolve()
DEFAULT_PATTERN = SCRIPT_DIR / "output" / "*.json"

METHOD_COLORS = {
    "ZoomCenter": "blue",
    "ZoomPad": "red",
    "ZoomPursuit": "green",
    "Unknown": "gray",
}


def load_summary(fp: Path) -> Dict:
    with fp.open("r", encoding="utf-8") as f:
        return json.load(f)


def calc_px_per_deg(screen_info: Dict) -> float | None:
    cand_keys = [
        "px_per_degree",
        "LogicalPxPerDegree",
    ]
    for k in cand_keys:
        v = screen_info.get(k)
        if v is not None:
            try:
                return float(v)
            except ValueError:
                continue
    return None


def calc_screen_dims(screen_info: Dict):
    w = screen_info.get("width_px") or screen_info.get("LogicalScreenWidth")
    h = screen_info.get("height_px") or screen_info.get("LogicalScreenHeight")
    if w is None or h is None:
        return None, None
    return float(w), float(h)


def pct_to_deg(p1: List[float], p2: List[float], screen_w: float, screen_h: float, px_per_deg: float) -> float:
    dx_px = (p1[0] - p2[0]) * screen_w
    dy_px = (p1[1] - p2[1]) * screen_h
    dist_px = (dx_px ** 2 + dy_px ** 2) ** 0.5
    return dist_px / px_per_deg


def gather_rows(summary_files: List[Path]):
    records: List[Dict] = []
    for fp in summary_files:
        data = load_summary(fp)
        screen_info = data.get("screen_info", {})
        px_per_deg = calc_px_per_deg(screen_info)
        w_px, h_px = calc_screen_dims(screen_info)
        if px_per_deg is None or w_px is None or h_px is None:
            print(f"[WARN] skip {fp.name}: missing screen metrics")
            continue
        pid = data.get("pid") or fp.stem
        stats = data.get("pointing_stats", {})
        for method, stat in stats.items():
            for seq in stat.get("sequences", []):
                start = [seq.get("start_pos_x"), seq.get("start_pos_y")]
                end = [seq.get("end_pos_x"), seq.get("end_pos_y")]
                target = [seq.get("target_pos_x"), seq.get("target_pos_y")]
                if None in start or None in end or None in target:
                    continue
                start_err = pct_to_deg(start, target, w_px, h_px, px_per_deg)
                end_err = pct_to_deg(end, target, w_px, h_px, px_per_deg)
                records.append({
                    "pid": pid,
                    "method": method,
                    "start_deg": start_err,
                    "end_deg": end_err,
                    "success": seq.get("success"),
                })
    return records


def main():
    paths_cli = [Path(p) for p in sys.argv[1:]]
    if paths_cli:
        summary_files = paths_cli
    else:
        summary_files = list(DEFAULT_PATTERN.parent.glob(DEFAULT_PATTERN.name))
        if not summary_files:
            print("No summary *.json found.")
            sys.exit(1)

    rows = gather_rows(summary_files)
    if not rows:
        print("No valid sequences to plot.")
        sys.exit(0)

    df = pd.DataFrame(rows)

    before_cnt = len(df)
    df = df[(df["start_deg"] <= 10) & (df["end_deg"] <= 4)]
    after_cnt = len(df)
    if before_cnt != after_cnt:
        print(f"Filtered rows: {before_cnt - after_cnt} out of {before_cnt} (start>10° or end>4°)")

    def base_scatter(data: pd.DataFrame, weak: bool = False) -> go.Figure:
        fig_base = px.scatter(
            data,
            x="start_deg",
            y="end_deg",
            color="method",
            color_discrete_map=METHOD_COLORS,
            hover_data=["pid", "method", "start_deg", "end_deg", "success"],
            opacity=0.2 if weak else 0.4,
        )
        fig_base.update_traces(marker=dict(size=3 if weak else 4))
        fig_base.update_layout(
            xaxis_title="Start Error (deg)",
            yaxis_title="End Error (deg)",
            template="plotly_white",
        )
        return fig_base

    max_val = max(df["start_deg"].max(), df["end_deg"].max())

    def add_reference_lines(fig_obj: go.Figure):
        fig_obj.add_shape(type="line", x0=0, y0=0, x1=max_val, y1=max_val,
                          line=dict(dash="dash", color="rgba(128,128,128,0.3)"))
        x_line = np.linspace(0, max_val, 100)
        fig_obj.add_trace(go.Scatter(x=x_line, y=0.25 * x_line, mode="lines",
                                      line=dict(color="rgba(0,0,0,0.3)", dash="dot"),
                                      name="y = 0.25x"))
        fig_obj.add_trace(go.Scatter(x=x_line, y=0.5 * x_line, mode="lines",
                                      line=dict(color="rgba(0,0,0,0.3)", dash="dash"),
                                      name="y = 0.5x"))

    fig_scatter = base_scatter(df, weak=False)
    fig_scatter.update_layout(title="Angular Error: Start vs End (Scatter Only)")
    add_reference_lines(fig_scatter)

    fig_reg = base_scatter(df, weak=True)
    fig_reg.update_layout(title="Angular Error: Start vs End with Regression")
    add_reference_lines(fig_reg)

    # Add linear regression lines
    for method, group in df.groupby("method"):
        if len(group) < 2:
            continue
        x = group["start_deg"].values
        y = group["end_deg"].values
        slope, intercept = np.polyfit(x, y, 1)
        print(f"{method}: y = {slope:.3f} * x + {intercept:.3f}  (n={len(group)})")
        x_line = np.linspace(0, x.max(), 100)
        y_line = slope * x_line + intercept
        fig_reg.add_trace(go.Scatter(x=x_line, y=y_line, mode="lines",
                                     line=dict(color=METHOD_COLORS.get(method, "black"), dash="solid"),
                                     name=f"{method} fit"))

    fig_scatter.show()
    fig_reg.show()


if __name__ == "__main__":
    main() 