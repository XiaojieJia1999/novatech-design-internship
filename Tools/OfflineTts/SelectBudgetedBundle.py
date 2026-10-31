#!/usr/bin/env python3
"""Select a Kokoro bundle using the configured byte budget; generate no audio.

Run --dry-run first, --apply after baking, then Unity FinalizeBudgeted(), and
finally --archive-final. Archiving moves only recognized extra WAV/.meta files
to a unique project backup directory; the original 438 WAVs must keep their hashes.
"""
from __future__ import annotations

import argparse
from collections import Counter
from contextlib import nullcontext
import hashlib
import json
import os
from pathlib import Path
import re
import sys
import uuid

sys.dont_write_bytecode = True
from BakeExpandedBundle import atomic_json, bundle_lock, entries_from, now, read_json, valid_wave, within

PROJECT = Path(__file__).resolve().parents[2]
BUNDLE = within(PROJECT, PROJECT / "Assets/StreamingAssets/TTS/Prebaked")
WORK = within(PROJECT, PROJECT / "LocalBackups/OfflineBundleExpansion-20261020")
CONFIG = PROJECT / "Tools/OfflineTts/AssessmentBundleSelection.json"
CANDIDATES = PROJECT / "Tools/OfflineTts/AssessmentPrebakeCandidates.json"
FINAL = PROJECT / "Tools/OfflineTts/RoomPrebakeManifest.json"
KEY = re.compile(r"[0-9A-F]{64}")


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


def keys(values, description):
    if not isinstance(values, list) or any(not isinstance(key, str) or not KEY.fullmatch(key.upper()) for key in values):
        raise ValueError("Invalid " + description)
    result = {key.upper() for key in values}
    if len(result) != len(values):
        raise ValueError("Duplicate " + description)
    return result


def owned_file(path, directory):
    resolved = within(PROJECT, path)
    if resolved.parent != directory.resolve() or path.is_symlink():
        raise ValueError("Unexpected file path: " + str(path))
    return resolved


def wav_size(key):
    path = owned_file(BUNDLE / (key + ".wav"), BUNDLE)
    if not valid_wave(path):
        return None
    # Unity validates the canonical 44-byte header emitted by this worker.
    with path.open("rb") as stream:
        header = stream.read(44)
    if header[12:20] != b"fmt \x10\x00\x00\x00" or header[36:40] != b"data":
        return None
    size = path.stat().st_size
    if int.from_bytes(header[40:44], "little") != size - 44:
        return None
    return size


def compact_manifest(version, entries):
    return (json.dumps(dict(modelVersion=version, totalCandidates=len(entries),
                            entries=[entries[key] for key in sorted(entries)]),
                       ensure_ascii=False, separators=(",", ":")) + "\n").encode("utf-8")


def atomic_bytes(path, value):
    temporary = path.with_name(path.name + "." + uuid.uuid4().hex + ".tmp")
    try:
        temporary.write_bytes(value)
        os.replace(temporary, path)
    finally:
        if temporary.exists():
            temporary.unlink()


def require_idle():
    status_path = WORK / "status.json"
    if status_path.is_file():
        status = read_json(status_path).get("status")
        if status in {"preparing", "generating", "stopping"}:
            raise ValueError("Baker is still active (" + status + "); wait before applying or archiving")


def load_contract():
    config, candidates = read_json(CONFIG), read_json(CANDIDATES)
    maximum, reserve = config.get("maxBundleBytes"), config.get("bundledManifestReserveBytes")
    if type(maximum) is not int or type(reserve) is not int or not 0 <= reserve < maximum:
        raise ValueError("Expected a positive byte budget and a smaller manifest reserve")
    if type(config.get("requireAllFirstQuestions", False)) is not bool:
        raise ValueError("requireAllFirstQuestions must be a boolean")
    if candidates.get("maxBundleBytes") != maximum or candidates.get("bundledManifestReserveBytes") != reserve:
        raise ValueError("Candidate and selection budgets disagree")
    baseline_path = within(PROJECT, PROJECT / config["baselineManifestPath"])
    baseline = read_json(baseline_path)
    if baseline.get("modelVersion") != candidates.get("modelVersion"):
        raise ValueError("Baseline and candidates use different models")
    baseline_entries, candidate_entries = entries_from(baseline), entries_from(candidates)
    baseline_keys = keys(candidates.get("baselineKeys"), "baseline keys")
    mandatory = keys(candidates.get("mandatoryKeys"), "mandatory keys")
    first = keys(candidates.get("firstQuestionKeys"), "first-question keys")
    if len(baseline_keys) != 438 or baseline_keys != set(baseline_entries):
        raise ValueError("The exact original 438 baseline keys must be preserved")
    if len(mandatory) != 21 or mandatory != keys(config.get("mandatoryAssessmentKeys"), "configured mandatory keys"):
        raise ValueError("Expected matching 21 mandatory assessment keys")
    if len(first) != 159 or not (mandatory | first).issubset(candidate_entries):
        raise ValueError("Expected 159 first-question keys and all mandatory keys in candidates")
    if baseline_keys & mandatory:
        raise ValueError("Unexpected overlap between fixed baseline and mandatory assessment keys")
    snapshot = read_json(WORK / "bundle-before.json")
    original = {item["name"][:-4].upper(): item for item in snapshot
                if item["name"].lower().endswith(".wav") and KEY.fullmatch(item["name"][:-4].upper())}
    if set(original) != baseline_keys:
        raise ValueError("Original WAV hash snapshot does not match the 438 baseline keys")
    return config, candidates, baseline_entries, candidate_entries, baseline_keys, mandatory, first, original


def check_baseline(baseline_keys, original, sizes):
    failed = []
    for key in sorted(baseline_keys):
        path = BUNDLE / (key + ".wav")
        item = original[key]
        if sizes.get(key) != item["length"] or digest(path) != item["hash"].upper():
            failed.append(key)
    if failed:
        raise ValueError("Original baseline missing, invalid, or changed: " + ", ".join(failed))


def summarize(report, chosen, sizes, baseline_keys, mandatory, first, candidate_entries, reserve):
    report.update(selectedCount=len(chosen), baselineCount=len(baseline_keys),
                  selectedAssessmentCount=len(chosen - baseline_keys),
                  mandatorySelected=len(chosen & mandatory), firstQuestionSelected=len(chosen & first),
                  firstQuestionTotal=len(first), all159FirstQuestionsIncluded=first.issubset(chosen),
                  wavBytes=sum(sizes[key] for key in chosen),
                  baselineWavBytes=sum(sizes[key] for key in baseline_keys),
                  manifestReserveBytes=reserve,
                  assessmentLineCounts=dict(Counter(candidate_entries[key].get("lineId", "") for key in chosen - baseline_keys)))
    report["reservedPayloadBytes"] = report["wavBytes"] + reserve
    report["availableBytesAfterReserve"] = report["maxBundleBytes"] - report["reservedPayloadBytes"]
    by_variant, by_room = {}, {}
    catalog = read_json(PROJECT / "Tools/OfflineTts/PrebakeManifest.json")
    for source in catalog.get("assessmentSources", []):
        if source.get("lineId") != "line:tts_choice_question":
            continue
        source_keys = {key.upper() for key in source.get("keys", [])} & first
        if source_keys:
            by_variant.setdefault(str(source["variantIndex"]), set()).update(source_keys)
            by_room.setdefault(source.get("roomId", source.get("scene", "")), set()).update(source_keys)
    report["firstQuestionCoverageByVariant"] = {name: dict(selected=len(group & chosen), total=len(group)) for name, group in sorted(by_variant.items())}
    report["firstQuestionCoverageByRoom"] = {name: dict(selected=len(group & chosen), total=len(group)) for name, group in sorted(by_room.items())}


def select(config, candidates, baseline_entries, candidate_entries, baseline_keys, mandatory, first, original, report, apply):
    all_entries = dict(baseline_entries)
    all_entries.update(candidate_entries)
    sizes = {key: size for key in all_entries if (size := wav_size(key)) is not None}
    report.update(availableCandidates=len(set(sizes) & set(candidate_entries)),
                  missingBaseline=sorted(baseline_keys - sizes.keys()),
                  missingMandatory=sorted(mandatory - sizes.keys()),
                  missingFirstQuestions=sorted(first - sizes.keys()))
    if report["missingBaseline"] or report["missingMandatory"]:
        raise ValueError("Cannot select before all baseline and mandatory audio is valid; "
                         + str(len(report["missingBaseline"])) + " baseline and "
                         + str(len(report["missingMandatory"])) + " mandatory recordings missing/invalid")
    check_baseline(baseline_keys, original, sizes)
    ceiling = config["maxBundleBytes"] - config["bundledManifestReserveBytes"]
    require_first = config.get("requireAllFirstQuestions", False)
    if require_first and report["missingFirstQuestions"]:
        raise ValueError("All first questions are required; restore or bake the missing recordings before selecting")
    chosen = baseline_keys | mandatory | (first if require_first else set())
    consumed = sum(sizes[key] for key in chosen)
    if consumed > ceiling:
        raise ValueError("Required audio exceeds the configured budget; increase maxBundleBytes without dropping required questions")
    excluded = []
    # Candidate file order distributes questions across rooms and puts base variants first.
    # Full-first-question mode deliberately selects only the requested question
    # set and mandatory regressions; a larger budget must not pull in the full bank.
    priority = [] if require_first else [key for key in candidate_entries if key in first]
    if not require_first:
        priority += [key for key in candidate_entries if key not in first]
    for key in priority:
        if key in chosen or key not in sizes:
            continue
        if consumed + sizes[key] <= ceiling:
            chosen.add(key)
            consumed += sizes[key]
        else:
            excluded.append(key)
    summarize(report, chosen, sizes, baseline_keys, mandatory, first, candidate_entries, config["bundledManifestReserveBytes"])
    report.update(excludedByBudget=excluded, excludedFirstQuestions=sorted(first - chosen),
                  selectedAssessmentKeys=sorted(chosen - baseline_keys),
                  readyToApply=not report["missingFirstQuestions"])
    payload = compact_manifest(candidates["modelVersion"], {key: all_entries[key] for key in chosen})
    report.update(projectedManifestBytes=len(payload), projectedPayloadBytes=consumed + len(payload))
    if len(payload) > config["bundledManifestReserveBytes"]:
        raise ValueError("Compact bundle manifest exceeds its reserve")
    if apply:
        require_idle()
        if not report["readyToApply"]:
            raise ValueError("Focused first-question bake is incomplete; selection was not changed")
        config["selectedAssessmentKeys"] = report["selectedAssessmentKeys"]
        atomic_json(CONFIG, config)
        report["status"] = "applied"
    else:
        report["status"] = "dry-run"


def archive(config, candidates, baseline_entries, candidate_entries, baseline_keys, mandatory, first, original, report):
    require_idle()
    selection = keys(config.get("selectedAssessmentKeys"), "selected assessment keys")
    if not mandatory.issubset(selection) or not selection.issubset(candidate_entries):
        raise ValueError("Selection is incomplete or contains non-assessment keys")
    if config.get("requireAllFirstQuestions", False) and not first.issubset(selection):
        raise ValueError("The final selection must include every first-question recording")
    chosen = baseline_keys | selection
    final = read_json(FINAL)
    final_entries = entries_from(final)
    if set(final_entries) != chosen or final.get("modelVersion") != candidates["modelVersion"]:
        raise ValueError("Run Unity FinalizeBudgeted() after applying selection; final manifest differs")
    sizes = {key: size for key in chosen if (size := wav_size(key)) is not None}
    if set(sizes) != chosen:
        raise ValueError("Selected final audio is missing, invalid, or silent")
    check_baseline(baseline_keys, original, sizes)
    summarize(report, chosen, sizes, baseline_keys, mandatory, first, candidate_entries, config["bundledManifestReserveBytes"])
    payload = compact_manifest(final["modelVersion"], final_entries)
    if len(payload) > config["bundledManifestReserveBytes"] or report["reservedPayloadBytes"] > config["maxBundleBytes"]:
        raise ValueError("Final WAVs/compact manifest exceed the approved byte budget")
    catalog = read_json(PROJECT / "Tools/OfflineTts/PrebakeManifest.json")
    known = set(entries_from(catalog)) | set(candidate_entries) | baseline_keys
    existing, extras = set(), []
    for path in BUNDLE.iterdir():
        owned_file(path, BUNDLE)
        if not path.is_file():
            raise ValueError("Unexpected directory in bundle: " + str(path))
        if path.suffix.lower() == ".wav":
            key = path.stem.upper()
            if not KEY.fullmatch(key) or key not in known:
                raise ValueError("Refusing to archive an unrecognized WAV: " + str(path))
            if key in existing:
                raise ValueError("Duplicate case-insensitive WAV key: " + key)
            existing.add(key)
            if key not in chosen:
                extras.append(path)
        elif path.name != "manifest.json" and path.suffix.lower() != ".meta":
            raise ValueError("Unexpected non-audio payload in bundle: " + str(path))
    if not chosen.issubset(existing):
        raise ValueError("Selected WAV disappeared during archive preflight")
    destination = within(PROJECT, WORK / "UnselectedAudio" / uuid.uuid4().hex)
    destination.mkdir(parents=True, exist_ok=False)
    plan = []
    for path in sorted(extras):
        for source in (path, path.with_name(path.name + ".meta")):
            if not source.exists():
                continue
            source = owned_file(source, BUNDLE)
            target = owned_file(destination / source.name, destination)
            if target.exists():
                raise ValueError("Archive destination already exists")
            plan.append(dict(source=str(source), destination=str(target), bytes=source.stat().st_size, sha256=digest(source)))
    archive_report = dict(status="prepared", created=now(), files=plan, selectedKeys=sorted(chosen))
    atomic_json(destination / "archive.json", archive_report)
    report.update(archiveDirectory=str(destination), extraWavCount=len(extras), archivedFiles=0)
    try:
        with (destination / "moves.jsonl").open("a", encoding="utf-8") as journal:
            for item in plan:
                source, target = Path(item["source"]), Path(item["destination"])
                if digest(source) != item["sha256"]:
                    raise ValueError("Extra audio changed during archive: " + str(source))
                source.rename(target)  # Same-volume individual move; never recursive or destructive.
                journal.write(json.dumps(item, ensure_ascii=False) + "\n")
                journal.flush()
                report["archivedFiles"] += 1
        atomic_bytes(BUNDLE / "manifest.json", payload)
        actual_keys = {path.stem.upper() for path in BUNDLE.glob("*.wav")}
        if actual_keys != chosen:
            raise ValueError("Final WAV inventory differs from the selection")
        check_baseline(baseline_keys, original, {key: wav_size(key) for key in baseline_keys})
        actual_bytes = sum(path.stat().st_size for path in BUNDLE.iterdir() if not path.name.endswith(".meta"))
        if actual_bytes > config["maxBundleBytes"]:
            raise ValueError("Final physical payload exceeds budget")
        report.update(status="archived", finalWavCount=len(actual_keys), manifestBytes=len(payload),
                      actualPayloadBytes=actual_bytes, baselineHashesPreserved=True)
        archive_report.update(status="complete", finished=now(), actualPayloadBytes=actual_bytes)
    except BaseException as error:
        archive_report.update(status="interrupted", error=str(error), finished=now())
        raise
    finally:
        atomic_json(destination / "archive.json", archive_report)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--dry-run", action="store_true", help="Validate and report a selection; change no Assets/config files")
    mode.add_argument("--apply", action="store_true", help="Atomically write selectedAssessmentKeys after focused baking completes")
    mode.add_argument("--archive-final", action="store_true", help="After Unity FinalizeBudgeted, archive unselected WAVs/.meta and write compact bundle manifest")
    args = parser.parse_args()
    operation = "archive-final" if args.archive_final else "apply" if args.apply else "dry-run"
    report = dict(operation=operation, started=now())
    try:
        with (nullcontext() if args.dry_run else bundle_lock(PROJECT)):
            contract = load_contract()
            report.update(maxBundleBytes=contract[0]["maxBundleBytes"],
                          requireAllFirstQuestions=contract[0].get("requireAllFirstQuestions", False))
            if args.archive_final:
                archive(*contract, report)
            else:
                select(*contract, report, apply=args.apply)
        code = 0
    except Exception as error:
        report.update(status="failed", error=f"{type(error).__name__}: {error}")
        code = 1
    report["finished"] = now()
    report_path = WORK / ("selection-" + operation + ".json")
    atomic_json(report_path, report)
    summary = {key: value for key, value in report.items() if key not in {"selectedAssessmentKeys", "excludedByBudget", "excludedFirstQuestions"}}
    summary["auditReport"] = str(report_path)
    print(json.dumps(summary, ensure_ascii=True, indent=2), flush=True)
    return code


if __name__ == "__main__":
    raise SystemExit(main())
