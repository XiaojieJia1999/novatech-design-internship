import re
import tempfile
import unittest
from pathlib import Path

from export_teaching_screens import _scalar, load_teaching_screens, render_teaching_screen


def object_records(number, name, parent=0, text=None, active=1):
    parts = [f'''--- !u!1 &{number}
GameObject:
  m_Name: {name}
  m_IsActive: {active}
--- !u!224 &{number + 1000}
RectTransform:
  m_GameObject: {{fileID: {number}}}
  m_Father: {{fileID: {parent + 1000 if parent else 0}}}
''']
    if text is not None:
        parts.append(f'''--- !u!114 &{number + 2000}
MonoBehaviour:
  m_GameObject: {{fileID: {number}}}
  m_Enabled: 1
  m_text: {text}
''')
    return ''.join(parts)


class TeachingScreenExportTests(unittest.TestCase):
    def test_text_scalars_preserve_unicode_quotes_newlines_and_yaml_folding(self):
        self.assertEqual(_scalar('  m_text: "Range: -200 to 600 \\xB0C\\nStable"\n  next: 1', 'm_text'),
                         'Range: -200 to 600 °C\nStable')
        self.assertEqual(_scalar("  m_text: 'Resistance\n    Temperature Detector'\n  next: 1", 'm_text'),
                         'Resistance Temperature Detector')
        self.assertEqual(_scalar("  m_text: 'sensor''s value'\n  next: 1", 'm_text'), "sensor's value")
        self.assertEqual(_scalar('  m_text: "A long \\\n    explanation"\n  next: 1', 'm_text'), 'A long explanation')
        with self.assertRaisesRegex(ValueError, 'Unsupported Unity text escape'):
            _scalar('  m_text: "bad\\q"\n', 'm_text')

    def test_shuffled_objects_preserve_header_and_cell_association(self):
        # Deliberately serialize values and headers in an unrelated order.
        records = [object_records(8, 'Text', 7, 'RTD range'),
                   object_records(5, 'Header_1', 2, 'RTD'),
                   object_records(3, 'Header_0', 2, 'Parameter'),
                   object_records(7, 'Row_0_Cell_1', 2),
                   object_records(6, 'Row_0_Cell_0', 2, 'Range'),
                   object_records(1, 'sensor'), object_records(2, 'EditableTable', 1)]
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / 'sensor.prefab'
            path.write_text(''.join(records), encoding='utf-8')
            text = render_teaching_screen(path)
        self.assertIn('Columns: Parameter | RTD', text)
        self.assertIn('Row 1: Parameter = Range | RTD = RTD range', text)

    def test_navigation_runtime_dialogue_and_inactive_ancestors_are_excluded(self):
        source = ''.join([object_records(1, 'page'), object_records(2, 'Title', 1, 'A lesson'),
                          object_records(3, 'HideButton', 1), object_records(4, 'Label', 3, 'Click here'),
                          object_records(5, 'Hidden', 1, active=0), object_records(6, 'Text', 5, 'Old facts'),
                          object_records(7, 'Dialogue', 1, 'Placeholder dialogue')])
        source += '--- !u!114 &9999\nMonoBehaviour:\n  dialogueLineText: {fileID: 2007}\n'
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / 'page.prefab'
            path.write_text(source, encoding='utf-8')
            self.assertEqual(render_teaching_screen(path), 'Title: A lesson')

    def test_missing_ambiguous_or_wrong_step_ids_fail_clearly(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            pages = root / 'Assets/Resources/Training/TeachingScreens'
            pages.mkdir(parents=True)
            with self.assertRaisesRegex(ValueError, 'Missing teaching screen'):
                load_teaching_screens(root, ['page'])
            (pages / 'page.prefab').write_text(object_records(1, 'page') +
                '--- !u!114 &2000\nMonoBehaviour:\n  stepId: wrong\n', encoding='utf-8')
            with self.assertRaisesRegex(ValueError, 'stepId does not match'):
                load_teaching_screens(root, ['page'])
            (pages / 'nested').mkdir()
            (pages / 'nested/page.prefab').write_text('', encoding='utf-8')
            with self.assertRaisesRegex(ValueError, 'Ambiguous teaching screen'):
                load_teaching_screens(root, ['page'])

    def test_image_only_page_is_explicit_about_missing_visual_facts(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / 'page.prefab'
            path.write_text(object_records(1, 'page'), encoding='utf-8')
            self.assertIn('do not infer additional facts', render_teaching_screen(path))

    def test_current_game_screens_resolve_and_sensor_table_keeps_units(self):
        root = Path(__file__).resolve().parents[2]
        yarn = root / 'Assets/Yarn/RoomMechantronics/StartEndNode.yarn'
        if not yarn.is_file():
            self.skipTest('Unity assets are available only during local curriculum export')
        screen_ids = re.findall(r'<<TeachFullScreenStep\s+([^\s>]+)', yarn.read_text(encoding='utf-8-sig'))
        screens = load_teaching_screens(root, screen_ids)
        self.assertEqual(set(screens), set(screen_ids))
        table = screens['sensor_temperature']
        self.assertIn('Thermocouple = Very wide range: -200 to 1,200 °C', table)
        self.assertIn('Resistance Temperature Detector = Wide range: -200 to 600 °C', table)
        self.assertIn('Thermistor = Limited range: -40 to 150 °C', table)
        self.assertIn('Parameter (common ranges) = Accuracy', table)
        self.assertIn('Resistance Temperature Detector = Very high accuracy: +/-0.1 to 0.5 °C', table)


if __name__ == '__main__':
    unittest.main()
