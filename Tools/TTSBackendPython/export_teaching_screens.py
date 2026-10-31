"""Read the editable teaching pages used by Yarn without loading or changing Unity.

This deliberately parses only Unity's serialized object records and text scalars,
not arbitrary YAML. Relationships are reconstructed before text is exported, so
the file's arbitrary object order cannot detach table values from their headers.
"""
import re
from collections import defaultdict
from pathlib import Path


def _fold_lines(value):
    """YAML flow scalars fold a line break, but preserve empty lines."""
    value = value.replace('\r\n', '\n').replace('\r', '\n')
    value = re.sub(r'\n[ \t]+', '\n', value)
    return re.sub(r'\n+', lambda m: ' ' if len(m[0]) == 1 else '\n' * (len(m[0]) - 1), value)


def _scalar(record, name):
    match = re.search(r'^  ' + re.escape(name) + r':(?: (.*))?$', record, re.M)
    if not match:
        return ''
    value = match[1] or ''
    remainder = record[match.end():]
    continuation = re.match(r'(?:\n(?:[ \t]{4,}[^\n]*|[ \t]*$))*', remainder, re.M)
    value += continuation[0] if continuation else ''
    value = value.rstrip()
    if not value:
        return ''
    if value[0] in '|>':
        raise ValueError(f'Unsupported block scalar for {name}; export its Unity text explicitly')
    if value.startswith("'"):
        if not value.endswith("'"):
            raise ValueError(f'Unterminated quoted {name}')
        return _fold_lines(value[1:-1]).replace("''", "'")
    if value.startswith('"'):
        if not value.endswith('"'):
            raise ValueError(f'Unterminated quoted {name}')
        value = re.sub(r'\\\n[ \t]*', '', value[1:-1])
        value = _fold_lines(value)
        escapes = {'0': '\0', 'a': '\a', 'b': '\b', 't': '\t', 'n': '\n',
                   'v': '\v', 'f': '\f', 'r': '\r', 'e': '\x1b', ' ': ' ',
                   '"': '"', '/': '/', '\\': '\\', 'N': '\x85', '_': '\xa0',
                   'L': '\u2028', 'P': '\u2029'}
        def unescape(match):
            token = match[1]
            if token[0] in ('x', 'u', 'U'):
                length = {'x': 2, 'u': 4, 'U': 8}[token[0]]
                if len(token[1:]) != length:
                    raise ValueError(f'Invalid Unity text escape: {token}')
                return chr(int(token[1:], 16))
            if token not in escapes:
                raise ValueError(f'Unsupported Unity text escape: {token}')
            return escapes[token]
        return re.sub(r'\\(x[0-9a-fA-F]{2}|u[0-9a-fA-F]{4}|U[0-9a-fA-F]{8}|.)', unescape, value)
    return _fold_lines(value)


def _reference(record, name):
    match = re.search(r'^  ' + re.escape(name) + r': \{fileID: (-?\d+)', record, re.M)
    return match[1] if match else '0'


def _clean(value):
    # TMP presentation markup is not teaching content. Keep mathematical < and >.
    value = re.sub(r'</?(?:b|i|u|s|color|size|font|align|voffset|sup|sub|nobr|mark)(?:=[^>]*)?>', '', value, flags=re.I)
    return value.strip()


def _natural(value):
    return tuple((0, int(part)) if part.isdigit() else (1, part.lower())
                 for part in re.split(r'(\d+)', value))


def render_teaching_screen(path):
    source = Path(path).read_text(encoding='utf-8-sig')
    records = [(match[1], match[2]) for match in re.finditer(
        r'^--- !u!\d+ &(-?\d+)(?: stripped)?\s*\n(.*?)(?=^--- !u!|\Z)', source, re.M | re.S)]
    objects, transforms, transform_by_object, text_records = {}, {}, {}, []
    runtime_text_ids = set()
    for object_id, record in records:
        kind = record.split(':', 1)[0]
        if kind == 'GameObject':
            objects[object_id] = {'name': _scalar(record, 'm_Name'),
                                  'active': _scalar(record, 'm_IsActive') != '0'}
        elif kind in ('RectTransform', 'Transform'):
            game_object = _reference(record, 'm_GameObject')
            transforms[object_id] = (game_object, _reference(record, 'm_Father'))
            transform_by_object[game_object] = object_id
        elif kind == 'MonoBehaviour':
            for field in ('speakerNameText', 'dialogueLineText'):
                runtime_text_ids.add(_reference(record, field))
            if re.search(r'^  m_text:', record, re.M):
                text_records.append((object_id, _reference(record, 'm_GameObject'), record))

    def object_path(game_object):
        parts, visited = [], set()
        while game_object != '0':
            if game_object in visited or game_object not in objects:
                raise ValueError(f'{path}: broken teaching text hierarchy at {game_object}')
            visited.add(game_object)
            obj = objects[game_object]
            if not obj['active']:
                return None
            parts.append(obj['name'])
            transform = transforms.get(transform_by_object.get(game_object, ''))
            if not transform:
                raise ValueError(f'{path}: teaching object has no transform: {game_object}')
            parent = transform[1]
            if parent == '0':
                break
            if parent not in transforms:
                raise ValueError(f'{path}: teaching object has unknown parent: {parent}')
            game_object = transforms[parent][0]
        return list(reversed(parts))

    text_items = []
    for component_id, game_object, record in text_records:
        if component_id in runtime_text_ids or _scalar(record, 'm_Enabled') == '0':
            continue
        parts = object_path(game_object)
        if parts is None or any(re.search(r'(?:Hide|Show|Close|Back|Next)Button', part, re.I) for part in parts):
            continue
        text = _clean(_scalar(record, 'm_text'))
        if not text or text.lower() in {'hide', 'show', 'close', 'back', 'next'}:
            continue
        text_items.append((parts, text))
    if not text_items:
        return ('This page uses a visual diagram without exported text. Use its teaching '
                'dialogue as evidence; do not infer additional facts from the page name.')

    tables = defaultdict(lambda: {'headers': defaultdict(list), 'rows': defaultdict(lambda: defaultdict(list))})
    other = []
    for parts, text in text_items:
        for index, part in enumerate(parts):
            header = re.fullmatch(r'Header_(\d+)', part)
            cell = re.fullmatch(r'Row_(\d+)_Cell_(\d+)', part)
            if not header and not cell:
                continue
            table = tables['/'.join(parts[:index])]
            if header:
                table['headers'][int(header[1])].append(text)
            else:
                table['rows'][int(cell[1])][int(cell[2])].append(text)
            break
        else:
            other.append(('/'.join(parts[1:] or parts), text))

    lines = [f'{name}: {text}' for name, text in sorted(other, key=lambda item: _natural(item[0]))]
    for name, table in sorted(tables.items(), key=lambda item: _natural(item[0])):
        lines.append(f'Table ({name}):')
        columns = sorted(set(table['headers']) | {column for row in table['rows'].values() for column in row})
        headers = {column: ' / '.join(table['headers'].get(column, [])) or f'Column {column + 1}' for column in columns}
        lines.append('Columns: ' + ' | '.join(headers[column].replace('\n', ' ') for column in columns))
        for row_number, row in sorted(table['rows'].items()):
            cells = [f"{headers[column].replace(chr(10), ' ')} = {' / '.join(row.get(column, [])).replace(chr(10), ' ')}"
                     for column in columns]
            lines.append(f'Row {row_number + 1}: ' + ' | '.join(cells))
    return '\n'.join(lines)


def load_teaching_screens(root, step_ids=None):
    """Return referenced full-screen page text, failing on missing/duplicate pages."""
    folder = Path(root) / 'Assets/Resources/Training/TeachingScreens'
    candidates = defaultdict(list)
    for path in folder.rglob('*.prefab'):
        candidates[path.stem].append(path)
    wanted = sorted(set(step_ids) if step_ids is not None else candidates)
    result = {}
    for step_id in wanted:
        paths = candidates.get(step_id, [])
        if not paths:
            raise ValueError(f'Missing teaching screen prefab for TeachFullScreenStep {step_id}')
        if len(paths) != 1:
            raise ValueError(f'Ambiguous teaching screen prefab for {step_id}: {paths}')
        source = paths[0].read_text(encoding='utf-8-sig')
        declared = re.findall(r'^  stepId: (.+)$', source, re.M)
        if declared != [step_id]:
            raise ValueError(f'{paths[0]}: TeachingFullScreenPage.stepId does not match {step_id}')
        result[step_id] = render_teaching_screen(paths[0])
    return result
