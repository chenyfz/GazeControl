import json
import logging
import argparse
import re
from pathlib import Path
from collections import defaultdict

from pointing_analyzer.file_processor import process_file
from pointing_analyzer.data_structures import PointingTaskSequence

FILENAME_RE = re.compile(r"Information_P(\d+)\.jsonL$", re.I)

def extract_pid(fp: Path) -> str | None:
    m = FILENAME_RE.search(fp.name)
    if not m:
        return None
    return m.group(1)

def setup_logging():
    logging.basicConfig(
        level=logging.INFO, 
        format='%(asctime)s - %(levelname)s - %(message)s'
    )

def post_process_sequences(sequences: list[PointingTaskSequence]) -> dict[str, list[dict]]:
    """
    Organizes sequences by method and applies final logic from main-backup.py:
    - Deduplicates consecutive sequences with the same target.
    - Caps the number of sequences per method to the last 20.
    """
    # Group sequences by method
    by_method = defaultdict(list)
    for seq in sequences:
        by_method[seq.method].append(seq)
    
    # Apply post-processing to each method's list of sequences
    processed_by_method = {}
    for method, seq_list in by_method.items():
        final_sequences = []
        for seq in seq_list:
            # 如果连续 target 相同，则用新的序列替换旧的（保留最新一次尝试）
            if final_sequences and final_sequences[-1].target_pos == seq.target_pos:
                logging.debug(f"Replacing earlier EndEvt for {method} target={seq.target_pos}")
                final_sequences[-1] = seq  # 更新为最新序列
            else:
                final_sequences.append(seq)
        
        # Capping logic
        if len(final_sequences) > 20:
            final_sequences = final_sequences[-20:]
            
        processed_by_method[method] = [s.to_dict() for s in final_sequences]
        
    return processed_by_method

def main(input_dir: Path, output_dir: Path):
    setup_logging()
    
    output_dir.mkdir(exist_ok=True)

    if not input_dir.exists():
        logging.error(f"Input directory not found: {input_dir.resolve()}")
        return

    log_files = sorted(list(input_dir.glob('**/*.jsonL')))
    if not log_files:
        logging.warning(f"No .jsonL files found in {input_dir.resolve()}")
        return

    logging.info(f"Found {len(log_files)} log files to process.")
    
    total_processed = 0
    total_failed = 0

    for log_file in log_files:
        try:
            logging.info(f"Processing: {log_file.name}")
            processed_output = process_file(log_file)

            # Post-process the raw sequence list
            final_sequences_by_method = post_process_sequences(processed_output.sequences)
            
            # --- 构造与 main-backup.py 相同的输出结构 ---
            screen_info_dict = processed_output.screen_info.__dict__ if processed_output.screen_info else None

            # pointing_stats: { method: {"sequences": [...] } }
            pointing_stats = {
                m: {"sequences": seqs}  # seqs 已经是 list[dict]
                for m, seqs in final_sequences_by_method.items()
            }

            # pointing_end_counts 直接来自处理器（包含所有 EndEvt）
            end_counts = processed_output.pointing_end_counts

            # 统计最终将写入的序列数量（每方法）
            seq_counts = {m: len(seqs) for m, seqs in final_sequences_by_method.items()}

            final_output_dict = {
                "pid": extract_pid(log_file),
                "screen_info": screen_info_dict,
                "accuracy_assessments": processed_output.accuracy_assessments,
                "pointing_stats": pointing_stats,
                "pointing_end_counts": end_counts,
                "pointing_sequence_counts": seq_counts,
            }

            logging.info("Pointing end counts: %s", end_counts)
            logging.info("Effective sequences written: %s", seq_counts)

            # --- Output human-readable (indented) file ---
            output_path_readable = output_dir / log_file.with_suffix('.json').name
            with output_path_readable.open('w', encoding='utf-8') as f:
                json.dump(final_output_dict, f, indent=2, ensure_ascii=False)
            logging.info(f"Successfully wrote summary to {output_path_readable.name}")

            # --- Output machine-readable (compact) file ---
            output_path_compact = output_dir / log_file.with_suffix('.min.json').name
            with output_path_compact.open('w', encoding='utf-8') as f:
                json.dump(final_output_dict, f, ensure_ascii=False)
            logging.info(f"Successfully wrote summary to {output_path_compact.name}")
            
            total_processed += 1

        except ValueError as e:
            logging.error(f"Could not process {log_file.name}: {e}")
            total_failed += 1
        except Exception as e:
            logging.error(f"An unexpected error occurred while processing {log_file.name}: {e}", exc_info=True)
            total_failed += 1
            
    logging.info("--- Processing Summary ---")
    logging.info(f"Successfully processed: {total_processed} files")
    logging.info(f"Failed to process:     {total_failed} files")
    logging.info("--------------------------")


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description="Process experiment log files.")
    # Default paths are relative to the 'data-analysis' directory
    script_dir = Path(__file__).parent.resolve()
    parser.add_argument(
        '--input-dir', 
        type=Path, 
        default=script_dir / 'data',
        help="Directory containing the .jsonL log files."
    )
    parser.add_argument(
        '--output-dir', 
        type=Path, 
        default=script_dir / 'output',
        help="Directory where the output .min.json files will be saved."
    )
    args = parser.parse_args()

    main(args.input_dir, args.output_dir)
