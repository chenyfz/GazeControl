"""Percentage histograms of pointing error and completion time.

Two-row × multi-column grid:
    • Row 0 – angular error (°)
    • Row 1 – completion time (s)
Columns represent pointing techniques. For ZoomPursuit / ZoomCenter an
additional _1x column visualises the *first-magnification* update; its
duration plot is hidden.

Bars are shown side-by-side per TargetDeg group (1 deg / 3 deg). Values
exceeding a predefined threshold fall into a dedicated overflow bin that
is hatched for emphasis. All frequencies are normalised to **percentages
within each TargetDeg group**, so the x-axis is 0–100 % for every panel.
"""
from __future__ import annotations

import json
import math
from pathlib import Path
from typing import Dict, List

import matplotlib.pyplot as plt
import matplotlib.lines as mlines
import matplotlib.patches as mpatches
import numpy as np
import pandas as pd
import seaborn as sns

###############################################################################
# Configuration
###############################################################################
SCRIPT_DIR = Path(__file__).parent.resolve()
SUMMARY_DIR = SCRIPT_DIR / "output"
SUMMARY_GLOB = SUMMARY_DIR.glob("*.json")

# Binning rules
ERR_BIN, ERR_OVF = 0.1, 2.5      # ≤ 2° in regular bins, overflow ≥ 2°
DUR_BIN, DUR_OVF = 1.0, 20.0     # ≤ 20 s in regular bins, overflow ≥ 20 s

COL_ORDER = [
    "ZoomPad",
    "ZoomPursuit",
    "ZoomCenter",
    "ZoomPursuit_1x",
    "ZoomCenter_1x",
]
PALETTE_SEQ = sns.color_palette()
GROUP_PALETTE = {"1deg": PALETTE_SEQ[0], "3deg": PALETTE_SEQ[1]}

###############################################################################
# Helpers
###############################################################################

def pct_to_px(p: List[float], w_px: float, h_px: float) -> tuple[float, float]:
    """Convert relative ([0,1]) coords to pixel coords."""
    return p[0] * w_px, p[1] * h_px


def angular_distance_deg(p1_pct: List[float], p2_pct: List[float], screen: Dict) -> float | None:
    """Angular distance (deg) between two relative points."""
    w_px, h_px, ppd = (
        screen.get("width_px"),
        screen.get("height_px"),
        screen.get("px_per_degree"),
    )
    if None in (w_px, h_px, ppd):
        return None
    x1, y1 = pct_to_px(p1_pct, w_px, h_px)
    x2, y2 = pct_to_px(p2_pct, w_px, h_px)
    return math.hypot(x1 - x2, y1 - y2) / ppd

###############################################################################
# Data collection
###############################################################################
records: list[dict] = []

for fp in SUMMARY_GLOB:
    data = json.loads(fp.read_text())
    pid = data.get("pid", fp.stem)

    # between-subjects factor: target size (deg)
    tgt_deg = next(
        (
            float(v["TargetDeg"])  # type: ignore[index]
            for v in data.get("accuracy_assessments", {}).values()
            if isinstance(v, dict) and v.get("TargetDeg") is not None
        ),
        None,
    )
    if tgt_deg not in (1.0, 3.0):
        continue
    group = "1deg" if tgt_deg == 1.0 else "3deg"
    screen = data.get("screen_info", {})

    for method in ("ZoomPad", "ZoomPursuit", "ZoomCenter"):
        seqs = (
            data.get("pointing_stats", {}).get(method, {}).get("sequences", [])
        )
        for seq in seqs:
            tgt = [seq.get("target_pos_x"), seq.get("target_pos_y")]
            if None in tgt:
                continue

            # final endpoint
            end = [seq.get("end_pos_x"), seq.get("end_pos_y")]
            dur_ms = seq.get("duration_ms")
            if None not in end and dur_ms is not None:
                err = angular_distance_deg(end, tgt, screen)
                if err is not None:
                    records.append(
                        dict(pid=pid, group=group, col=method,
                             error_deg=err, duration_s=dur_ms / 1000)
                    )

            # first magnification update (for *_1x columns)
            if method in ("ZoomCenter", "ZoomPursuit"):
                updates = seq.get("updates") or []
                if updates:
                    upd_dt, upd_x, upd_y = updates[-1]
                    err_upd = angular_distance_deg([upd_x, upd_y], tgt, screen)
                    if err_upd is not None:
                        records.append(
                            dict(pid=pid, group=group, col=f"{method}_1x",
                                 error_deg=err_upd, duration_s=upd_dt / 1000)
                        )

if not records:
    raise SystemExit("No valid sequences found in output directory.")

df = pd.DataFrame(records)

###############################################################################
# Pre-processing: overflow capping & bin edges
###############################################################################

df["error_cap"] = np.where(df["error_deg"] >= ERR_OVF, ERR_OVF + ERR_BIN / 2, df["error_deg"])
df["duration_cap"] = np.where(df["duration_s"] >= DUR_OVF, DUR_OVF + DUR_BIN / 2, df["duration_s"])

err_edges = np.arange(0, ERR_OVF + ERR_BIN * 1.5, ERR_BIN)
dur_edges = np.arange(0, DUR_OVF + DUR_BIN * 1.5, DUR_BIN)

###############################################################################
# Global X-axis (percentage) upper bound
###############################################################################
row_max_pct: dict[str, float] = {"error": 0.0, "time": 0.0}

for col in COL_ORDER:
    sub = df[df["col"] == col]
    for grp in ("1deg", "3deg"):
        # error row
        vals_e = sub[sub["group"] == grp]["error_cap"].to_numpy()
        if vals_e.size:
            pct, _ = np.histogram(vals_e, bins=err_edges)
            row_max_pct["error"] = max(row_max_pct["error"], pct.max() / vals_e.size * 100)
        # duration row (skip hidden *_1x columns)
        if not col.endswith("_1x"):
            vals_t = sub[sub["group"] == grp]["duration_cap"].to_numpy()
            if vals_t.size:
                pct_t, _ = np.histogram(vals_t, bins=dur_edges)
                row_max_pct["time"] = max(row_max_pct["time"], pct_t.max() / vals_t.size * 100)

row_max = math.ceil(max(row_max_pct.values()) * 1.05 / 5) * 5  # 5 % step

###############################################################################
# Plotting
###############################################################################
sns.set_theme(style="whitegrid", context="paper", font_scale=1)

FIG_W, FIG_H = 7, 4   # 高度可根据需要微调
fig, axes = plt.subplots(
    2,
    len(COL_ORDER),
    figsize=(FIG_W, FIG_H),
    sharey="row",
    dpi=300,
    gridspec_kw={"wspace": 0.05, "hspace": 0.3, "height_ratios": [1, 0.9]},  # 调整行高比例
)
row_titles = ["Angular Error (°)", "Duration (s)"]

for idx, col in enumerate(COL_ORDER):
    sub = df[df["col"] == col]

    # ---------------- Error row ----------------
    ax_err = axes[0, idx]
    sns.histplot(
        data=sub,
        y="error_cap",
        hue="group",
        palette=GROUP_PALETTE,
        bins=err_edges,
        multiple="dodge",
        stat="percent",
        common_norm=False,
        ax=ax_err,
        edgecolor="white",
        shrink=0.8,
        legend=False,
    )
    ax_err.set_title(col)
    ax_err.set_ylabel("" if idx else row_titles[0])
    if idx == 0:
        ax_err.set_xlabel("Percentage (%)")
    else:
        ax_err.set_xlabel("")
    ax_err.set_xlim(0, row_max)
    ax_err.set_xticks(np.arange(0, row_max + 1, 10))
    ax_err.set_ylim(err_edges[0], err_edges[-1])
    ax_err.invert_yaxis()

    # Add mean / median lines
    for grp, color in GROUP_PALETTE.items():
        vals_grp = sub[sub["group"] == grp]["error_cap"].to_numpy()
        if vals_grp.size:
            mu, med = vals_grp.mean(), np.median(vals_grp)
            ax_err.axhline(mu, color=color, ls="--", lw=0.75)
            ax_err.axhline(med, color=color, ls=":", lw=0.75)

    # Style overflow bin
    for bar in ax_err.patches:
        if bar.get_y() >= ERR_OVF:
            bar.set_hatch("////////")
            bar.set_edgecolor("black")

    # ---------------- Duration row ----------------
    ax_dur = axes[1, idx]
    if col.endswith("_1x"):
        ax_dur.axis("off")
    else:
        sns.histplot(
            data=sub,
            y="duration_cap",
            hue="group",
            palette=GROUP_PALETTE,
            bins=dur_edges,
            multiple="dodge",
            stat="percent",
            common_norm=False,
            ax=ax_dur,
            edgecolor="white",
            shrink=0.8,
            legend=False,
        )
        ax_dur.set_ylabel("" if idx else row_titles[1])
        if idx == 0:
            ax_dur.set_xlabel("Percentage (%)")
        else:
            ax_dur.set_xlabel("")
        ax_dur.set_xlim(0, row_max)
        ax_dur.set_xticks(np.arange(0, row_max + 1, 10))
        ax_dur.set_ylim(dur_edges[0], dur_edges[-1])
        ax_dur.invert_yaxis()

        for grp, color in GROUP_PALETTE.items():
            vals_grp = sub[sub["group"] == grp]["duration_cap"].to_numpy()
            if vals_grp.size:
                mu, med = vals_grp.mean(), np.median(vals_grp)
                ax_dur.axhline(mu, color=color, ls="--", lw=1)
                ax_dur.axhline(med, color=color, ls=":", lw=1)

        for bar in ax_dur.patches:
            if bar.get_y() >= DUR_OVF:
                bar.set_hatch("//////")
                bar.set_edgecolor("black")

###############################################################################
# Legend & annotation
###############################################################################
legend_handles = [
    mpatches.Patch(color=GROUP_PALETTE["1deg"], label="1 deg"),
    mpatches.Patch(color=GROUP_PALETTE["3deg"], label="3 deg"),
    mpatches.Patch(facecolor="white", edgecolor="black", hatch="//////", label="Overflow bin (≥2.5° / ≥20 s)"),
    mlines.Line2D([], [], color="black", linestyle="--", label="Mean (μ)"),
    mlines.Line2D([], [], color="black", linestyle=":",  label="Median (Md)"),
]
# Legend
fig.legend(
    handles=legend_handles,
    loc="lower right",
    bbox_to_anchor=(0.99, 0.092),
    frameon=True,
    fontsize="small",
)

# fig.text(
#     0.63,
#     0.4,
#     "ZoomPursuit 1× and ZoomCenter 1× capture\n"
#     "accuracy at the moment of the second zoom.\n"
#     "All durations are manually clipped to < 3 s,\n"
#     "making the time metric non-comparable across\n"
#     "conditions; it is shown for reference only.",
#     ha="left",
#     va="center",
#     fontsize="small",
# )

fig.subplots_adjust(left=0.08, right=0.98, top=0.95, bottom=0.11)

plt.show()