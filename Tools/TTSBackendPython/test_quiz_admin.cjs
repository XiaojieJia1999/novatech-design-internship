// Exercise the real editor's feedback fields and type switches without network access.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const test = require('node:test');

class Element {
  constructor(tag) { this.tagName = tag; this.children = []; this.textContent = ''; }
  append(...children) { this.children.push(...children); }
  prepend(...children) { this.children.unshift(...children); }
  replaceChildren(...children) { this.children = children; }
}

function editor() {
  const nodes = new Map();
  const context = vm.createContext({
    document: {
      createElement: tag => new Element(tag),
      getElementById: id => {
        if (!nodes.has(id)) nodes.set(id, new Element('div'));
        return nodes.get(id);
      },
    },
    window: {addEventListener() {}, confirm: () => true},
    fetch: async () => { throw new Error('Network disabled in editor test'); },
    setTimeout: () => 0, clearTimeout() {}, structuredClone,
  });
  vm.runInContext(fs.readFileSync(path.join(__dirname, 'quiz_admin/admin.js'), 'utf8'), context);
  vm.runInContext(`state.pack={setId:'test',roomId:'iot',title:'Test',status:'draft',revision:1,steps:[],validationErrors:[]};
    state.rooms=[{roomId:'iot',name:'IoT',teachingTaskIds:['test_task']}];`, context);
  return {context, nodes};
}

function find(element, predicate) {
  if (predicate(element)) return element;
  for (const child of element.children) { const found = find(child, predicate); if (found) return found; }
}

test('each panel type exposes an editable bounded explanation and choice keeps its existing form', () => {
  const {context} = editor();
  for (const kind of ['hotspot', 'sequence', 'assembly', 'multiple_choice']) {
    context.kindUnderTest = kind;
    const step = vm.runInContext(`({type:kindUnderTest,[payloadNames[kindUnderTest]]:{...newPayload(kindUnderTest),taskId:'test_task',pointValue:3,coachYarnNode:''}})`, context);
    context.stepUnderTest = step;
    vm.runInContext('state.pack.steps=[stepUnderTest]', context);
    const tree = context.renderQuestion(step, 0, true, true);
    const label = find(tree, el => el.textContent === 'Mentor explanation (required)');
    if (kind === 'multiple_choice') { assert.equal(label, undefined); continue; }
    const textarea = find(label, el => el.tagName === 'textarea');
    assert.equal(textarea.disabled, false);
    assert.equal(textarea.required, true);
    assert.equal(textarea.maxLength, 150);
    const hint = find(label, el => el.tagName === 'span');
    assert.match(hint.textContent, /150 characters including spaces and punctuation/);
    assert.match(hint.textContent, /mentor name is added separately/);
    textarea.value = 'The controller uses the sensor measurement to choose an actuator command.';
    textarea.oninput();
    assert.equal(step[vm.runInContext('payloadNames[kindUnderTest]', context)].explanation, textarea.value);
    const published = context.renderQuestion(step, 0, false, true);
    assert.equal(find(find(published, el => el.textContent === 'Mentor explanation (required)'), el => el.tagName === 'textarea').disabled, true);
  }
});

test('explanation cap agrees across browser, server and Unity without truncating existing drafts', () => {
  const {context} = editor();
  const cap = vm.runInContext('EXPLANATION_MAX_LENGTH', context);
  const contract = fs.readFileSync(path.join(__dirname, 'quiz_contract.py'), 'utf8');
  const client = fs.readFileSync(path.join(__dirname, '../../Assets/Scripts/Training/ConceptLearning/Data/RemoteQuizClient.cs'), 'utf8');
  assert.equal(cap, Number(contract.match(/EXPLANATION_MAX_LENGTH = (\d+)/)[1]));
  assert.equal(cap, Number(client.match(/ExplanationMaxLength = (\d+)/)[1]));
  const step = vm.runInContext(`({type:'sequence',sequenceTask:{...newPayload('sequence'),taskId:'test_task',pointValue:3,coachYarnNode:''}})`, context);
  step.sequenceTask.explanation = 'x'.repeat(cap - 1) + '😀';
  const original = step.sequenceTask.explanation;
  const tree = context.renderQuestion(step, 0, true, true);
  const textarea = find(find(tree, el => el.textContent === 'Mentor explanation (required)'), el => el.tagName === 'textarea');
  assert.equal(original.length, cap + 1);
  assert.equal(textarea.maxLength, cap);
  assert.equal(textarea.value, original);
  assert.equal(step.sequenceTask.explanation, original);
});

test('type switching retains bindings, starts explanation empty and restores the edited explanation', () => {
  const {context, nodes} = editor();
  const step = vm.runInContext(`({type:'hotspot',hotspotTask:{...newPayload('hotspot'),taskId:'test_task',pointValue:3,coachYarnNode:'Coach',explanation:'The sensor provides the measurement because it observes the physical state.'}})`, context);
  context.stepUnderTest = step;
  vm.runInContext('state.pack.steps=[stepUnderTest]', context);
  let tree = context.renderQuestion(step, 0, true, true);
  let select = find(tree, el => el.tagName === 'select');
  select.value = 'sequence'; select.onchange();
  assert.equal(step.type, 'sequence');
  assert.equal(step.sequenceTask.explanation, '');
  assert.equal(step.sequenceTask.taskId, 'test_task');
  assert.equal(step.sequenceTask.pointValue, 3);
  assert.equal(step.sequenceTask.coachYarnNode, 'Coach');
  tree = nodes.get('questions');
  select = find(tree, el => el.tagName === 'select');
  select.value = 'hotspot'; select.onchange();
  assert.equal(step.hotspotTask.explanation, 'The sensor provides the measurement because it observes the physical state.');
});

function choiceFixture(context) {
  const step = vm.runInContext(`({type:'multiple_choice',choiceTask:{...newPayload('multiple_choice'),taskId:'test_task',pointValue:3,coachYarnNode:''}})`, context);
  context.stepUnderTest = step;
  vm.runInContext('state.pack.steps=[stepUnderTest]', context);
  step.choiceTask.correctFeedback = 'Correct. The controller processes the measurement.';
  step.choiceTask.options.forEach((option, index) => { option.label = 'Answer ' + index; });
  return step;
}

test('correct-option feedback is visible, editable in drafts and preserved through JSON round trips', () => {
  const {context} = editor();
  const step = choiceFixture(context);
  assert.equal(step.choiceTask.options[0].feedback, 'correct option');
  for (const option of step.choiceTask.options) {
    step.choiceTask.correctOptionId = option.optionId;
    option.feedback = 'Existing option-specific text';
    const before = JSON.stringify(step);
    const tree = context.renderQuestion(step, 0, true, true);
    const label = find(tree, el => el.textContent === 'Correct-option feedback (not displayed in the game)');
    const textarea = find(label, el => el.tagName === 'textarea');
    assert.equal(textarea.value, 'Existing option-specific text');
    assert.equal(textarea.disabled, false);
    assert.match(find(label, el => el.tagName === 'span').textContent, /not displayed in the game/);
    assert.equal(JSON.stringify(step), before, 'Rendering must not rewrite existing JSON');
    textarea.value = 'Reviewed existing feedback';
    textarea.oninput();
    const saved = JSON.parse(JSON.stringify(step));
    assert.equal(saved.choiceTask.options.find(o => o.optionId === option.optionId).feedback, textarea.value);
    assert.equal(saved.choiceTask.correctFeedback, 'Correct. The controller processes the measurement.');
    const published = context.renderQuestion(step, 0, false, true);
    assert.equal(find(find(published, el => el.textContent === 'Correct-option feedback (not displayed in the game)'), el => el.tagName === 'textarea').disabled, true);
  }
});

test('changing the correct answer clears only automatic markers and preserves authored option feedback', () => {
  const {context, nodes} = editor();
  for (const previousFeedback of ['correct option', '  correct option  ', 'Correct answer.', 'Authored feedback to preserve']) {
    const step = choiceFixture(context);
    step.choiceTask.options[0].feedback = previousFeedback;
    step.choiceTask.options[1].feedback = 'Existing wrong-option hint';
    const tree = context.renderQuestion(step, 0, true, true);
    const select = find(find(tree, el => el.tagName === 'label' && el.textContent === 'Correct option'), el => el.tagName === 'select');
    select.value = 'B'; select.onchange();
    assert.equal(step.choiceTask.correctOptionId, 'B');
    assert.equal(step.choiceTask.options[0].feedback, previousFeedback.startsWith('Authored') ? previousFeedback : '');
    assert.equal(step.choiceTask.options[1].feedback, 'Existing wrong-option hint');
    const label = find(nodes.get('questions'), el => el.textContent === 'Correct-option feedback (not displayed in the game)');
    assert.equal(find(label, el => el.tagName === 'textarea').value, 'Existing wrong-option hint');
  }
});
