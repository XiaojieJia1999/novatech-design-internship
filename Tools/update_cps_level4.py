"""Build and validate the Level 4 Cyber-Physical Systems training room.

The question payload is split into two small modules so the source-to-task
mapping stays reviewable. Running this file without arguments replaces only
the ``cps`` room in ``training.json``. ``--check`` never writes files.
"""

from __future__ import annotations

import argparse
import json
import math
from collections import Counter
from pathlib import Path

from cps_level4_data_part1 import build_objectives as build_part1_objectives
from cps_level4_data_part2 import build_objectives as build_part2_objectives


TRAINING_JSON = Path("Assets/Resources/Training/training.json")

EXPECTED_ORDINARY_OBJECTIVES = 13
EXPECTED_ORDINARY_TASKS = 21
EXPECTED_FINAL_TASKS = 1
EXPECTED_VARIANT_INDEXES = {1, 2}
MAX_HOTSPOT_PROMPT_LENGTH = 56
ORDINARY_SCORE = 7.0
FINAL_SCORE = 3.0
ROOM_SCORE = ORDINARY_SCORE + FINAL_SCORE

# A bank item appears in one base assessment only. Several source items may be
# combined into one richer interaction. G9-1 is the only wholly generated base
# task. Parity in the reliability composite comes from source #22.
SOURCE_QUESTION_MAP = {
    "sequence_cps_loop": (4,),
    "hotspot_cps_system_scope": (1, 2),
    "hotspot_cps": (12,),
    "choice_cps_discrete": (5,),
    "choice_cps_nyquist": (13,),
    "hotspot_cps_fsm_concepts": (15,),
    "choice_cps_hybrid_automaton": (7,),
    "choice_cps_hysteresis": (17,),
    "choice_cps_von_neumann": (8,),
    "choice_cps_fetch_execute": (18,),
    "choice_cps_twos_complement": (19,),
    "choice_cps_overflow_diagnosis": (26,),
    "choice_cps_serial": (10,),
    "hotspot_cps_spi_lines": (21,),
    "choice_cps_timers": (23,),
    "hotspot_cps_timer_features": ("G9-1",),
    "choice_cps_interrupts": (11, 24),
    "sequence_cps_interrupt_lifecycle": (34,),
    "hotspot_cps_reliability": (22, 30, 31),
    "choice_cps_requirements": (25,),
    "choice_cps_hil_safest_test": (33,),
    "assembly_cps": (29,),
}

SELECTED_SOURCE_NUMBERS = {
    value
    for values in SOURCE_QUESTION_MAP.values()
    for value in values
    if isinstance(value, int)
}


def task_payload_key(step: dict) -> str | None:
    for key in ("hotspotTask", "sequenceTask", "assemblyTask", "choiceTask"):
        if isinstance(step.get(key), dict):
            return key
    return None


def task_id(step: dict) -> str | None:
    key = task_payload_key(step)
    if key is None:
        return None
    value = step[key].get("taskId")
    return value if isinstance(value, str) and value else None


def point_value(step: dict) -> float:
    key = task_payload_key(step)
    if key is None:
        return 0.0
    value = step[key].get("pointValue", 0.0)
    return float(value) if isinstance(value, (int, float)) else 0.0


def build_cps_room(existing_room: dict | None = None) -> dict:
    room = dict(existing_room or {})
    room.update(
        {
            "roomId": "cps",
            "conceptName": "CPS",
            "openingNode": "Room_CPS_Open",
            "closingNode": "Room_CPS_Close",
            "completionInstruction": (
                "Press ESC to return to the lab area, then find Marry at the "
                "results desk for your room report."
            ),
            "learningObjectives": build_part1_objectives()
            + build_part2_objectives(),
        }
    )
    return room


def validate_source_map(expected_task_ids: set[str], issues: list[str]) -> None:
    mapped_ids = set(SOURCE_QUESTION_MAP)
    if mapped_ids != expected_task_ids:
        missing = sorted(expected_task_ids - mapped_ids)
        extra = sorted(mapped_ids - expected_task_ids)
        if missing:
            issues.append(f"source map missing task ids: {missing}")
        if extra:
            issues.append(f"source map has unknown task ids: {extra}")

    source_counts = Counter(
        value
        for values in SOURCE_QUESTION_MAP.values()
        for value in values
        if isinstance(value, int)
    )
    duplicates = sorted(number for number, count in source_counts.items() if count != 1)
    if duplicates:
        issues.append(f"source question numbers reused: {duplicates}")

    expected_sources = {
        1,
        2,
        4,
        5,
        7,
        8,
        10,
        11,
        12,
        13,
        15,
        17,
        18,
        19,
        21,
        22,
        23,
        24,
        25,
        26,
        29,
        30,
        31,
        33,
        34,
    }
    if SELECTED_SOURCE_NUMBERS != expected_sources:
        issues.append(
            "selected source set mismatch: "
            f"{sorted(SELECTED_SOURCE_NUMBERS)}"
        )


def validate_variants(step: dict, task: str, issues: list[str]) -> None:
    variants = step.get("variants")
    if not isinstance(variants, list):
        issues.append(f"{task}: variants is not a list")
        return

    indexes = {
        variant.get("variantIndex")
        for variant in variants
        if isinstance(variant, dict)
    }
    if indexes != EXPECTED_VARIANT_INDEXES or len(variants) != 2:
        issues.append(f"{task}: variant indexes are {sorted(indexes, key=str)}")

    base_type = step.get("type")
    base_payload_key = task_payload_key(step)
    for variant in variants:
        if not isinstance(variant, dict):
            issues.append(f"{task}: variant is not an object")
            continue
        if variant.get("type") != base_type:
            issues.append(
                f"{task}: variant {variant.get('variantIndex')} type "
                f"{variant.get('type')} does not match {base_type}"
            )
        payload = variant.get(base_payload_key) if base_payload_key else None
        if not isinstance(payload, dict):
            issues.append(
                f"{task}: variant {variant.get('variantIndex')} missing "
                f"{base_payload_key}"
            )
            continue
        if payload.get("taskId"):
            issues.append(f"{task}: variant must inherit taskId from base")
        if "pointValue" in payload:
            issues.append(f"{task}: variant must inherit pointValue from base")


def validate_hotspot_prompt_lengths(
    step: dict, task: str, issues: list[str]
) -> None:
    if step.get("type") != "hotspot":
        return

    payloads = [("base", step.get("hotspotTask"))]
    for variant in step.get("variants", []):
        if isinstance(variant, dict) and variant.get("type") == "hotspot":
            payloads.append(
                (f"v{variant.get('variantIndex')}", variant.get("hotspotTask"))
            )

    for variant_name, payload in payloads:
        if not isinstance(payload, dict):
            continue
        functions = payload.get("systemFunctions")
        if not isinstance(functions, list):
            continue
        for function in functions:
            if not isinstance(function, dict):
                continue
            prompt = function.get("prompt")
            if not isinstance(prompt, str):
                continue
            if len(prompt) > MAX_HOTSPOT_PROMPT_LENGTH:
                issues.append(
                    f"{task}/{variant_name}/{function.get('functionId')}: "
                    f"prompt length {len(prompt)} > {MAX_HOTSPOT_PROMPT_LENGTH}"
                )


def validate_segments(objective: dict, test_ids: list[str], issues: list[str]) -> None:
    objective_id = objective.get("objectiveId", "<missing objectiveId>")
    segments = objective.get("segments")
    if not isinstance(segments, list) or not segments:
        issues.append(f"{objective_id}: no teaching segments")
        return

    referenced: list[str] = []
    segment_ids: list[str] = []
    for segment in segments:
        if not isinstance(segment, dict):
            issues.append(f"{objective_id}: segment is not an object")
            continue
        segment_id = segment.get("segmentId")
        if not isinstance(segment_id, str) or not segment_id:
            issues.append(f"{objective_id}: segment has no segmentId")
        else:
            segment_ids.append(segment_id)
        teaching_node = segment.get("teachingNode")
        if not isinstance(teaching_node, str) or not teaching_node:
            issues.append(f"{objective_id}/{segment_id}: no teachingNode")
        ids = segment.get("testTaskIds", [])
        if not isinstance(ids, list):
            issues.append(f"{objective_id}/{segment_id}: testTaskIds is not a list")
            continue
        if not ids:
            issues.append(f"{objective_id}/{segment_id}: no testTaskIds")
        referenced.extend(ids)

    duplicate_segment_ids = sorted(
        value for value, count in Counter(segment_ids).items() if count > 1
    )
    if duplicate_segment_ids:
        issues.append(
            f"{objective_id}: duplicate segment ids {duplicate_segment_ids}"
        )

    reference_counts = Counter(referenced)
    missing = sorted(set(test_ids) - set(referenced))
    extra = sorted(set(referenced) - set(test_ids))
    duplicates = sorted(value for value, count in reference_counts.items() if count > 1)
    if missing:
        issues.append(f"{objective_id}: tests not run by a segment: {missing}")
    if extra:
        issues.append(f"{objective_id}: segments reference unknown tests: {extra}")
    if duplicates:
        issues.append(f"{objective_id}: tests referenced more than once: {duplicates}")


def validate_cps_room(room: dict) -> list[str]:
    issues: list[str] = []
    if room.get("roomId") != "cps":
        issues.append("roomId is not cps")

    objectives = room.get("learningObjectives")
    if not isinstance(objectives, list):
        return ["learningObjectives is not a list"]

    ordinary = [
        objective
        for objective in objectives
        if isinstance(objective, dict)
        and objective.get("objectiveId") != "cps_system_final"
    ]
    finals = [
        objective
        for objective in objectives
        if isinstance(objective, dict)
        and objective.get("objectiveId") == "cps_system_final"
    ]
    if len(ordinary) != EXPECTED_ORDINARY_OBJECTIVES:
        issues.append(
            f"ordinary objective count {len(ordinary)} != "
            f"{EXPECTED_ORDINARY_OBJECTIVES}"
        )
    if len(finals) != 1:
        issues.append(f"final objective count {len(finals)} != 1")

    objective_ids = [objective.get("objectiveId") for objective in objectives]
    duplicate_objectives = sorted(
        value
        for value, count in Counter(objective_ids).items()
        if value and count > 1
    )
    if duplicate_objectives:
        issues.append(f"duplicate objective ids: {duplicate_objectives}")

    all_task_ids: list[str] = []
    ordinary_task_count = 0
    final_task_count = 0
    ordinary_total = 0.0
    final_total = 0.0
    expected_objective_score = ORDINARY_SCORE / EXPECTED_ORDINARY_OBJECTIVES

    for objective in objectives:
        if not isinstance(objective, dict):
            issues.append("objective is not an object")
            continue
        objective_id = objective.get("objectiveId", "<missing objectiveId>")
        tests = objective.get("tests")
        if not isinstance(tests, list) or not tests:
            issues.append(f"{objective_id}: no tests")
            tests = []

        current_test_ids: list[str] = []
        objective_score = 0.0
        for step in tests:
            if not isinstance(step, dict):
                issues.append(f"{objective_id}: test is not an object")
                continue
            current_task_id = task_id(step)
            if not current_task_id:
                issues.append(f"{objective_id}: test has no taskId")
                continue
            current_test_ids.append(current_task_id)
            all_task_ids.append(current_task_id)
            value = point_value(step)
            objective_score += value
            validate_variants(step, current_task_id, issues)
            validate_hotspot_prompt_lengths(step, current_task_id, issues)

        validate_segments(objective, current_test_ids, issues)

        if objective_id == "cps_system_final":
            final_task_count += len(current_test_ids)
            final_total += objective_score
            if not objective.get("excludeFromMasteryReport"):
                issues.append("cps_system_final must be excluded from mastery report")
        else:
            ordinary_task_count += len(current_test_ids)
            ordinary_total += objective_score
            if not math.isclose(
                objective_score,
                expected_objective_score,
                rel_tol=0.0,
                abs_tol=1e-8,
            ):
                issues.append(
                    f"{objective_id}: score {objective_score:.12f} != "
                    f"7/13 ({expected_objective_score:.12f})"
                )

    if ordinary_task_count != EXPECTED_ORDINARY_TASKS:
        issues.append(
            f"ordinary task count {ordinary_task_count} != "
            f"{EXPECTED_ORDINARY_TASKS}"
        )
    if final_task_count != EXPECTED_FINAL_TASKS:
        issues.append(
            f"final task count {final_task_count} != {EXPECTED_FINAL_TASKS}"
        )

    duplicate_tasks = sorted(
        value for value, count in Counter(all_task_ids).items() if count > 1
    )
    if duplicate_tasks:
        issues.append(f"duplicate task ids: {duplicate_tasks}")

    if not math.isclose(ordinary_total, ORDINARY_SCORE, abs_tol=1e-8):
        issues.append(f"ordinary score {ordinary_total:.12f} != {ORDINARY_SCORE}")
    if not math.isclose(final_total, FINAL_SCORE, abs_tol=1e-8):
        issues.append(f"final score {final_total:.12f} != {FINAL_SCORE}")
    if not math.isclose(ordinary_total + final_total, ROOM_SCORE, abs_tol=1e-8):
        issues.append(
            f"room score {ordinary_total + final_total:.12f} != {ROOM_SCORE}"
        )

    validate_source_map(set(all_task_ids), issues)
    return issues


def load_training_data() -> dict:
    return json.loads(TRAINING_JSON.read_text(encoding="utf-8"))


def find_cps_room(data: dict) -> tuple[int, dict]:
    rooms = data.get("rooms")
    if not isinstance(rooms, list):
        raise RuntimeError("training.json has no rooms list")
    matches = [
        (index, room)
        for index, room in enumerate(rooms)
        if isinstance(room, dict) and room.get("roomId") == "cps"
    ]
    if len(matches) != 1:
        raise RuntimeError(f"expected one cps room, found {len(matches)}")
    return matches[0]


def print_validation(issues: list[str], prefix: str) -> None:
    if issues:
        print(f"{prefix}: {len(issues)} issue(s)")
        for issue in issues:
            print(f"- {issue}")
        raise SystemExit(1)
    print(
        f"{prefix}: valid - 13 ordinary objectives, 21 ordinary tasks, "
        "2 variants per task, final assembly, 10 total points."
    )


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--check",
        action="store_true",
        help="Validate the CPS room currently stored in training.json without writing.",
    )
    args = parser.parse_args()

    data = load_training_data()
    room_index, existing_room = find_cps_room(data)
    if args.check:
        print_validation(validate_cps_room(existing_room), "CPS training check")
        return

    candidate = build_cps_room(existing_room)
    print_validation(validate_cps_room(candidate), "Generated CPS room")
    data["rooms"][room_index] = candidate
    TRAINING_JSON.write_text(
        json.dumps(data, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    print(f"Updated only roomId=cps in {TRAINING_JSON}.")


if __name__ == "__main__":
    main()
