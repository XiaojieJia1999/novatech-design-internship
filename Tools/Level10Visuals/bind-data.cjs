#!/usr/bin/env node
// Offline authoring only. Gameplay reads the JSON and resource paths, never this script.
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const root = path.resolve(__dirname, '../..');
const target = path.join(root, 'Assets/Resources/ProductDesign/concept_test.json');
const data = JSON.parse(fs.readFileSync(target, 'utf8'));
const manifest = JSON.parse(fs.readFileSync(path.join(__dirname, 'manifest.json'), 'utf8'));
const visual = id => manifest.diagrams.find(d => d.id === id);
const baselinePath = path.join(__dirname, 'assessment-baseline.sha256');
function withoutVisuals(d) {
  const clone = JSON.parse(JSON.stringify(d));
  ['failureIntroVisualResourcePath','failureIntroVisualTitle','failureIntroVisualDescription','summaryVisualResourcePath','summaryVisualTitle','summaryVisualDescription'].forEach(k => delete clone[k]);
  for (const r of clone.requirements) {
    ['illustrationResourcePath','illustrationTitle','illustrationDescription','resultMetrics'].forEach(k => delete r[k]);
    for (const group of ['objectiveOptions','methodOptions','metricOptions','passCriteriaOptions']) for (const o of r[group]) delete o.shortLabel;
  }
  for (const s of clone.diagnosisSteps) for (const prefix of ['beforeSubmitVisual','afterSubmitVisual']) for (const suffix of ['ResourcePath','Title','Description']) delete s[prefix+suffix];
  return clone;
}
const hash = d => crypto.createHash('sha256').update(JSON.stringify(withoutVisuals(d))).digest('hex');
const before = hash(data);
if (!fs.existsSync(baselinePath)) fs.writeFileSync(baselinePath, before+'\n');
if (fs.readFileSync(baselinePath,'utf8').trim() !== before) throw Error('Assessment content differs from the visual-upgrade baseline. Review intentionally before rebinding.');
const short = {
  obj_peak_flow: 'Peak throughput + spacing',
  obj_status_visibility: 'Passenger status updates',
  obj_access_safety: 'Safe access + restart',
  obj_bottleneck_ranking: 'Weekly bottleneck ranking',
  obj_failure_warning: 'Advance failure warnings',
  obj_delay_guidance: 'Timely delay guidance',
  obj_custody_integrity: 'Complete, tamper-evident custody',
  obj_routing_accuracy: 'Correct baggage destinations',
  obj_manual_lift_reduction: 'Less heavy-bag manual lifting',
  obj_invalid_route_exception: 'Invalid-route exception handling',
  obj_fault_localization: 'Locate an existing fault',
  obj_flagged_isolation: 'Timely confirmed isolation',
  method_peak_flow_validation: 'Peak-load transfer + spacing test',
  method_checkpoint_latency: 'Checkpoint-to-screen timing',
  method_access_interlock_drill: 'Access + restart attempts',
  method_rolling_bottleneck_analysis: '30-day records + weekly ranking',
  method_failure_warning_holdout: 'New labeled warning-test data',
  method_delay_guidance_cases: 'Injected delay + guidance timing',
  method_routing_validation: '10,000-bag destination test',
  method_custody_tamper_audit: 'Field audit + changed records',
  method_heavy_bag_lift_comparison: 'Lifts with / without assistance',
  method_invalid_route_injection: 'Missing / conflicting route cases',
  method_fault_localization_injection: 'Injected fault + localization timing',
  method_flagged_isolation_trials: 'Flag-to-confirmed-isolation timing',
  metric_peak_throughput_spacing: 'Bags/hour + spacing coverage',
  metric_checkpoint_update_coverage: 'Updates within time limit (%)',
  metric_access_restart_compliance: 'Unsafe motion + restart compliance',
  metric_bottleneck_rank_match: 'Weekly top-three rank match',
  metric_warning_quality: 'Lead time + recall + false alarms',
  metric_delay_guidance_coverage: 'Timely cause + next step (%)',
  metric_custody_completeness_detection: 'Complete records + tamper detection',
  metric_routing_accuracy: 'Correct destinations (%)',
  metric_manual_lift_reduction: 'Manual lifting reduction (%)',
  metric_invalid_route_exception: 'Held + recorded + alerted cases (%)',
  metric_fault_localization: 'Correct section within 60 s (%)',
  metric_flagged_isolation_time: 'Confirmed isolation within 30 s (%)',
  criteria_peak_3000_spacing_99: '≥3,000 bags/h; ≥0.8 m for 99%',
  criteria_status_99_within_30: '≥99% of updates within 30 s',
  criteria_access_safe_restart: 'Stopped; secure + authorized restart',
  criteria_weekly_top_three_30_days: 'Weekly top three; 30-day history',
  criteria_warning_24h_90_5: '≥24 h; recall ≥90%; false alarms ≤5%',
  criteria_delay_guidance_60s_95: 'Cause + next step: ≥95% in 60 s',
  criteria_custody_complete_tamper_detected: 'All fields; all injected gaps / changes found',
  criteria_routing_995_10000: '≥99.5% correct across 10,000 bags',
  criteria_manual_lift_50: '≥50% fewer lifts for bags >23 kg',
  criteria_invalid_routes_all_excepted: 'Every invalid case held + communicated',
  criteria_fault_95_within_60: 'Correct section: ≥95% in 60 s',
  criteria_flagged_isolation_95_within_30: 'Confirmed isolation: ≥95% in 30 s'
};
for (let i = 0; i < data.requirements.length; i++) {
  const r = data.requirements[i], d = visual(`r${String(i+1).padStart(2,'0')}`);
  if (!d || d.requirementId !== r.requirementId) throw Error('Requirement order / ID mismatch at '+i);
  Object.assign(r, {illustrationResourcePath:d.resourcePath, illustrationTitle:d.title, illustrationDescription:d.description, resultMetrics:d.resultMetrics});
  for (const g of ['objectiveOptions','methodOptions','metricOptions','passCriteriaOptions']) for (const o of r[g]) {
    if (!short[o.optionId]) throw Error('Missing compact label '+o.optionId);
    o.shortLabel = short[o.optionId];
  }
}
function bind(d, prefix, id) {
  const v = visual(id); if (!v) throw Error('Missing visual '+id);
  d[prefix+'ResourcePath']=v.resourcePath; d[prefix+'Title']=v.title; d[prefix+'Description']=v.description;
}
bind(data,'failureIntroVisual','failure_intro'); bind(data,'summaryVisual','summary');
for (let i=0;i<data.diagnosisSteps.length;i++) {
  const s=data.diagnosisSteps[i], sequence=manifest.diagnosisSequence[i];
  if (sequence.stepId!==s.stepId) throw Error('Diagnosis order mismatch');
  bind(s,'beforeSubmitVisual',sequence.before); bind(s,'afterSubmitVisual',sequence.after);
}
if (hash(data)!==before) throw Error('Visual migration changed assessment content.');
fs.writeFileSync(target, JSON.stringify(data,null,2)+'\n');
console.log('Bound 12 requirement visuals, structured case results, 192 compact option labels, 6 gated diagnosis steps, intro and summary. Existing assessment hash preserved: '+before);
