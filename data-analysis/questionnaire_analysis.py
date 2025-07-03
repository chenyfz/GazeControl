import json
from pathlib import Path

import pandas as pd
import pingouin as pg
from scipy.stats import shapiro


def run_mixed_anova(df_analysis: pd.DataFrame, dv_name: str, dv_label: str):
    """
    Helper function to run a mixed ANOVA and print the results.
    """
    print("\n" + "=" * 80)
    print(f"ANALYSIS FOR: {dv_label}")
    print("=" * 80)

    # Check assumptions
    normality = df_analysis.groupby(['group', 'method'])[dv_name].apply(
        lambda x: shapiro(x).pvalue if len(x) > 2 else 1.0
    )
    print("Shapiro-Wilk normality test p-values (per group):\n", normality)
    if (normality < 0.05).any():
        print("WARNING: Normality assumption may be violated.")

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
        posthocs = pg.pairwise_tests(data=df_analysis, dv=dv_name, between='group', within='method', subject='pid',
                                     padjust='bonf')
        print("\nPairwise Tests (Bonferroni corrected):")
        pg.print_table(posthocs)

    print("\n" + "=" * 80 + "\n")


def main():
    """Main analysis function for questionnaire data."""
    script_dir = Path(__file__).parent.resolve()

    # --------------------------------------------------------------------------
    # 1. Load PID -> Group (Precise/Drift) Mapping from JSON files
    # --------------------------------------------------------------------------
    summary_dir = script_dir / "output"
    summary_glob = list(summary_dir.glob("Information_P*.json"))
    summary_glob = [f for f in summary_glob if ".min.json" not in f.name]

    pid_to_group = {}
    for fp in summary_glob:
        data = json.loads(fp.read_text(encoding="utf-8"))
        pid = int(data.get("pid", fp.stem.replace("Information_P", "")))

        tgt_deg = next(
            (
                float(v["TargetDeg"])
                for v in data.get("accuracy_assessments", {}).values()
                if isinstance(v, dict) and v.get("TargetDeg") is not None
            ),
            None,
        )
        if tgt_deg is not None:
            # In the paper, 1deg is 'precise' and 3deg is 'drift'.
            pid_to_group[pid] = "Drift" if tgt_deg > 2.0 else "Precise"

    print(f"Loaded group mapping for {len(pid_to_group)} participants.")

    # --------------------------------------------------------------------------
    # 2. Load and Preprocess Questionnaire Data
    # --------------------------------------------------------------------------
    q_path = script_dir / "questionnaire-data" / "Gaze Interaction User Study_July 5, 2025_13.55.csv"
    df_q = pd.read_csv(q_path, header=2)  # Data starts from the 3rd row (index 2)

    # Clean up Qualtrics JSON-like column names
    cleaned_columns = []
    for col in df_q.columns:
        try:
            # Attempt to parse the column name as JSON
            col_json = json.loads(col)
            # Use the 'ImportId' as the new column name
            cleaned_columns.append(col_json.get('ImportId', col))
        except (json.JSONDecodeError, TypeError):
            # If it's not valid JSON, keep the original name
            cleaned_columns.append(col)
    df_q.columns = cleaned_columns

    # Clean up column names from long questions to short identifiers
    df_q = df_q.rename(columns={
        "QID1218341266_1": "mental_demand",
        "QID1218341267_1": "physical_demand",
        "QID1218341268_1": "temporal_demand",
        "QID1218341269_1": "performance",
        "QID1218341270_1": "effort",
        "QID1218341271_1": "frustration",
        "QID113_1": "usability_1",
        "QID113_2": "usability_2",
    })
    
    # Drop rows that are just repeated headers or empty
    df_q = df_q[df_q['pid'].notna() & (df_q['pid'] != 'pid')]

    # Select and re-type relevant columns
    cols_to_use = [
        'pid', 'method', 'mental_demand', 'physical_demand', 'temporal_demand',
        'performance', 'effort', 'frustration', 'usability_1', 'usability_2'
    ]
    df_q = df_q[cols_to_use]
    
    # Convert PID to int
    df_q['pid'] = pd.to_numeric(df_q['pid'])
    
    # Convert NASA-TLX columns to numeric
    tlx_cols = ['mental_demand', 'physical_demand', 'temporal_demand', 'performance', 'effort', 'frustration']
    for col in tlx_cols:
        df_q[col] = pd.to_numeric(df_q[col])

    # Convert Usability text to numeric score (5-point scale)
    usability_mapping = {
        "Strongly disagree": 1,
        "Somewhat disagree": 2,
        "Neither agree nor disagree": 3,
        "Somewhat agree": 4,
        "Strongly agree": 5
    }
    df_q['usability_1_score'] = df_q['usability_1'].map(usability_mapping)
    df_q['usability_2_score'] = df_q['usability_2'].map(usability_mapping)
    
    # Map method names from experiment to paper names for clarity
    method_mapping = {'A': 'ZoomCenter', 'B': 'ZoomPad', 'C': 'ZoomPursuit'}
    df_q['method'] = df_q['method'].map(method_mapping)

    # --------------------------------------------------------------------------
    # 3. Calculate Composite Scores and Merge Data
    # --------------------------------------------------------------------------
    # Calculate NASA-TLX raw total score (average of the 6 components)
    df_q['nasa_tlx_score'] = df_q[tlx_cols].mean(axis=1)

    # Calculate UMUX-Lite score. Both questions are positive, so we adjust.
    # Score = ((U1-1) + (U2-1)) * 100 / 8, for a 5-point scale
    df_q['umux_lite_score'] = ((df_q['usability_1_score'] - 1) + (df_q['usability_2_score'] - 1)) * 100 / 8

    # Add the 'group' column by mapping PID
    df_q['group'] = df_q['pid'].map(pid_to_group)
    
    # Drop rows for participants for whom we couldn't determine a group
    df_q.dropna(subset=['group'], inplace=True)

    print("Questionnaire data loaded and preprocessed:")
    print(df_q[['pid', 'group', 'method', 'nasa_tlx_score', 'umux_lite_score']].head())

    # --------------------------------------------------------------------------
    # 4. Run ANOVAs
    # --------------------------------------------------------------------------
    run_mixed_anova(df_q, 'nasa_tlx_score', 'Perceived Workload (NASA-TLX)')
    run_mixed_anova(df_q, 'umux_lite_score', 'Usability (UMUX-Lite)')

    # --------------------------------------------------------------------------
    # 5. Specific t-test for ZoomPursuit Workload (User's Question)
    # --------------------------------------------------------------------------
    print("\n" + "=" * 80)
    print("SPECIFIC ANALYSIS: Workload for ZoomPursuit (Drift vs. Precise)")
    print("=" * 80)

    df_zp = df_q[df_q['method'] == 'ZoomPursuit']
    
    drift_load_zp = df_zp[df_zp['group'] == 'Drift']['nasa_tlx_score']
    precise_load_zp = df_zp[df_zp['group'] == 'Precise']['nasa_tlx_score']

    print(f"Mean Workload (ZoomPursuit, Drift): {drift_load_zp.mean():.2f}, SD={drift_load_zp.std():.2f}")
    print(f"Mean Workload (ZoomPursuit, Precise): {precise_load_zp.mean():.2f}, SD={precise_load_zp.std():.2f}")

    ttest_res_zp = pg.ttest(drift_load_zp, precise_load_zp, correction=False)
    
    print("\nIndependent t-test results for ZoomPursuit:")
    print(ttest_res_zp)

    # --- Analysis for ZoomCenter ---
    print("\n" + "=" * 80)
    print("SPECIFIC ANALYSIS: Workload for ZoomCenter (Drift vs. Precise)")
    print("=" * 80)

    df_zc = df_q[df_q['method'] == 'ZoomCenter']
    
    drift_load_zc = df_zc[df_zc['group'] == 'Drift']['nasa_tlx_score']
    precise_load_zc = df_zc[df_zc['group'] == 'Precise']['nasa_tlx_score']

    print(f"Mean Workload (ZoomCenter, Drift): {drift_load_zc.mean():.2f}, SD={drift_load_zc.std():.2f}")
    print(f"Mean Workload (ZoomCenter, Precise): {precise_load_zc.mean():.2f}, SD={precise_load_zc.std():.2f}")

    ttest_res_zc = pg.ttest(drift_load_zc, precise_load_zc, correction=False)
    
    print("\nIndependent t-test results for ZoomCenter:")
    print(ttest_res_zc)

    # --- Analysis for ZoomPad ---
    print("\n" + "=" * 80)
    print("SPECIFIC ANALYSIS: Workload for ZoomPad (Drift vs. Precise)")
    print("=" * 80)

    df_zpad = df_q[df_q['method'] == 'ZoomPad']
    
    drift_load_zpad = df_zpad[df_zpad['group'] == 'Drift']['nasa_tlx_score']
    precise_load_zpad = df_zpad[df_zpad['group'] == 'Precise']['nasa_tlx_score']

    print(f"Mean Workload (ZoomPad, Drift): {drift_load_zpad.mean():.2f}, SD={drift_load_zpad.std():.2f}")
    print(f"Mean Workload (ZoomPad, Precise): {precise_load_zpad.mean():.2f}, SD={precise_load_zpad.std():.2f}")

    ttest_res_zpad = pg.ttest(drift_load_zpad, precise_load_zpad, correction=False)
    
    print("\nIndependent t-test results for ZoomPad:")
    print(ttest_res_zpad)
    print("\n" + "=" * 80 + "\n")


if __name__ == "__main__":
    main() 