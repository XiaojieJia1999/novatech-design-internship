"""Build and validate the Level 5 Big Data & Analytics training room.

Running without arguments replaces only roomId=big_data in training.json.
Use --check to validate the installed room without writing files.
"""

from __future__ import annotations

import argparse
import json
import math
from collections import Counter
from pathlib import Path

from bigdata_level5_data import build_objectives


TRAINING_JSON = Path("Assets/Resources/Training/training.json")
EXPECTED_ORDINARY_OBJECTIVES = 11
EXPECTED_ORDINARY_TASKS = 21
EXPECTED_FINAL_TASKS = 1
EXPECTED_SEGMENTS = 22
EXPECTED_VARIANT_INDEXES = {1, 2}
ORDINARY_SCORE = 7.0
FINAL_SCORE = 3.0
ROOM_SCORE = 10.0


SOURCE_QUESTION_MAP = {
    "choice_bigdata_5vs": (2,),
    "choice_bigdata_hdfs": (4,),
    "choice_bigdata_mapreduce": (15,),
    "choice_bigdata_spark": (16,),
    "choice_bigdata_sql": (10,),
    "hotspot_bigdata_nosql_families": (13,),
    "choice_bigdata_graph_model": (8,),
    # Q30 and Q31 are the two same-type graph-use rotation variants for Q14.
    "choice_bigdata_graph_use": (14, 30, 31),
    "sequence_bigdata_pipeline": (20,),
    "hotspot_bigdata_tasks": (12,),
    "choice_bigdata_tree_ensembles": (18,),
    "choice_bigdata_regression_metric": (23,),
    "choice_bigdata_logistic": (19,),
    "choice_bigdata_explainability": (28,),
    "choice_bigdata_classification_metrics": (24,),
    "choice_bigdata_imbalance": (25,),
    "sequence_bigdata_kmeans": (21,),
    "choice_bigdata_scaling": (22,),
    "choice_bigdata_overfitting": (29,),
    "choice_bigdata_requirement": (27,),
    "hotspot_bigdata_tool_selection": (26,),
    "assembly_bigdata_platform": (33,),
}

UNUSED_SOURCE_QUESTIONS = {1, 3, 5, 6, 7, 9, 11, 17, 32, 34, 35}
SELECTED_SOURCE_QUESTIONS = {
    number
    for values in SOURCE_QUESTION_MAP.values()
    for number in values
}


def task_payload_key(step):
    for key in ("hotspotTask", "sequenceTask", "assemblyTask", "choiceTask"):
        if isinstance(step.get(key), dict):
            return key
    return None


def get_task_id(step):
    key = task_payload_key(step)
    if key is None:
        return None
    value = step[key].get("taskId")
    return value if isinstance(value, str) and value else None


def get_point_value(step):
    key = task_payload_key(step)
    if key is None:
        return 0.0
    value = step[key].get("pointValue", 0.0)
    return float(value) if isinstance(value, (int, float)) else 0.0


def validate_variants(step, current_task_id, issues):
    variants = step.get("variants")
    if not isinstance(variants, list):
        issues.append(f"{current_task_id}: variants is not a list")
        return

    indexes = {
        variant.get("variantIndex")
        for variant in variants
        if isinstance(variant, dict)
    }
    if len(variants) != 2 or indexes != EXPECTED_VARIANT_INDEXES:
        issues.append(f"{current_task_id}: variant indexes are {sorted(indexes, key=str)}")

    base_type = step.get("type")
    base_key = task_payload_key(step)
    for variant in variants:
        if not isinstance(variant, dict):
            issues.append(f"{current_task_id}: variant is not an object")
            continue
        if variant.get("type") != base_type:
            issues.append(
                f"{current_task_id}: variant {variant.get('variantIndex')} type "
                f"{variant.get('type')} != {base_type}"
            )
        payload = variant.get(base_key) if base_key else None
        if not isinstance(payload, dict):
            issues.append(
                f"{current_task_id}: variant {variant.get('variantIndex')} "
                f"missing {base_key}"
            )
            continue
        if payload.get("taskId"):
            issues.append(f"{current_task_id}: variant must inherit taskId")
        if "pointValue" in payload:
            issues.append(f"{current_task_id}: variant must inherit pointValue")


def validate_segments(objective, test_ids, issues):
    objective_id = objective.get("objectiveId", "<missing objectiveId>")
    segments = objective.get("segments")
    if not isinstance(segments, list) or not segments:
        issues.append(f"{objective_id}: no teaching segments")
        return 0

    referenced = []
    segment_ids = []
    for value in segments:
        if not isinstance(value, dict):
            issues.append(f"{objective_id}: segment is not an object")
            continue
        segment_id = value.get("segmentId")
        teaching_node = value.get("teachingNode")
        if not isinstance(segment_id, str) or not segment_id:
            issues.append(f"{objective_id}: segment has no segmentId")
        else:
            segment_ids.append(segment_id)
        if not isinstance(teaching_node, str) or not teaching_node:
            issues.append(f"{objective_id}/{segment_id}: no teachingNode")
        task_ids = value.get("testTaskIds", [])
        if not isinstance(task_ids, list):
            issues.append(f"{objective_id}/{segment_id}: testTaskIds is not a list")
        else:
            referenced.extend(task_ids)

    duplicate_segments = sorted(
        item for item, count in Counter(segment_ids).items() if count > 1
    )
    if duplicate_segments:
        issues.append(f"{objective_id}: duplicate segment ids {duplicate_segments}")

    reference_counts = Counter(referenced)
    missing = sorted(set(test_ids) - set(referenced))
    extra = sorted(set(referenced) - set(test_ids))
    repeated = sorted(item for item, count in reference_counts.items() if count > 1)
    if missing:
        issues.append(f"{objective_id}: tests not run by a segment: {missing}")
    if extra:
        issues.append(f"{objective_id}: segments reference unknown tests: {extra}")
    if repeated:
        issues.append(f"{objective_id}: tests referenced more than once: {repeated}")
    return len(segments)


def validate_source_map(expected_task_ids, issues):
    mapped_ids = set(SOURCE_QUESTION_MAP)
    if mapped_ids != expected_task_ids:
        missing = sorted(expected_task_ids - mapped_ids)
        extra = sorted(mapped_ids - expected_task_ids)
        if missing:
            issues.append(f"source map missing task ids: {missing}")
        if extra:
            issues.append(f"source map has unknown task ids: {extra}")

    counts = Counter(
        number
        for values in SOURCE_QUESTION_MAP.values()
        for number in values
    )
    duplicates = sorted(number for number, count in counts.items() if count != 1)
    if duplicates:
        issues.append(f"source question numbers reused: {duplicates}")

    full_bank = set(range(1, 36))
    if SELECTED_SOURCE_QUESTIONS | UNUSED_SOURCE_QUESTIONS != full_bank:
        issues.append("selected and unused question sets do not cover source Q1-Q35")
    overlap = sorted(SELECTED_SOURCE_QUESTIONS & UNUSED_SOURCE_QUESTIONS)
    if overlap:
        issues.append(f"source questions both selected and unused: {overlap}")


def build_room(existing_room=None):
    room = dict(existing_room or {})
    room.update(
        {
            "roomId": "big_data",
            "conceptName": "Big Data & Analytics",
            "openingNode": "Room_BigData_Open",
            "closingNode": "Room_BigData_Close",
            "completionInstruction": (
                "Press ESC to return to the lab area, then find Marry at the "
                "results desk for your room report."
            ),
            "learningObjectives": build_objectives(),
        }
    )
    return room


def validate_room(room):
    issues = []
    if room.get("roomId") != "big_data":
        issues.append("roomId is not big_data")
    objectives = room.get("learningObjectives")
    if not isinstance(objectives, list):
        return ["learningObjectives is not a list"]

    ordinary = [
        item
        for item in objectives
        if isinstance(item, dict) and item.get("objectiveId") != "bigdata_system_final"
    ]
    finals = [
        item
        for item in objectives
        if isinstance(item, dict) and item.get("objectiveId") == "bigdata_system_final"
    ]
    if len(ordinary) != EXPECTED_ORDINARY_OBJECTIVES:
        issues.append(
            f"ordinary objective count {len(ordinary)} != {EXPECTED_ORDINARY_OBJECTIVES}"
        )
    if len(finals) != 1:
        issues.append(f"final objective count {len(finals)} != 1")

    objective_ids = [item.get("objectiveId") for item in objectives if isinstance(item, dict)]
    duplicate_objectives = sorted(
        item for item, count in Counter(objective_ids).items() if item and count > 1
    )
    if duplicate_objectives:
        issues.append(f"duplicate objective ids: {duplicate_objectives}")

    all_task_ids = []
    ordinary_tasks = 0
    final_tasks = 0
    ordinary_total = 0.0
    final_total = 0.0
    segment_total = 0
    expected_objective_score = ORDINARY_SCORE / EXPECTED_ORDINARY_OBJECTIVES

    for item in objectives:
        if not isinstance(item, dict):
            issues.append("objective is not an object")
            continue
        objective_id = item.get("objectiveId", "<missing objectiveId>")
        steps = item.get("tests")
        if not isinstance(steps, list) or not steps:
            issues.append(f"{objective_id}: no tests")
            steps = []

        current_ids = []
        objective_score = 0.0
        for step in steps:
            if not isinstance(step, dict):
                issues.append(f"{objective_id}: test is not an object")
                continue
            current_task_id = get_task_id(step)
            if not current_task_id:
                issues.append(f"{objective_id}: test has no taskId")
                continue
            current_ids.append(current_task_id)
            all_task_ids.append(current_task_id)
            objective_score += get_point_value(step)
            validate_variants(step, current_task_id, issues)

        segment_total += validate_segments(item, current_ids, issues)
        if objective_id == "bigdata_system_final":
            final_tasks += len(current_ids)
            final_total += objective_score
            if not item.get("excludeFromMasteryReport"):
                issues.append("bigdata_system_final must be excluded from mastery report")
        else:
            ordinary_tasks += len(current_ids)
            ordinary_total += objective_score
            if not math.isclose(objective_score, expected_objective_score, abs_tol=1e-8):
                issues.append(
                    f"{objective_id}: score {objective_score:.12f} != "
                    f"7/11 ({expected_objective_score:.12f})"
                )

    if ordinary_tasks != EXPECTED_ORDINARY_TASKS:
        issues.append(f"ordinary task count {ordinary_tasks} != {EXPECTED_ORDINARY_TASKS}")
    if final_tasks != EXPECTED_FINAL_TASKS:
        issues.append(f"final task count {final_tasks} != {EXPECTED_FINAL_TASKS}")
    if segment_total != EXPECTED_SEGMENTS:
        issues.append(f"segment count {segment_total} != {EXPECTED_SEGMENTS}")

    duplicate_tasks = sorted(
        item for item, count in Counter(all_task_ids).items() if count > 1
    )
    if duplicate_tasks:
        issues.append(f"duplicate task ids: {duplicate_tasks}")
    if not math.isclose(ordinary_total, ORDINARY_SCORE, abs_tol=1e-8):
        issues.append(f"ordinary score {ordinary_total:.12f} != {ORDINARY_SCORE}")
    if not math.isclose(final_total, FINAL_SCORE, abs_tol=1e-8):
        issues.append(f"final score {final_total:.12f} != {FINAL_SCORE}")
    if not math.isclose(ordinary_total + final_total, ROOM_SCORE, abs_tol=1e-8):
        issues.append(f"room score {ordinary_total + final_total:.12f} != {ROOM_SCORE}")

    validate_source_map(set(all_task_ids), issues)
    return issues


def load_data():
    return json.loads(TRAINING_JSON.read_text(encoding="utf-8"))


def find_room(data):
    rooms = data.get("rooms")
    if not isinstance(rooms, list):
        raise RuntimeError("training.json has no rooms list")
    matches = [
        (index, room)
        for index, room in enumerate(rooms)
        if isinstance(room, dict) and room.get("roomId") == "big_data"
    ]
    if len(matches) != 1:
        raise RuntimeError(f"expected one big_data room, found {len(matches)}")
    return matches[0]


def print_validation(issues, prefix):
    if issues:
        print(f"{prefix}: {len(issues)} issue(s)")
        for issue in issues:
            print(f"- {issue}")
        raise SystemExit(1)
    print(
        f"{prefix}: valid - 11 ordinary objectives, 21 ordinary tasks, "
        "22 runtime segments, 36 planning teaching points, 2 variants per task, final assembly, 10 total points."
    )


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()

    data = load_data()
    room_index, current = find_room(data)
    if args.check:
        print_validation(validate_room(current), "Big Data training check")
        return

    candidate = build_room(current)
    print_validation(validate_room(candidate), "Generated Big Data room")
    data["rooms"][room_index] = candidate
    TRAINING_JSON.write_text(
        json.dumps(data, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    print(f"Updated only roomId=big_data in {TRAINING_JSON}.")


if __name__ == "__main__":
    main()
