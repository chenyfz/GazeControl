import json
import math
from pathlib import Path
from typing import Dict, List, Any

import numpy as np
import pandas as pd
import pingouin as pg
import statsmodels.api as sm
from scipy.stats import shapiro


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
    if None in (w_px, h_px, ppd) or p1_pct is None or p2_pct is None or None in p1_pct or None in p2_pct:
        return None
    x1, y1 = pct_to_px(p1_pct, w_px, h_px)
    x2, y2 = pct_to_px(p2_pct, w_px, h_px)
    return math.hypot(x1 - x2, y1 - y2) / ppd


def main():
    """Main analysis function."""
    # --------------------------------------------------------------------------
    # 1. Data Loading and Preprocessing
    # --------------------------------------------------------------------------
    script_dir = Path(__file__).parent.resolve()
    summary_dir = script_dir / "output"
    summary_glob = list(summary_dir.glob("Information_P*.json"))
    
    # Exclude minified JSONs
    summary_glob = [f for f in summary_glob if ".min.json" not in f.name]

    trial_records: list[dict] = []

    print(f"Found {len(summary_glob)} participant files. Loading...")

    for fp in summary_glob:
        data = json.loads(fp.read_text(encoding="utf-8"))
        pid = data.get("pid", fp.stem.replace("Information_", ""))

        # Between-subjects factor: target size (deg), which defines the calibration condition
        tgt_deg = next(
            (
                float(v["TargetDeg"])
                for v in data.get("accuracy_assessments", {}).values()
                if isinstance(v, dict) and v.get("TargetDeg") is not None
            ),
            None,
        )
        if tgt_deg is None:
            print(f"Warning: Could not determine TargetDeg for {pid}. Skipping.")
            continue
        
        # In the paper, 1deg is 'precise' and 3deg is 'drift'.
        group = "Drift" if tgt_deg > 2.0 else "Precise"
        screen = data.get("screen_info", {})

        # Process pointing stats for each trial
        for method in ("ZoomPad", "ZoomPursuit", "ZoomCenter"):
            seqs = data.get("pointing_stats", {}).get(method, {}).get("sequences", [])
            for seq in seqs:
                # Skip invalid trials
                if seq.get("was_cancelled") or seq.get("was_skipped"):
                    continue

                tgt = [seq.get("target_pos_x"), seq.get("target_pos_y")]
                if None in tgt:
                    continue

                # Final endpoint error and duration
                end = [seq.get("end_pos_x"), seq.get("end_pos_y")]
                dur_ms = seq.get("duration_ms")
                if None not in end and dur_ms is not None:
                    final_error = angular_distance_deg(end, tgt, screen)
                    if final_error is not None:
                        record = dict(
                            pid=pid, 
                            group=group, 
                            method=method,
                            error_deg=final_error, 
                            duration_s=dur_ms / 1000,
                            actual_drift_error=np.nan
                        )
                        
                        # For ZP, get initial pointing error for manipulation check and LMM
                        if method == "ZoomPursuit":
                            start_pos = [seq.get("start_pos_x"), seq.get("start_pos_y")]
                            if None not in start_pos:
                                initial_error = angular_distance_deg(start_pos, tgt, screen)
                                if initial_error is not None:
                                    record['actual_drift_error'] = initial_error
                        
                        trial_records.append(record)

    if not trial_records:
        raise SystemExit("No valid trial records found.")

    df_trials = pd.DataFrame(trial_records)

    # Aggregate trial data by taking the mean for each participant/condition
    df_analysis = df_trials.groupby(['pid', 'group', 'method']).mean().reset_index()

    print("Data loaded and preprocessed successfully.")
    print(df_analysis.head())

    # --------------------------------------------------------------------------
    # 2. Manipulation Check
    # --------------------------------------------------------------------------
    print("\n" + "="*80)
    print("MANIPULATION CHECK")
    print("="*80)
    # Use the initial pointing error from ZoomPursuit trials
    df_zp_initial = df_trials[(df_trials['method'] == 'ZoomPursuit') & df_trials['actual_drift_error'].notna()]
    
    precise_errors = df_zp_initial[df_zp_initial['group'] == 'Precise']['actual_drift_error']
    drift_errors = df_zp_initial[df_zp_initial['group'] == 'Drift']['actual_drift_error']
    
    print(f"Mean Initial Error (Precise): {precise_errors.mean():.2f}°, SD={precise_errors.std():.2f}°")
    print(f"Mean Initial Error (Drift): {drift_errors.mean():.2f}°, SD={drift_errors.std():.2f}°")

    ttest_res = pg.ttest(drift_errors, precise_errors, correction=False) # Independent t-test
    
    print("\nT-test results:")
    print(ttest_res)
    print("\n" + "="*80 + "\n")


    # --------------------------------------------------------------------------
    # 3. Main Hypothesis Testing (Mixed ANOVA)
    # --------------------------------------------------------------------------
    def run_mixed_anova(dv_name: str, dv_label: str):
        print("\n" + "="*80)
        print(f"ANALYSIS FOR: {dv_label}")
        print("="*80)

        # Check assumptions
        normality = df_analysis.groupby(['group', 'method'])[dv_name].apply(lambda x: shapiro(x).pvalue)
        print("Shapiro-Wilk normality test p-values (per group):\n", normality)
        if (normality < 0.05).any():
            print("WARNING: Normality assumption may be violated. Consider ART ANOVA as per the plan.")
        
        levene = pg.homoscedasticity(df_analysis, dv=dv_name, group='group', method='levene')
        print(f"\nLevene's test for homogeneity of variances: W={levene['W'].iloc[0]:.4f}, p={levene['pval'].iloc[0]:.4f}")
        if levene['pval'].iloc[0] < 0.05:
            print("WARNING: Homogeneity of variances assumption violated.")


        aov = pg.mixed_anova(data=df_analysis, dv=dv_name, between='group', within='method', subject='pid')
        print("\nANOVA Results:")
        pg.print_table(aov)

        # Post-hoc tests for interaction
        interaction_p = aov.loc[aov['Source'] == 'Interaction', 'p-unc'].iloc[0]
        if interaction_p < 0.05:
            print(f"\nSignificant interaction found (p={interaction_p:.4f}). Running post-hoc tests...")
            posthocs = pg.pairwise_tests(data=df_analysis, dv=dv_name, between='group', within='method', subject='pid', padjust='bonf')
            print("\nPairwise Tests (Bonferroni corrected):")
            pg.print_table(posthocs)
        
        print("\n" + "="*80 + "\n")

    run_mixed_anova('error_deg', 'Pointing Error (°)')
    run_mixed_anova('duration_s', 'Task Completion Time (s)')


    # --------------------------------------------------------------------------
    # 4. Exploratory Analysis (LMM on ZoomPursuit)
    # --------------------------------------------------------------------------
    print("\n" + "="*80)
    print("EXPLORATORY ANALYSIS: LMM for ZoomPursuit")
    print("="*80)

    # Use the unaggregated trial data for ZoomPursuit
    df_lmm = df_trials[(df_trials['method'] == 'ZoomPursuit') & df_trials['actual_drift_error'].notna()].copy()
    
    # Center the predictor variable
    df_lmm['actual_drift_error_centered'] = df_lmm['actual_drift_error'] - df_lmm['actual_drift_error'].mean()

    # Model: final pointing error predicted by the initial drift error
    model = sm.MixedLM.from_formula(
        "error_deg ~ actual_drift_error_centered", 
        groups="pid",
        data=df_lmm
    )
    result = model.fit()

    print(result.summary())
    print("\n" + "="*80 + "\n")


if __name__ == "__main__":
    main() 