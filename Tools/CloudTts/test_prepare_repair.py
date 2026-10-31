import unittest

import prepare_repair as repair
import verify_repair as verify
import test_warm_cache as fixtures


class RepairTests(unittest.TestCase):
    setUp = fixtures.WarmCacheTests.setUp
    entry = fixtures.WarmCacheTests.entry
    plan = fixtures.WarmCacheTests.plan

    def test_repair_contains_only_missing_text_and_preserves_existing_bytes(self):
        original = {"entries": [self.entry(), self.entry(text="Missing."), self.entry(text="Another.")]}
        path = self.cache / (self.plan()[0]["key"] + ".wav")
        path.write_bytes(fixtures.wav_bytes())
        manifest, baseline, missing = repair.prepare(fixtures.backend, original, "gpt-realtime-2.1-mini")
        self.assertEqual(["Missing.", "Another."], [entry["text"] for entry in manifest["entries"]])
        self.assertEqual(1, len(baseline))
        self.assertEqual(2, len(missing))
        self.assertEqual(fixtures.wav_bytes(), path.read_bytes())
        self.assertEqual(3, len(original["entries"]))

    def test_invalid_existing_audio_is_never_replaced(self):
        entry = self.plan()[0]
        from pathlib import Path
        Path(entry["path"]).write_bytes(b"bad")
        with self.assertRaises(ValueError):
            repair.prepare(fixtures.backend, {"entries": [self.entry()]}, "gpt-realtime-2.1-mini")
        self.assertEqual(b"bad", Path(entry["path"]).read_bytes())

    def test_probe_is_bounded_and_covers_speakers_before_long_text(self):
        entries = [self.entry(text="First."), self.entry(text="x" * 100), self.entry(speaker="Noah")]
        selected = repair.select_probe(entries, 2)
        self.assertEqual(["Alex", "Noah"], [entry["speaker"] for entry in selected])

    def test_baseline_verification_detects_modified_and_missing_audio(self):
        from pathlib import Path
        entry = self.plan()[0]
        path = Path(entry["path"])
        path.write_bytes(fixtures.wav_bytes())
        baseline = {entry["key"]: repair.warm.sha256(path)}
        self.assertEqual([], verify.check_baseline(self.cache, baseline))
        path.write_bytes(b"changed")
        self.assertEqual([entry["key"]], verify.check_baseline(self.cache, baseline))
        path.unlink()
        self.assertEqual([entry["key"]], verify.check_baseline(self.cache, baseline))

    def test_baseline_rejects_paths_instead_of_hash_keys(self):
        with self.assertRaises(ValueError):
            verify.check_baseline(self.cache, {"../other": "anything"})


if __name__ == "__main__":
    unittest.main()
