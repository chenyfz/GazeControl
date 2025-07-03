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

import seaborn as sns
import matplotlib.pyplot as plt
import pandas as pd
import numpy as np

SCRIPT_DIR = Path(__file__).parent.resolve()
DEFAULT_PATTERN = SCRIPT_DIR / "output" / "*.json"

METHOD_COLORS = {
    "ZoomCenter": "blue",
    "ZoomPad": "red",
    "ZoomPursuit": "green",
    "Unknown": "gray",
}
POINT_SIZE = 5 

plt.rcParams.update({
    "font.size": 6,         # 基础字体
    "axes.titlesize": 6,
    "axes.labelsize": 6,
    "legend.fontsize": 5,
    "xtick.labelsize": 5,
    "ytick.labelsize": 5,
})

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
    # --------- 简化：默认启用 Cook 过滤，扫描默认目录 ---------
    use_cook = True

    summary_files = list(DEFAULT_PATTERN.parent.glob(DEFAULT_PATTERN.name))
    if not summary_files:
        print("No summary *.json found.")
        sys.exit(1)

    rows = gather_rows(summary_files)
    if not rows:
        print("No valid sequences to plot.")
        sys.exit(0)

    df = pd.DataFrame(rows)
    df["cook_outlier"] = False

    # --- Filter out sequences marked as unsuccessful -----------------------
    before_success_cnt = len(df)
    # 只过滤明确标记为 False 的记录，None 视为未知保留
    df = df[df["success"] != False]
    removed_success_cnt = before_success_cnt - len(df)
    if removed_success_cnt > 0:
        print(f"Removed {removed_success_cnt} sequences with success == False (out of {before_success_cnt}).")

    before_cnt = len(df)
    # df = df[(df["start_deg"] <= 10) & (df["end_deg"] <= 4)]
    after_cnt = len(df)
    if before_cnt != after_cnt:
        print(f"Filtered rows: {before_cnt - after_cnt} out of {before_cnt} (start>10° or end>4°)")

    sns.set_theme(style="whitegrid")

    max_val = max(df["start_deg"].max(), df["end_deg"].max())

    # ---------- 基础散点图 -----------------------------
    fig_scatter, ax_scatter = plt.subplots(figsize=(8, 6), dpi=150)
    sns.scatterplot(data=df, x="start_deg", y="end_deg", hue="method",
                    palette=METHOD_COLORS, alpha=0.4, s=POINT_SIZE, ax=ax_scatter)

    # 参考线
    ax_scatter.plot([0, 6], [0, 6], linestyle="--", color="gray", alpha=0.3)
    x_line = np.linspace(0, 6, 100)
    ax_scatter.plot(x_line, 0.25 * x_line, linestyle=":", color="black", alpha=0.3, label="y = 0.25x")
    ax_scatter.plot(x_line, 0.5 * x_line, linestyle="-.", color="black", alpha=0.3, label="y = 0.5x")

    ax_scatter.set_xlim(0, 6)
    ax_scatter.set_ylim(0, 4)
    ax_scatter.set_xlabel("Start Error (deg)")
    ax_scatter.set_ylabel("End Error (deg)")
    ax_scatter.set_title("Angular Error: Start vs End (Scatter Only)")
    ax_scatter.legend(loc="upper right")

    # ---------- 散点 + 回归 -----------------------------
    fig_reg, ax_reg = plt.subplots(figsize=(8, 6), dpi=150)
    sns.scatterplot(data=df, x="start_deg", y="end_deg", hue="method",
                    palette=METHOD_COLORS, alpha=0.2, s=POINT_SIZE, ax=ax_reg, legend=False)

    ax_reg.plot([0, 6], [0, 6], linestyle="--", color="gray", alpha=0.3)
    ax_reg.plot(x_line, 0.25 * x_line, linestyle=":", color="black", alpha=0.3)
    ax_reg.plot(x_line, 0.5 * x_line, linestyle="-.", color="black", alpha=0.3)

    total_outliers_removed = 0  # 记录全部剔除的高 Cook 距离点数量
    reg_params = {}

    # Add linear regression lines
    for method, group in df.groupby("method"):
        x_all = group["start_deg"].values
        y_all = group["end_deg"].values
        n = len(x_all)

        # 当不开启 Cook 过滤或样本太少时，直接拟合
        if (not use_cook) or n < 3:
            slope, intercept = np.polyfit(x_all, y_all, 1)
            print(f"{method}: y = {slope:.3f} * x + {intercept:.3f}  (n={n}, Cook OFF)")
            x_line = np.linspace(0, x_all.max() if n else 0, 100)
            y_line = slope * x_line + intercept
            x_line_local = np.linspace(0, 6, 100)
            y_line_local = slope * x_line_local + intercept
            ax_reg.plot(x_line_local, y_line_local, color=METHOD_COLORS.get(method, "black"),
                         label=f"{method} fit")
            mask_inlier = np.ones_like(x_all, dtype=bool)
            reg_params[method] = (slope, intercept)
            continue

        # ----------------- 执行 Cook 距离过滤 ----------------
        slope_init, intercept_init = np.polyfit(x_all, y_all, 1)
        y_pred = slope_init * x_all + intercept_init
        residuals = y_all - y_pred

        p = 2  # 参数数量（截距 + 斜率）
        mse_den = n - p
        if mse_den <= 0:
            mask_inlier = np.full_like(residuals, True, dtype=bool)
        else:
            mse = np.sum(residuals ** 2) / mse_den
            x_mean = x_all.mean()
            sxx = np.sum((x_all - x_mean) ** 2)
            if sxx == 0:
                h_i = np.full_like(x_all, 1.0 / n)
            else:
                h_i = (1 / n) + ((x_all - x_mean) ** 2) / sxx
            cook_d = (residuals ** 2) / (p * mse) * (h_i / (1 - h_i) ** 2)
            threshold = 4 / n  # 常用经验阈值
            mask_inlier = cook_d <= threshold

        outliers_cnt = (~mask_inlier).sum()
        total_outliers_removed += int(outliers_cnt)

        x = x_all[mask_inlier]
        y = y_all[mask_inlier]
        if len(x) < 2:
            x, y = x_all, y_all
            outliers_cnt = 0

        slope, intercept = np.polyfit(x, y, 1)
        print(f"{method}: y = {slope:.3f} * x + {intercept:.3f}  (n={len(x)}, removed Cook outliers={outliers_cnt})")

        x_line_local = np.linspace(0, 6, 100)
        y_line_local = slope * x_line_local + intercept
        ax_reg.plot(x_line_local, y_line_local, color=METHOD_COLORS.get(method, "black"),
                     label=f"{method} fit")
        reg_params[method] = (slope, intercept)
        # 将异常点在 df 中标记为 True
        df.loc[group.index[~mask_inlier], "cook_outlier"] = True

    if use_cook and total_outliers_removed > 0:
        print(f"Total Cook-outlier points removed in regression: {total_outliers_removed}.")

    ax_reg.set_xlim(0, 6)
    ax_reg.set_ylim(0, 4)
    ax_reg.set_xlabel("Start Error (deg)")
    ax_reg.set_ylabel("End Error (deg)")
    ax_reg.set_title("Angular Error: Start vs End with Regression")
    ax_reg.legend(loc="upper right")

    # -------------- 关闭旧图，准备综合大图 ----------------
    plt.close(fig_scatter)
    plt.close(fig_reg)

    # -------------- 创建 1x3 综合大图（双栏宽度） ----------
    fig_big, axes_big = plt.subplots(1, 3, figsize=(10, 3), dpi=300)
    method_order = ["ZoomCenter", "ZoomPad", "ZoomPursuit"]

    # 个别方法独立子图
    for idx, method in enumerate(method_order):
        ax_sub = axes_big[idx]
        sub_df = df[df["method"] == method]
        # 分离 Cook 异常点
        outliers = sub_df[sub_df["cook_outlier"]]
        inliers = sub_df[~sub_df["cook_outlier"]]

        # 先绘制异常点（更透明）
        if not outliers.empty:
            sns.scatterplot(data=outliers, x="start_deg", y="end_deg", color=METHOD_COLORS[method], alpha=0.1,
                            s=POINT_SIZE, ax=ax_sub, legend=False)

        # 再绘制正常点
        sns.scatterplot(data=inliers, x="start_deg", y="end_deg", color=METHOD_COLORS[method], alpha=0.6,
                        s=POINT_SIZE, ax=ax_sub, legend=False)

        slope_i, intercept_i = reg_params.get(method, (None, None))
        if slope_i is not None:
            x_local = np.linspace(0, 6, 100)
            ax_sub.plot(x_local, slope_i * x_local + intercept_i, color=METHOD_COLORS[method], label=f"{method} fit")

        # 参考线
        ax_sub.plot([0, 6], [0, 6], linestyle="--", color="gray", alpha=0.3)
        x_ref = np.linspace(0, 6, 100)
        ax_sub.plot(x_ref, 0.25 * x_ref, linestyle=":", color="black", alpha=0.3)
        ax_sub.plot(x_ref, 0.5 * x_ref, linestyle="-.", color="black", alpha=0.3)

        ax_sub.set_xlim(0, 6)
        ax_sub.set_ylim(0, 4)
        ax_sub.set_xlabel("Start Error (deg)" if idx == len(method_order)-1 else "")
        ax_sub.set_ylabel("End Error (deg)" if idx == 0 else "")
        if idx != 0:
            ax_sub.tick_params(labelleft=False)
        ax_sub.set_title(method)
        # 方法子图不显示图例，避免冗余
        ax_sub.legend_.remove() if ax_sub.get_legend() else None

    # 缩小子图间距
    fig_big.subplots_adjust(wspace=0.05)
    plt.tight_layout()
    plt.show()


if __name__ == "__main__":
    main() 