#if UNITY_EDITOR
using UnityEngine;

public static partial class SetupEditableTeachingScreens
{
    private static CpsHighlightPageSpec[] BuildCpsHighlightPageSpecs()
    {
        return new[]
        {
            CpsP("cps_overview_loop",
                new[]
                {
                    CpsR("process", "Physical process", "Explanation_0"),
                    CpsR("sensors", "Sensors", "Explanation_1"),
                    CpsR("controller", "Controller", "Explanation_2"),
                    CpsR("actuators", "Actuators", "Explanation_3"),
                    CpsRS("feedback", "Closed feedback path", "SceneImage", new Vector2(0.10f, 0.04f), new Vector2(0.90f, 0.30f))
                },
                new[]
                {
                    CpsB("76cdfed63f17", "process", "sensors", "controller", "actuators"),
                    CpsB("2d46dd8b13a7", "feedback")
                }),

            CpsP("cps_overview_embedded",
                new[]
                {
                    CpsR("focus", "Embedded-system focus", "Explanation_0"),
                    CpsR("boundary", "Typical embedded boundary", "Explanation_1"),
                    CpsR("example", "Embedded-system example", "Explanation_2")
                },
                new[] { CpsB("8443c1533d53", "focus", "boundary", "example") }),

            CpsP("cps_overview_iot",
                new[]
                {
                    CpsR("focus", "IoT focus", "Explanation_0"),
                    CpsR("response", "Typical IoT response", "Explanation_1"),
                    CpsR("example", "IoT example", "Explanation_2")
                },
                new[] { CpsB("f27a44c34806", "focus", "response", "example") }),

            CpsP("cps_overview_comparison",
                new[]
                {
                    CpsR("cps", "CPS column", "Header_1", "suffix:_Cell_1"),
                    CpsR("embedded", "Embedded-system column", "Header_2", "suffix:_Cell_2"),
                    CpsR("iot", "IoT column", "Header_3", "suffix:_Cell_3")
                },
                new[]
                {
                    CpsB("deb13a848774", "cps", "embedded", "iot"),
                    CpsB("35b1ca0c78c4", "cps", "embedded", "iot")
                }),

            CpsP("cps_5c_levels",
                new[]
                {
                    CpsR("connection", "I Smart Connection", "Concept_0"),
                    CpsR("information", "II Data-to-Information", "Concept_1"),
                    CpsR("cyber", "III Cyber", "Concept_2"),
                    CpsR("cognition", "IV Cognition", "Concept_3"),
                    CpsR("configuration", "V Configuration", "Concept_4")
                },
                new[]
                {
                    CpsB("92845c47c697", "connection", "information", "cyber", "cognition", "configuration"),
                    CpsB("0a2e0f61affd", "connection"),
                    CpsB("cca255693595", "information"),
                    CpsB("2e7eb5d82e7c", "cyber"),
                    CpsB("c6c6c98c642c", "cognition"),
                    CpsB("69f3f345e598", "configuration"),
                    CpsB("8ca908810688", "connection", "information", "cyber", "cognition", "configuration")
                }),

            CpsP("cps_5c_pyramid",
                new[]
                {
                    CpsR("connection", "I Smart Connection", "Level_1"),
                    CpsR("information", "II Data-to-Information", "Level_2"),
                    CpsR("cyber", "III Cyber", "Level_3"),
                    CpsR("cognition", "IV Cognition", "Level_4"),
                    CpsR("configuration", "V Configuration", "Level_5"),
                    CpsR("dependency", "Increasing capability and dependency", "Direction")
                },
                new[]
                {
                    CpsB("7085a6050b47", "connection", "information", "cyber", "cognition", "configuration", "dependency"),
                    CpsB("260c2a4da1d7", "connection", "information", "cyber", "cognition", "configuration")
                }),

            CpsP("cps_continuous_intro",
                new[]
                {
                    CpsR("signal", "Continuous signal", "ContinuousChart"),
                    CpsR("value", "Continuous value", "StripCard_0"),
                    CpsR("time", "Continuous time", "StripCard_1")
                },
                new[] { CpsB("764754022c03", "signal", "value", "time") }),

            CpsP("cps_discrete_intro",
                new[]
                {
                    CpsR("samples", "Sampled and quantized signal", "DiscreteChart"),
                    CpsR("sampled_time", "Sampled time", "StripCard_0"),
                    CpsR("quantized_value", "Quantized value", "StripCard_1")
                },
                new[]
                {
                    CpsB("ba71c78c829c", "samples", "sampled_time", "quantized_value"),
                    CpsB("0d5e7098f67a", "samples")
                }),

            CpsP("cps_continuous_discrete_comparison",
                new[]
                {
                    CpsR("continuous", "Continuous column", "Header_1", "suffix:_Cell_1"),
                    CpsR("discrete", "Discrete column", "Header_2", "suffix:_Cell_2")
                },
                new[]
                {
                    CpsB("a3619830d091", "continuous", "discrete"),
                    CpsB("a79d7c7e8f95", "continuous", "discrete")
                }),

            CpsP("cps_sampling_quantization_aliasing",
                new[]
                {
                    CpsR("sampling", "Sampling", "Explanation_0"),
                    CpsR("quantization", "Quantization", "Explanation_1"),
                    CpsR("aliasing", "Aliasing", "Explanation_2")
                },
                new[]
                {
                    CpsB("9baa0e4e5856", "sampling", "quantization"),
                    CpsB("eeafe7f0487d", "sampling"),
                    CpsB("62f9a68e1764", "aliasing")
                }),

            CpsP("cps_fsm_elements",
                new[]
                {
                    CpsR("state", "State", "Explanation_0"),
                    CpsR("input", "Input", "Explanation_1"),
                    CpsR("transition", "Transition", "Explanation_2"),
                    CpsR("output", "Output", "Explanation_3")
                },
                new[]
                {
                    CpsB("d6b18ef0aad2", "state", "input", "transition"),
                    CpsB("6385db2369df", "state", "transition", "output")
                }),

            CpsP("cps_fsm_traffic_light_example",
                new[]
                {
                    CpsR("states", "Traffic-light states", "Explanation_0"),
                    CpsR("input", "Timed input", "Explanation_1"),
                    CpsR("transitions", "Legal transitions", "Explanation_2"),
                    CpsR("outputs", "Lamp outputs", "Explanation_3")
                },
                new[] { CpsB("2ddc7790c9d9", "states", "input", "transitions", "outputs") }),

            CpsP("cps_fsm_moore",
                new[]
                {
                    CpsR("rule", "Moore output rule", "Explanation_0"),
                    CpsR("strength", "Stable state output", "Explanation_1"),
                    CpsR("example", "Moore motor example", "Explanation_2")
                },
                new[]
                {
                    CpsB("f1978d31d7c9", "rule", "strength", "example"),
                    CpsB("2ae71318b24b", "rule")
                }),

            CpsP("cps_fsm_mealy",
                new[]
                {
                    CpsR("rule", "Mealy output rule", "Explanation_0"),
                    CpsR("strength", "Immediate input response", "Explanation_1"),
                    CpsR("caution", "Input timing caution", "Explanation_2")
                },
                new[]
                {
                    CpsB("b20f7262ea51", "rule", "strength", "caution"),
                    CpsB("b86c425a4ef1", "rule")
                }),

            CpsP("cps_fsm_moore_mealy_comparison",
                new[]
                {
                    CpsR("depends", "Output dependency row", "prefix:Row_0_Cell_"),
                    CpsR("changes", "Output timing row", "prefix:Row_1_Cell_"),
                    CpsR("notation", "Graph notation row", "prefix:Row_2_Cell_")
                },
                new[]
                {
                    CpsB("4c2db849d314", "depends"),
                    CpsB("d0a7e38f08ac", "changes"),
                    CpsB("92eb67d10561", "notation")
                }),

            CpsP("cps_hybrid_automaton",
                new[]
                {
                    CpsR("modes", "Discrete modes", "WaitMode", "CoolMode"),
                    CpsR("dynamics", "Continuous dynamics", "TemperatureDynamics"),
                    CpsR("guards", "Transition guards", "HotGuard", "CoolGuard", "WaitToCool", "CoolToWait")
                },
                new[]
                {
                    CpsB("2bde4ca400a2", "modes", "dynamics"),
                    CpsB("7c9cf32cc6d9", "guards")
                }),

            CpsP("cps_hysteresis_thresholds",
                new[]
                {
                    CpsR("single", "Single noisy threshold", "SingleThreshold"),
                    CpsR("hysteresis", "Hysteresis band", "HysteresisBand")
                },
                new[]
                {
                    CpsB("ba70a58aadeb", "single"),
                    CpsB("ce11134175e9", "hysteresis")
                }),

            CpsP("cps_hybrid_hysteresis_summary",
                new[]
                {
                    CpsR("hybrid_parts", "Hybrid model parts", "HybridParts"),
                    CpsR("reset_map", "Reset-map example", "ResetMap")
                },
                new[]
                {
                    CpsB("3193267f07fc", "hybrid_parts"),
                    CpsB("79d6c45ccb15", "reset_map")
                }),

            CpsP("cps_von_neumann_architecture",
                new[]
                {
                    CpsR("cpu", "CPU", "Explanation_0"),
                    CpsR("memory", "Shared program and data memory", "Explanation_1"),
                    CpsR("io", "Input and output", "Explanation_2"),
                    CpsRS("buses", "Shared address, data, and control buses", "SceneImage", new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.48f))
                },
                new[]
                {
                    CpsB("fed53e8836d6", "cpu", "memory", "io"),
                    CpsB("b40033e65621", "buses")
                }),

            CpsP("cps_von_neumann_cycle_bottleneck",
                new[]
                {
                    CpsR("fetch", "Fetch", "Explanation_0"),
                    CpsR("decode", "Decode", "Explanation_1"),
                    CpsR("execute", "Execute", "Explanation_2"),
                    CpsR("store", "Store and advance", "Explanation_3"),
                    CpsRS("shared_path", "Shared instruction and data path", "SceneImage", new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.30f))
                },
                new[]
                {
                    CpsB("da08ba2c3acb", "fetch"),
                    CpsB("2abf0627a89c", "decode"),
                    CpsB("7bcd0b67e63f", "execute"),
                    CpsB("cbc5fd6c2562", "store"),
                    CpsB("947fbb2f1fc3", "shared_path")
                }),

            CpsP("cps_numbers_unsigned",
                new[]
                {
                    CpsR("bits", "Unsigned bit field", "BitRepresentation"),
                    CpsR("range", "UINT8 range", "Range", "StripCard_0"),
                    CpsR("example", "Unsigned example", "StripCard_1")
                },
                new[]
                {
                    CpsB("2ee97c8b6e17", "bits", "range"),
                    CpsB("76239cb41316", "bits", "range", "example")
                }),

            CpsP("cps_numbers_twos_complement",
                new[]
                {
                    CpsR("positive", "Positive signed example", "Explanation_0"),
                    CpsR("negative", "Negative signed example", "Explanation_1")
                },
                new[]
                {
                    CpsB("4e06eecc1b61", "positive", "negative"),
                    CpsB("c70c1f9867af", "positive", "negative"),
                    CpsB("e6fb804ea39e", "positive", "negative")
                }),

            CpsP("cps_numbers_floating_point",
                new[]
                {
                    CpsR("sign", "Sign field", "Sign", "StripCard_0"),
                    CpsR("exponent", "Exponent field", "Exponent", "StripCard_1"),
                    CpsR("fraction", "Fraction field", "Fraction", "StripCard_2"),
                    CpsR("formula", "Floating-point formula", "Formula")
                },
                new[] { CpsB("7d66dc4b524b", "sign", "exponent", "fraction", "formula") }),

            CpsP("cps_numbers_comparison",
                new[]
                {
                    CpsR("best_for", "Best-for row", "prefix:Row_0_Cell_"),
                    CpsR("strength", "Strength row", "prefix:Row_1_Cell_"),
                    CpsR("limit", "Limit row", "prefix:Row_2_Cell_"),
                    CpsR("example", "CPS-example row", "prefix:Row_3_Cell_")
                },
                new[]
                {
                    CpsB("a476863dfa94", "best_for"),
                    CpsB("6535e8de85d6", "strength"),
                    CpsB("b86d6921a4c7", "limit"),
                    CpsB("2c236e57166e", "example")
                }),

            CpsP("cps_numbers_overflow_safety",
                new[]
                {
                    CpsR("unsigned_wrap", "Unsigned wraparound", "Explanation_0"),
                    CpsR("signed_wrap", "Signed overflow", "Explanation_1"),
                    CpsR("physical_risk", "Physical overflow risk", "Explanation_2")
                },
                new[]
                {
                    CpsB("d09273ac7399", "unsigned_wrap"),
                    CpsB("30da8ba163a1", "signed_wrap", "physical_risk"),
                    CpsB("daff3b1b0167", "unsigned_wrap", "signed_wrap", "physical_risk")
                }),

            CpsP("cps_interfaces_parallel",
                new[]
                {
                    CpsR("parallel_bus", "Parallel data bus", "Source", "Target", "prefix:DataBit_"),
                    CpsR("pin_cost", "Pin and skew cost", "PinNote")
                },
                new[] { CpsB("b21c6721e668", "parallel_bus", "pin_cost") }),

            CpsP("cps_interfaces_serial",
                new[]
                {
                    CpsR("serial_stream", "Serial bit stream", "Source", "Target", "SerialWire", "prefix:FrameField_", "TimeLabel"),
                    CpsR("wire_benefit", "Serial wiring benefit", "WireBenefit")
                },
                new[] { CpsB("d163f56973aa", "serial_stream", "wire_benefit") }),

            CpsP("cps_interfaces_serial_parallel_comparison",
                new[]
                {
                    CpsR("parallel", "Parallel-interface column", "Header_1", "suffix:_Cell_1"),
                    CpsR("serial", "Serial-interface column", "Header_2", "suffix:_Cell_2")
                },
                new[]
                {
                    CpsB("edfee6c94086", "parallel"),
                    CpsB("3e1d309d51da", "serial")
                }),

            CpsP("cps_interfaces_async_spi",
                new[]
                {
                    CpsR("async", "Asynchronous serial frame", "AsyncSerial", "prefix:Frame_", "FrameLegend"),
                    CpsR("spi_clock_data", "SPI clock and data lines", "Master", "prefix:SCLK", "prefix:MOSI", "prefix:MISO"),
                    CpsR("chip_select", "Per-slave chip select", "prefix:CS"),
                    CpsR("full_duplex", "SPI full duplex", "FullDuplex")
                },
                new[]
                {
                    CpsB("1b673dbdd665", "async"),
                    CpsB("3427c29567f2", "async"),
                    CpsB("05207ed58a19", "spi_clock_data"),
                    CpsB("2bf9287d36e7", "chip_select"),
                    CpsB("c8348b5728d0", "full_duplex", "spi_clock_data")
                }),

            CpsP("cps_timers_counter_modes",
                new[]
                {
                    CpsR("counter", "Clock-driven counter", "ClockCounter"),
                    CpsR("one_shot", "One-shot mode", "OneShot"),
                    CpsR("auto_reload", "Auto-reload mode", "AutoReload")
                },
                new[]
                {
                    CpsB("575cd442f99a", "counter", "one_shot"),
                    CpsB("254018bb6d94", "auto_reload")
                }),

            CpsP("cps_timers_mode_comparison",
                new[]
                {
                    CpsR("one_shot", "One-shot column", "Header_1", "suffix:_Cell_1"),
                    CpsR("auto_reload", "Auto-reload column", "Header_2", "suffix:_Cell_2")
                },
                new[] { CpsB("1c6e04284451", "one_shot", "auto_reload") }),

            CpsP("cps_timers_capture_compare_pwm",
                new[]
                {
                    CpsR("capture", "Input capture", "InputCapture"),
                    CpsR("compare", "Output compare", "OutputCompare"),
                    CpsR("pwm", "Pulse-width modulation", "Pwm")
                },
                new[]
                {
                    CpsB("b609b33f4e59", "capture"),
                    CpsB("00f10661cc86", "compare"),
                    CpsB("d818e87c59be", "capture", "compare", "pwm"),
                    CpsB("ae94b5f34eed", "capture", "compare", "pwm")
                }),

            CpsP("cps_interrupts_polling",
                new[]
                {
                    CpsR("polling_loop", "Polling loop", "prefix:Poll_", "ReadToCheck", "CheckToWork", "WorkToRepeat", "RepeatLeft", "RepeatUp"),
                    CpsR("waiting_event", "Event waiting for attention", "WaitingEvent")
                },
                new[]
                {
                    CpsB("12f62fe2953a", "polling_loop"),
                    CpsB("e94cd0ef65b4", "waiting_event")
                }),

            CpsP("cps_interrupts_irq",
                new[]
                {
                    CpsR("request", "Interrupt request", "Lifecycle_0"),
                    CpsR("save", "Save context", "Lifecycle_1"),
                    CpsR("isr", "Run ISR", "Lifecycle_2"),
                    CpsR("resume", "Restore and resume", "Lifecycle_3")
                },
                new[]
                {
                    CpsB("4d2e5b4863a4", "request"),
                    CpsB("231eb0d0709f", "request"),
                    CpsB("b48ef5022b85", "request", "save", "isr"),
                    CpsB("8d130220ff6b", "resume")
                }),

            CpsP("cps_interrupts_polling_irq_comparison",
                new[]
                {
                    CpsR("polling", "Polling column", "Header_1", "suffix:_Cell_1"),
                    CpsR("interrupt", "Interrupt column", "Header_2", "suffix:_Cell_2")
                },
                new[] { CpsB("ae015d4b221c", "polling", "interrupt") }),

            CpsP("cps_interrupts_architectures",
                new[]
                {
                    CpsR("reactive", "Reactive design", "Explanation_0"),
                    CpsR("timer_triggered", "Timer-triggered design", "Explanation_1"),
                    CpsR("vectored", "Vectored interrupt controller", "Explanation_2")
                },
                new[]
                {
                    CpsB("8d4ec89a8820", "reactive"),
                    CpsB("5fcf4ee6e0b8", "timer_triggered"),
                    CpsB("8723b21db0c2", "reactive"),
                    CpsB("1be5bb667cb3", "reactive", "timer_triggered"),
                    CpsB("3c2a5cee7f5f", "vectored")
                }),

            CpsP("cps_reliability_unused_state_codes",
                new[]
                {
                    CpsR("valid", "Valid FSM states", "Explanation_0"),
                    CpsR("illegal", "Illegal state code", "Explanation_1"),
                    CpsR("detector", "Illegal-code detector", "Explanation_2"),
                    CpsR("recovery", "Defined safe recovery", "Explanation_3")
                },
                new[]
                {
                    CpsB("724233a2a1ff", "illegal", "detector", "recovery"),
                    CpsB("883d80a50d3e", "valid", "illegal", "recovery")
                }),

            CpsP("cps_reliability_parity_error_codes",
                new[]
                {
                    CpsR("data", "Data word", "Explanation_0"),
                    CpsR("parity", "Parity bit", "Explanation_1"),
                    CpsR("mismatch", "Parity mismatch", "Explanation_2", "OneBitFlipFrame"),
                    CpsR("response", "Defined error response", "Explanation_3")
                },
                new[]
                {
                    CpsB("5cac1262cf24", "data", "parity", "mismatch"),
                    CpsB("5c078526b29b", "parity", "mismatch", "response")
                }),

            CpsP("cps_reliability_tmr",
                new[]
                {
                    CpsR("replica_a", "Replica A", "Explanation_0"),
                    CpsR("replica_b", "Replica B", "Explanation_1"),
                    CpsR("replica_c", "Replica C", "Explanation_2"),
                    CpsR("voter", "Two-of-three voter", "Explanation_3")
                },
                new[] { CpsB("464b0a5d25e7", "replica_a", "replica_b", "replica_c", "voter") }),

            CpsP("cps_reliability_fail_safe",
                new[]
                {
                    CpsR("loss", "Loss of trust", "Explanation_0"),
                    CpsR("monitor", "Fault monitor", "Explanation_1"),
                    CpsR("action", "Safe action", "Explanation_2"),
                    CpsR("safe_state", "Predefined safe state", "Explanation_3")
                },
                new[]
                {
                    CpsB("593a1493aa9f", "loss", "monitor", "action", "safe_state"),
                    CpsB("d3d948ed0a6d", "loss", "monitor", "action", "safe_state")
                }),

            CpsP("cps_requirements_dimensions",
                new[]
                {
                    CpsR("deadline", "Response deadline", "StripCard_0"),
                    CpsR("sampling", "Sampling rate", "StripCard_1"),
                    CpsR("accuracy", "Accuracy", "StripCard_2"),
                    CpsR("range", "Numeric range", "StripCard_3"),
                    CpsR("conditions", "Quantity, limit, and condition", "Dimensions")
                },
                new[]
                {
                    CpsB("e21565dab2bc", "deadline", "sampling", "accuracy", "range", "conditions"),
                    CpsB("fe900556892b", "deadline"),
                    CpsB("fb4d48ba6b20", "sampling"),
                    CpsB("e106a7390352", "accuracy"),
                    CpsB("92b005bae50b", "range"),
                    CpsB("cb56add98a44", "conditions")
                }),

            CpsP("cps_requirements_autonomy_safety",
                new[]
                {
                    CpsR("monitor", "Monitor", "Explanation_0"),
                    CpsR("advise", "Advise", "Explanation_1"),
                    CpsR("auto_act", "Auto-act", "Explanation_2"),
                    CpsR("fail_safe", "Fail-safe", "Explanation_3")
                },
                new[]
                {
                    CpsB("4ff88dddbe42", "monitor", "advise", "auto_act", "fail_safe"),
                    CpsB("cdbd09383ac7", "monitor"),
                    CpsB("b358de36f3a9", "advise"),
                    CpsB("153376db7832", "auto_act"),
                    CpsB("ce089fc65ebb", "fail_safe"),
                    CpsB("a41cfe18b4f5", "monitor", "advise", "auto_act", "fail_safe")
                }),

            CpsP("cps_requirements_need_to_spec",
                new[]
                {
                    CpsR("sampling", "Vibration sampling requirement", "prefix:Row_0_Cell_"),
                    CpsR("deadline", "Decision deadline", "prefix:Row_1_Cell_"),
                    CpsR("accuracy", "Position accuracy", "prefix:Row_2_Cell_"),
                    CpsR("range", "Counter range", "prefix:Row_3_Cell_"),
                    CpsR("safe_stop", "Sensor-loss safe stop", "prefix:Row_4_Cell_")
                },
                new[]
                {
                    CpsB("2f896c6ef604", "sampling"),
                    CpsB("e321cc7618b2", "deadline"),
                    CpsB("1f1c01b18bc4", "accuracy"),
                    CpsB("c5670e983805", "range"),
                    CpsB("ca66e5052a9e", "safe_stop")
                }),

            CpsP("cps_testing_evidence_methods",
                new[]
                {
                    CpsR("traceability", "Requirement-to-evidence traceability", "Traceability", "prefix:Evidence_"),
                    CpsR("logic", "Logic testing", "StripCard_0"),
                    CpsR("timing", "Timing testing", "StripCard_1"),
                    CpsR("range", "Range testing", "StripCard_2"),
                    CpsR("fault", "Fault injection", "StripCard_3")
                },
                new[]
                {
                    CpsB("f5df2364565a", "traceability"),
                    CpsB("d46279e80263", "logic"),
                    CpsB("26ea1162d63e", "timing"),
                    CpsB("72dd9b01899b", "range"),
                    CpsB("a7f57dca557c", "fault"),
                    CpsB("0d7588d61afd", "traceability")
                }),

            CpsP("cps_testing_simulation",
                new[]
                {
                    CpsR("model", "Software model", "Explanation_0"),
                    CpsR("strength", "Simulation strength", "Explanation_1"),
                    CpsR("limit", "Simulation limitation", "Explanation_2")
                },
                new[] { CpsB("a1398ba036da", "model", "strength", "limit") }),

            CpsP("cps_testing_hil",
                new[]
                {
                    CpsR("real", "Real controller", "Explanation_0"),
                    CpsR("simulated", "Simulated plant", "Explanation_1"),
                    CpsR("evidence", "Measured evidence", "Explanation_2"),
                    CpsR("closed_loop", "Closed-loop HIL relationship", "Explanation_3")
                },
                new[] { CpsB("1ea83f6e2c8c", "real", "simulated", "evidence", "closed_loop") }),

            CpsP("cps_testing_simulation_hil_comparison",
                new[]
                {
                    CpsR("simulation", "Simulation column", "Header_1", "suffix:_Cell_1"),
                    CpsR("hil", "Hardware-in-the-Loop column", "Header_2", "suffix:_Cell_2")
                },
                new[]
                {
                    CpsB("9f96068890a2", "simulation"),
                    CpsB("776d0e261403", "hil"),
                    CpsB("9bb97f61bd03", "simulation", "hil"),
                    CpsB("ae9031320aea", "simulation", "hil")
                }),

            CpsP("cps_system_final_intro",
                new[]
                {
                    CpsR("process", "Physical process", "LoopNode_0"),
                    CpsR("sensor", "Sensor and ADC", "LoopNode_1"),
                    CpsR("controller", "Controller", "LoopNode_2"),
                    CpsR("actuator", "Driver and actuator", "LoopNode_3"),
                    CpsR("feedback", "Physical feedback path", "FeedbackDown", "FeedbackAcross", "FeedbackUp", "FeedbackLabel"),
                    CpsR("timer", "Timer and clock", "TimerNode", "TimerToSensor", "TimerToController")
                },
                new[]
                {
                    CpsB("770f74e64d88", "process", "sensor", "controller", "actuator"),
                    CpsB("89e71b85a493", "feedback", "timer")
                })
        };
    }
}
#endif
