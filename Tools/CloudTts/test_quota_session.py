import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import quota_session as quota


class QuotaSessionTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory(prefix="quota-session-test-")
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        for name, filename in (("ENVIRONMENT", "quota.env"), ("DROPIN", "quota.conf"), ("RECORD", "session.json")):
            setting = patch.object(quota, name, self.root / filename)
            setting.start()
            self.addCleanup(setting.stop)
        for name in ("command", "healthy"):
            setting = patch.object(quota, name)
            setattr(self, name, setting.start())
            self.addCleanup(setting.stop)
        setting = patch.object(quota, "live_limit", return_value=quota.BASE_LIMIT)
        self.limit = setting.start()
        self.addCleanup(setting.stop)
        setting = patch.object(quota.time, "sleep")
        setting.start()
        self.addCleanup(setting.stop)

    def test_apply_verifies_both_limits_and_records_active(self):
        self.limit.side_effect = [100000, 600000]
        quota.apply_limit()
        self.assertEqual(quota.ENV_CONTENT, quota.ENVIRONMENT.read_text())
        self.assertEqual(quota.DROPIN_CONTENT, quota.DROPIN.read_text())
        self.assertEqual("active", json.loads(quota.RECORD.read_text())["status"])
        self.command.assert_any_call("systemctl", "restart", "novatech-tts")

    def test_refuses_to_overwrite_an_existing_override(self):
        quota.ENVIRONMENT.write_text("existing")
        with self.assertRaises(RuntimeError):
            quota.apply_limit()
        self.command.assert_not_called()
        self.assertEqual("existing", quota.ENVIRONMENT.read_text())

    def test_refuses_unexpected_original_quota(self):
        self.limit.return_value = 200000
        with self.assertRaises(RuntimeError):
            quota.apply_limit()
        self.assertFalse(quota.DROPIN.exists())
        self.command.assert_not_called()

    def test_restore_removes_only_temporary_files_and_is_idempotent(self):
        quota.ENVIRONMENT.write_text(quota.ENV_CONTENT)
        quota.DROPIN.write_text(quota.DROPIN_CONTENT)
        unrelated = self.root / "permanent.env"
        unrelated.write_text("unchanged")
        quota.restore()
        self.assertFalse(quota.ENVIRONMENT.exists())
        self.assertFalse(quota.DROPIN.exists())
        self.assertEqual("unchanged", unrelated.read_text())
        self.assertEqual("restored", json.loads(quota.RECORD.read_text())["status"])
        self.command.reset_mock()
        quota.restore()
        self.command.assert_not_called()

    def test_partial_apply_is_restored(self):
        quota.ENVIRONMENT.write_text(quota.ENV_CONTENT)
        quota.record("applying")
        quota.restore()
        self.assertFalse(quota.ENVIRONMENT.exists())
        self.assertEqual("restored", json.loads(quota.RECORD.read_text())["status"])

    def test_restore_refuses_unrelated_modified_override(self):
        quota.DROPIN.write_text("manually changed")
        with self.assertRaises(RuntimeError):
            quota.restore()
        self.assertEqual("manually changed", quota.DROPIN.read_text())
        self.command.assert_not_called()

    def test_failed_restart_is_retried_even_after_override_removal(self):
        quota.ENVIRONMENT.write_text(quota.ENV_CONTENT)
        self.healthy.side_effect = [RuntimeError("temporary"), None]
        quota.restore()
        self.assertEqual(2, self.healthy.call_count)
        self.assertEqual("restored", json.loads(quota.RECORD.read_text())["status"])

    def test_unverified_restoration_is_not_reported_as_success(self):
        quota.ENVIRONMENT.write_text(quota.ENV_CONTENT)
        self.limit.return_value = 600000
        with self.assertRaises(RuntimeError):
            quota.restore()
        self.assertFalse(quota.ENVIRONMENT.exists())
        self.assertEqual("restore-failed", json.loads(quota.RECORD.read_text())["status"])
        self.limit.return_value = 100000
        quota.restore()
        self.assertEqual("restored", json.loads(quota.RECORD.read_text())["status"])


if __name__ == "__main__":
    unittest.main()
