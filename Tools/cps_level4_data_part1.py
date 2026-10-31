"""Level 4 CPS objectives 1-7 and their rotating assessment variants.

This module is intentionally data-only.  The merge script imports
``build_objectives`` and replaces the corresponding CPS objectives in
``training.json``.  Source question numbers refer to the user-supplied CPS
question bank; combined entries are expanded into one coherent assessment.
"""

POINTS_PER_OBJECTIVE = 7.0 / 13.0
POINTS_PER_SPLIT_TASK = 7.0 / 26.0


SOURCE_QUESTION_NUMBERS = {
    "sequence_cps_loop": "#4",
    "hotspot_cps_system_scope": "#1 + #2",
    "hotspot_cps": "#12",
    "choice_cps_discrete": "#5",
    "choice_cps_nyquist": "#13",
    "hotspot_cps_fsm_concepts": "#15",
    "choice_cps_hybrid_automaton": "#7",
    "choice_cps_hysteresis": "#17",
    "choice_cps_von_neumann": "#8",
    "choice_cps_fetch_execute": "#18",
    "choice_cps_twos_complement": "#19",
    "choice_cps_overflow_diagnosis": "#26",
}


def _option(option_id, label, feedback):
    return {"optionId": option_id, "label": label, "feedback": feedback}


def _choice_payload(
    question,
    correct_option_id,
    correct_feedback,
    wrong_feedback,
    options,
    *,
    instruction,
):
    return {
        "instruction": instruction,
        "question": question,
        "correctOptionId": correct_option_id,
        "correctFeedback": correct_feedback,
        "wrongFeedback": wrong_feedback,
        "options": options,
    }


def _choice_step(task_id, point_value, payload, variants):
    base_payload = {
        "taskId": task_id,
        "pointValue": point_value,
        "coachYarnNode": "",
        **payload,
    }
    return {
        "type": "multiple_choice",
        "choiceTask": base_payload,
        "variants": [
            {
                "variantIndex": index,
                "type": "multiple_choice",
                "choiceTask": variant_payload,
            }
            for index, variant_payload in enumerate(variants, start=1)
        ],
    }


def _data_function(function_id, label, description):
    return {
        "functionId": function_id,
        "label": label,
        "description": description,
        "spritePath": "",
    }


def _system_function(
    function_id,
    prompt,
    correct_data_function_id,
    correct_feedback,
    wrong_feedback,
):
    return {
        "functionId": function_id,
        "prompt": prompt,
        "correctDataFunctionId": correct_data_function_id,
        "correctFeedback": correct_feedback,
        "wrongFeedback": wrong_feedback,
    }


def _hotspot_payload(data_functions, system_functions, instruction):
    return {
        "instruction": instruction,
        "dataFunctions": data_functions,
        "systemFunctions": system_functions,
    }


def _hotspot_step(task_id, point_value, payload, variants):
    base_payload = {
        "taskId": task_id,
        "pointValue": point_value,
        "coachYarnNode": "",
        **payload,
    }
    return {
        "type": "hotspot",
        "hotspotTask": base_payload,
        "variants": [
            {
                "variantIndex": index,
                "type": "hotspot",
                "hotspotTask": variant_payload,
            }
            for index, variant_payload in enumerate(variants, start=1)
        ],
    }


def _card(card_id, label, correct_index, wrong_feedback):
    return {
        "cardId": card_id,
        "label": label,
        "correctIndex": correct_index,
        "wrongPosFeedback": wrong_feedback,
    }


def _sequence_payload(cards, instruction):
    return {"instruction": instruction, "cards": cards}


def _sequence_step(task_id, point_value, payload, variants):
    base_payload = {
        "taskId": task_id,
        "pointValue": point_value,
        "coachYarnNode": "",
        **payload,
    }
    return {
        "type": "sequence",
        "sequenceTask": base_payload,
        "variants": [
            {
                "variantIndex": index,
                "type": "sequence",
                "sequenceTask": variant_payload,
            }
            for index, variant_payload in enumerate(variants, start=1)
        ],
    }


def _segment(segment_id, title, teaching_node, *task_ids):
    return {
        "segmentId": segment_id,
        "title": title,
        "teachingNode": teaching_node,
        "testTaskIds": list(task_ids),
    }


def _system_scope_categories():
    return [
        _data_function(
            "cps_focus",
            "CPS emphasis",
            "A tightly coordinated sensing-computing-actuation loop controls a physical process, often under real-time constraints.",
        ),
        _data_function(
            "embedded_focus",
            "Embedded-system emphasis",
            "The focus is the dedicated computer and software inside a device; it may also be part of a CPS.",
        ),
        _data_function(
            "iot_focus",
            "IoT emphasis",
            "The focus is networked devices, exchanged data, and remote services; an IoT system may monitor or act and may overlap with a CPS.",
        ),
    ]


def _five_c_categories():
    return [
        _data_function(
            "level_i",
            "I Smart Connection",
            "Connect sensors and machines so reliable data can be collected.",
        ),
        _data_function(
            "level_ii",
            "II Data-to-Information",
            "Turn raw data into useful health, degradation, or performance information.",
        ),
        _data_function(
            "level_iii",
            "III Cyber",
            "Build cyber models or digital twins and compare machines or processes.",
        ),
        _data_function(
            "level_iv",
            "IV Cognition",
            "Support collaborative diagnosis and decisions with understandable evidence and visuals.",
        ),
        _data_function(
            "level_v",
            "V Configuration",
            "Let the system self-adjust, self-configure, or self-optimise.",
        ),
    ]


def _fsm_categories():
    return [
        _data_function("moore", "Moore model", "The output depends only on the current state."),
        _data_function(
            "mealy",
            "Mealy model",
            "The output depends on the current state and current input, so it can respond without waiting for a state change.",
        ),
    ]


def build_objectives():
    """Return the first seven complete Level 4 CPS learning objectives."""

    objectives = []

    overview_loop = _sequence_step(
        "sequence_cps_loop",
        POINTS_PER_SPLIT_TASK,
        _sequence_payload(
            [
                _card(
                    "sense_world",
                    "Sense the physical process",
                    0,
                    "The controller needs a measurement before it can make a physical-world decision.",
                ),
                _card(
                    "compute_decision",
                    "Compute or decide from the sensed data",
                    1,
                    "Computation follows sensing and determines the action to take.",
                ),
                _card(
                    "act_on_process",
                    "Act on the physical process, then repeat the loop",
                    2,
                    "Actuation applies the decision to the process; the next sensing step closes the loop.",
                ),
            ],
            "Put the repeating CPS control loop in order.",
        ),
        [
            _sequence_payload(
                [
                    _card(
                        "measure_temperature",
                        "Measure the greenhouse temperature",
                        0,
                        "The greenhouse controller first observes the physical condition.",
                    ),
                    _card(
                        "decide_ventilation",
                        "Decide whether ventilation is needed",
                        1,
                        "The decision uses the measurement and comes before the actuator command.",
                    ),
                    _card(
                        "drive_fan",
                        "Drive the fan and observe the changed temperature on the next cycle",
                        2,
                        "The fan changes the process, which the next sample observes.",
                    ),
                ],
                "Order one cycle of a greenhouse CPS loop.",
            ),
            _sequence_payload(
                [
                    _card(
                        "detect_obstacle",
                        "Sensors detect an obstacle and vehicle motion",
                        0,
                        "Physical-world sensing starts the closed-loop reaction.",
                    ),
                    _card(
                        "calculate_braking",
                        "The controller calculates the required braking action",
                        1,
                        "The cyber decision is based on the sensed situation.",
                    ),
                    _card(
                        "apply_brakes",
                        "The brakes act on the vehicle and the sensors measure the result",
                        2,
                        "Actuation changes the physical process and feeds the next loop cycle.",
                    ),
                ],
                "Order the sense-compute-act cycle for automatic emergency braking.",
            ),
        ],
    )

    overview_scope = _hotspot_step(
        "hotspot_cps_system_scope",
        POINTS_PER_SPLIT_TASK,
        _hotspot_payload(
            _system_scope_categories(),
            [
                _system_function(
                    "closed_loop_control",
                    "Sensors close a deadline-sensitive loop on one process.",
                    "cps_focus",
                    "Correct. The defining emphasis is the tightly coordinated physical-computing feedback loop.",
                    "Choose the profile whose main emphasis is a tight sensing, computing, and actuation loop.",
                ),
                _system_function(
                    "dedicated_device_computer",
                    "One appliance uses a dedicated microcontroller.",
                    "embedded_focus",
                    "Correct. That description emphasizes the computer embedded inside a device.",
                    "Choose the profile centered on a dedicated computer inside a device.",
                ),
                _system_function(
                    "remote_device_service",
                    "Connected meters report to a remote service.",
                    "iot_focus",
                    "Correct. That description emphasizes connected devices, exchanged data, and remote services.",
                    "Choose the profile centered on networked devices and remote data services.",
                ),
            ],
            "Match each description to a CPS, embedded-system, or IoT emphasis; the categories can overlap.",
        ),
        [
            _hotspot_payload(
                _system_scope_categories(),
                [
                    _system_function(
                        "train_braking_loop",
                        "A train senses motion and brakes before a deadline.",
                        "cps_focus",
                        "Correct. This is a deadline-sensitive closed loop between computation and train motion.",
                        "Look for the profile defined by coordinated sensing and physical action.",
                    ),
                    _system_function(
                        "local_motor_controller",
                        "A power tool uses a dedicated local controller.",
                        "embedded_focus",
                        "Correct. The emphasis is the dedicated computer built into the product.",
                        "Look for the profile focused on a dedicated in-device controller.",
                    ),
                    _system_function(
                        "network_asset_tags",
                        "Asset tags report locations to a remote service.",
                        "iot_focus",
                        "Correct. The emphasis is connected devices and a remote information service.",
                        "Look for the profile focused on connectivity, shared data, and a remote service.",
                    ),
                ],
                "Match each device example to a CPS, embedded-system, or IoT emphasis; the categories can overlap.",
            ),
            _hotspot_payload(
                _system_scope_categories(),
                [
                    _system_function(
                        "infusion_control",
                        "An infusion pump measures flow and adjusts its motor.",
                        "cps_focus",
                        "Correct. Sensing, real-time computation, and actuation are tightly linked to the physical process.",
                        "Choose the profile whose defining feature is closed-loop control of a physical process.",
                    ),
                    _system_function(
                        "microwave_keypad_controller",
                        "A microwave uses a dedicated controller for local logic.",
                        "embedded_focus",
                        "Correct. This description centers on the computer embedded in the appliance.",
                        "Choose the profile centered on a dedicated in-product computer.",
                    ),
                    _system_function(
                        "environment_sensor_network",
                        "Air-quality nodes upload readings to an online map.",
                        "iot_focus",
                        "Correct. The emphasis is a network of devices feeding a remote data service.",
                        "Choose the profile centered on networked sensing and shared online data.",
                    ),
                ],
                "Classify each scenario by its main emphasis, allowing for overlap between CPS, embedded, and IoT systems.",
            ),
        ],
    )

    objectives.append(
        {
            "objectiveId": "cps_overview",
            "title": "What is a Cyber-Physical System (CPS)?",
            "segments": [
                _segment(
                    "cps_overview_loop",
                    "The closed CPS control loop",
                    "Room_CPS_Topic_1_Overview",
                    "sequence_cps_loop",
                ),
                _segment(
                    "cps_overview_boundaries",
                    "CPS, embedded systems, and IoT",
                    "Room_CPS_Topic_1_Overview_Boundaries",
                    "hotspot_cps_system_scope",
                ),
            ],
            "transitionText": "Jim: You have the closed loop and the system boundaries clear. Next, climb the five capability levels of a manufacturing CPS.",
            "tests": [overview_loop, overview_scope],
            "objectiveNumber": 1,
            "learningObjective": "Define CPS and tell it apart from embedded systems and IoT.",
            "excludeFromMasteryReport": False,
        }
    )

    five_c = _hotspot_step(
        "hotspot_cps",
        POINTS_PER_OBJECTIVE,
        _hotspot_payload(
            _five_c_categories(),
            [
                _system_function(
                    "plug_play_sensors",
                    "Plug-and-play sensors collect reliable machine data.",
                    "level_i",
                    "Correct. Reliable data collection is I Smart Connection.",
                    "Start at the foundation of the pyramid: connecting sensors and collecting data.",
                ),
                _system_function(
                    "predict_degradation",
                    "Analytics turn readings into a degradation prediction.",
                    "level_ii",
                    "Correct. Turning data into a degradation prediction is II Data-to-Information.",
                    "Choose the level that converts raw data into useful health information.",
                ),
                _system_function(
                    "digital_twin",
                    "A digital twin compares machines and reveals variation.",
                    "level_iii",
                    "Correct. Digital-twin comparison belongs to III Cyber.",
                    "Choose the level that creates cyber models and compares systems.",
                ),
                _system_function(
                    "collaborative_diagnosis",
                    "Visual evidence supports diagnosis and a human decision.",
                    "level_iv",
                    "Correct. Diagnosis and decision support belong to IV Cognition.",
                    "Choose the level that helps people understand, diagnose, and decide.",
                ),
                _system_function(
                    "self_optimises",
                    "The system self-adjusts production after a disturbance.",
                    "level_v",
                    "Correct. Self-adjustment and self-optimisation belong to V Configuration.",
                    "Choose the top level where the system configures or optimises itself.",
                ),
            ],
            "Match each manufacturing activity to its 5C level.",
        ),
        [
            _hotspot_payload(
                _five_c_categories(),
                [
                    _system_function(
                        "synchronise_streams",
                        "Gateways connect machines and align sensor streams.",
                        "level_i",
                        "Correct. Establishing dependable connected data is I Smart Connection.",
                        "Choose the foundation level that connects equipment and acquires data.",
                    ),
                    _system_function(
                        "estimate_remaining_life",
                        "A model estimates bearing life from vibration data.",
                        "level_ii",
                        "Correct. A useful health estimate derived from data is II Data-to-Information.",
                        "Choose the level that turns collected data into actionable information.",
                    ),
                    _system_function(
                        "compare_virtual_cells",
                        "Digital copies of cells reveal abnormal variation.",
                        "level_iii",
                        "Correct. Comparing digital representations belongs to III Cyber.",
                        "Choose the level that builds and compares cyber models.",
                    ),
                    _system_function(
                        "explain_diagnosis",
                        "A visual explains causes for collaborative diagnosis.",
                        "level_iv",
                        "Correct. Human-understandable diagnosis support is IV Cognition.",
                        "Choose the level that supports understanding and collaborative decisions.",
                    ),
                    _system_function(
                        "adapt_feed_rate",
                        "The line self-adjusts feed rate after wear is detected.",
                        "level_v",
                        "Correct. Automatic self-adjustment is V Configuration.",
                        "Choose the level where the system reconfigures itself.",
                    ),
                ],
                "Match each new factory example to the correct 5C level.",
            ),
            _hotspot_payload(
                _five_c_categories(),
                [
                    _system_function(
                        "collect_vibration_tags",
                        "New vibration tags begin sending timestamped readings.",
                        "level_i",
                        "Correct. Connected sensing and acquisition form I Smart Connection.",
                        "Choose the level that establishes reliable sensor data.",
                    ),
                    _system_function(
                        "calculate_health_indicator",
                        "Waveforms become a bearing-health indicator.",
                        "level_ii",
                        "Correct. Converting readings into a health indicator is II Data-to-Information.",
                        "Choose the level that extracts useful information from data.",
                    ),
                    _system_function(
                        "fleet_twin_comparison",
                        "A fleet twin compares otherwise similar machines.",
                        "level_iii",
                        "Correct. A comparative cyber representation is III Cyber.",
                        "Choose the digital-twin and machine-comparison level.",
                    ),
                    _system_function(
                        "review_recommendations",
                        "Engineers review visuals and agree on the likely fault.",
                        "level_iv",
                        "Correct. Shared understanding and diagnosis are IV Cognition.",
                        "Choose the level that makes evidence understandable for decisions.",
                    ),
                    _system_function(
                        "recover_after_disruption",
                        "The system changes its control plan after disruption.",
                        "level_v",
                        "Correct. Self-reconfiguration for resilience is V Configuration.",
                        "Choose the level that automatically changes system configuration.",
                    ),
                ],
                "Place each capability on the correct level of the 5C pyramid.",
            ),
        ],
    )

    objectives.append(
        {
            "objectiveId": "cps_5c",
            "title": "The 5 levels of a CPS (the 5C pyramid)",
            "segments": [
                _segment(
                    "cps_5c_capability_stack",
                    "The complete 5C capability stack",
                    "Room_CPS_Topic_2_5C",
                    "hotspot_cps",
                ),
            ],
            "transitionText": "Jim: The five levels build from reliable data to self-configuration. Next, see how continuous reality becomes digital samples.",
            "tests": [five_c],
            "objectiveNumber": 2,
            "learningObjective": "Understand the five functional levels in manufacturing.",
            "excludeFromMasteryReport": False,
        }
    )

    discrete = _choice_step(
        "choice_cps_discrete",
        POINTS_PER_SPLIT_TASK,
        _choice_payload(
            "The real world is continuous, but a digital computer represents values and time as:",
            "B",
            "Correct. Stored values are quantized, and the controller updates them at discrete sampling or clock instants.",
            "Compare smoothly changing physical quantities with the numeric samples held by a digital controller.",
            [
                _option("A", "A) Perfectly continuous values at every instant", "That describes an ideal analog quantity, not stored digital data."),
                _option("B", "B) Discrete values: quantized levels updated at distinct instants", "Digital control represents a continuous signal with discrete numeric samples."),
                _option("C", "C) Random values at unpredictable times", "Discrete does not mean random; sampling normally follows a defined time base."),
                _option("D", "D) Only whole numbers with no clock", "Digital systems can represent fractions too, but their stored values and updates are still discrete."),
            ],
            instruction="Compare physical quantities with their representation in a digital controller.",
        ),
        [
            _choice_payload(
                "Which statement correctly compares a physical temperature with the value stored by a digital controller?",
                "C",
                "Correct. The physical temperature may vary smoothly, while the controller holds quantized samples updated at sampling instants.",
                "Separate the continuously changing physical variable from its sampled digital representation.",
                [
                    _option("A", "A) Both must change smoothly at every instant", "A stored digital value changes only when it is updated."),
                    _option("B", "B) The physical temperature is quantized but the stored value is continuous", "This reverses the two descriptions."),
                    _option("C", "C) The physical temperature can vary smoothly; the stored value is quantized and updates at sample times", "This is the continuous-to-discrete relationship used by a CPS."),
                    _option("D", "D) Neither has any relationship to time", "Both evolve in time, but the controller represents time through distinct updates."),
                ],
                instruction="Compare a measured temperature with the value stored by a digital controller.",
            ),
            _choice_payload(
                "Why does a CPS use an analog-to-digital converter (ADC) before software processes an analog sensor signal?",
                "A",
                "Correct. The ADC samples the signal and quantizes each sample into a number the computer can store and process.",
                "Think about the representation required by digital software.",
                [
                    _option("A", "A) To turn the continuous signal into discrete numeric samples", "Sampling and quantization create the digital values used by software."),
                    _option("B", "B) To make time continuous inside the processor", "A processor still operates with discrete updates and clocked operations."),
                    _option("C", "C) To remove every possible measurement error", "Conversion has finite resolution and cannot remove every error."),
                    _option("D", "D) To replace the sensor with an actuator", "An ADC converts a sensor signal; it does not perform actuation."),
                ],
                instruction="Identify the ADC's role between an analog sensor and control software.",
            ),
        ],
    )

    nyquist = _choice_step(
        "choice_cps_nyquist",
        POINTS_PER_SPLIT_TASK,
        _choice_payload(
            "A band-limited signal contains frequencies up to 1 kHz. By the Nyquist criterion, what is the minimum theoretical sampling rate?",
            "C",
            "Correct. The theoretical minimum is 2 kHz. Practical designs normally sample faster and use an anti-aliasing filter.",
            "Use at least twice the highest signal frequency; practical safety margin comes on top of that theoretical boundary.",
            [
                _option("A", "A) 500 Hz", "That is only half the highest frequency and will alias."),
                _option("B", "B) 1 kHz", "Matching the highest frequency is below the Nyquist rate."),
                _option("C", "C) 2 kHz", "Twice 1 kHz is the Nyquist theoretical minimum."),
                _option("D", "D) 100 Hz", "This is far below the required rate."),
            ],
            instruction="Apply the Nyquist criterion to a signal with a highest frequency of 1 kHz.",
        ),
        [
            _choice_payload(
                "A band-limited vibration signal reaches 2.5 kHz. What is its Nyquist minimum theoretical sampling rate?",
                "D",
                "Correct. Twice 2.5 kHz is 5 kHz; an implementation should add margin and anti-alias filtering.",
                "Double the highest frequency present in the band-limited signal.",
                [
                    _option("A", "A) 1.25 kHz", "This is below even the signal's highest frequency."),
                    _option("B", "B) 2.5 kHz", "Sampling at the highest frequency is not enough."),
                    _option("C", "C) 4 kHz", "This is still below twice 2.5 kHz."),
                    _option("D", "D) 5 kHz", "This is twice the 2.5 kHz maximum frequency."),
                ],
                instruction="Determine the Nyquist sampling-rate minimum for a 2.5 kHz vibration signal.",
            ),
            _choice_payload(
                "A band-limited sensor signal has no frequency component above 4 kHz. Which rate meets the Nyquist theoretical minimum?",
                "B",
                "Correct. The theoretical minimum is 8 kHz; real acquisition should provide margin and an anti-aliasing filter.",
                "The sample rate must be at least two times the highest frequency.",
                [
                    _option("A", "A) 4 kHz", "That only equals the highest frequency."),
                    _option("B", "B) 8 kHz", "Eight kilohertz is twice the 4 kHz band limit."),
                    _option("C", "C) 2 kHz", "That is below the highest signal frequency."),
                    _option("D", "D) 6 kHz", "Six kilohertz is less than twice the 4 kHz limit."),
                ],
                instruction="Select the Nyquist sampling-rate minimum for a sensor signal reaching 4 kHz.",
            ),
        ],
    )

    objectives.append(
        {
            "objectiveId": "cps_continuous_discrete",
            "title": "Continuous vs discrete - and why we sample",
            "segments": [
                _segment(
                    "cps_continuous_discrete_concepts",
                    "Continuous reality and discrete representation",
                    "Room_CPS_Topic_3_ContinuousDiscrete",
                    "choice_cps_discrete",
                ),
                _segment(
                    "cps_sampling_conversion",
                    "Sampling, quantization, Nyquist, and aliasing",
                    "Room_CPS_Topic_3_Sampling",
                    "choice_cps_nyquist",
                ),
            ],
            "transitionText": "Jim: Sampling turns continuous signals into usable numbers. Next, model control behavior with states and transitions.",
            "tests": [discrete, nyquist],
            "objectiveNumber": 3,
            "learningObjective": "Understand that the real world is continuous but computers are discrete.",
            "excludeFromMasteryReport": False,
        }
    )

    fsm_concepts = _hotspot_step(
        "hotspot_cps_fsm_concepts",
        POINTS_PER_OBJECTIVE,
        _hotspot_payload(
            _fsm_categories(),
            [
                _system_function(
                    "state_only_output",
                    "The output is determined only by the current state.",
                    "moore",
                    "Correct. In a Moore model, the current state alone determines the output.",
                    "Choose the output model whose output depends only on the current state.",
                ),
                _system_function(
                    "state_and_input_output",
                    "Output depends on the current state and current input.",
                    "mealy",
                    "Correct. This is a Mealy output rule. A synchronous implementation may still update on a clock; the key distinction is the input dependency.",
                    "Choose the output model that uses both current state and current input.",
                ),
            ],
            "Match each output rule to Moore or Mealy.",
        ),
        [
            _hotspot_payload(
                _fsm_categories(),
                [
                    _system_function(
                        "unlocked_drives_lamp",
                        "In Unlocked, the green lamp ignores current input.",
                        "moore",
                        "Correct. The state alone determines this Moore output.",
                        "Choose the output model with state-only dependency.",
                    ),
                    _system_function(
                        "locked_alarm_input",
                        "In Locked, force_detected changes the alarm output.",
                        "mealy",
                        "Correct. The output depends on Locked and the current force_detected input. This does not imply that all implementations are clockless.",
                        "Choose the model whose output depends on both state and current input.",
                    ),
                ],
                "Match each access-control output to Moore or Mealy.",
            ),
            _hotspot_payload(
                _fsm_categories(),
                [
                    _system_function(
                        "running_sets_motor",
                        "In Running, motor_enable depends only on the state.",
                        "moore",
                        "Correct. This is a state-only Moore output.",
                        "Choose the output model driven only by the current state.",
                    ),
                    _system_function(
                        "running_reject_signal",
                        "In Running, defect_detected affects reject_gate.",
                        "mealy",
                        "Correct. This is a Mealy output because state and current input both matter.",
                        "Choose the output model with state-and-input dependency.",
                    ),
                ],
                "Match each conveyor output to Moore or Mealy.",
            ),
        ],
    )

    objectives.append(
        {
            "objectiveId": "cps_fsm",
            "title": "Modeling control: Finite State Machines (FSM)",
            "segments": [
                _segment(
                    "cps_fsm_output_models",
                    "FSM elements, Moore, and Mealy output models",
                    "Room_CPS_Topic_4_FSM_MooreMealy",
                    "hotspot_cps_fsm_concepts",
                ),
            ],
            "transitionText": "Jim: States organize discrete behavior. Next, add continuous dynamics inside those modes to build a hybrid model.",
            "tests": [fsm_concepts],
            "objectiveNumber": 4,
            "learningObjective": "Understand states, inputs, transitions, outputs, and Moore vs Mealy.",
            "excludeFromMasteryReport": False,
        }
    )

    hybrid_concepts = _choice_step(
        "choice_cps_hybrid_automaton",
        POINTS_PER_SPLIT_TASK,
        _choice_payload(
            "A 'hybrid automaton' combines:",
            "B",
            "Correct. Hybrid = discrete modes + continuous dynamics.",
            "A hybrid automaton combines discrete modes with continuous behavior inside each mode.",
            [
                _option("A", "A) Two computers", "A hybrid automaton is a mathematical model, not a pair of computers."),
                _option("B", "B) Discrete modes plus continuous behavior inside each mode", "This is the defining combination in a hybrid automaton."),
                _option("C", "C) Only continuous equations", "Continuous equations alone do not include the discrete operating modes."),
                _option("D", "D) Only discrete states", "Discrete states alone do not include the continuous dynamics inside each mode."),
            ],
            instruction="Identify the kinds of behavior combined in a hybrid automaton.",
        ),
        [
            _choice_payload(
                "Which description best defines a hybrid automaton?",
                "A",
                "Correct. It combines discrete operating modes with continuous dynamics inside those modes.",
                "Look for a model containing both discrete and continuous behavior.",
                [
                    _option("A", "A) Discrete operating modes with continuous dynamics in each mode", "This includes both parts of the hybrid model."),
                    _option("B", "B) A computer connected to another computer", "Computer count does not define a hybrid automaton."),
                    _option("C", "C) A model containing only differential equations", "That omits discrete modes and transitions."),
                    _option("D", "D) A state machine with no continuously changing variables", "That is purely discrete rather than hybrid."),
                ],
                instruction="Select the description that defines a hybrid automaton.",
            ),
            _choice_payload(
                "A thermostat has discrete Heat and Wait modes while temperature changes continuously inside each mode. What kind of model is this?",
                "B",
                "Correct. Discrete modes plus continuous temperature dynamics form a hybrid automaton.",
                "Identify the model that combines mode changes with a continuously changing physical value.",
                [
                    _option("A", "A) A purely continuous model", "The Heat and Wait modes are discrete."),
                    _option("B", "B) A hybrid automaton", "It combines discrete modes with continuous temperature behavior."),
                    _option("C", "C) A purely discrete state machine", "Temperature also evolves continuously inside each mode."),
                    _option("D", "D) A parallel computer", "Parallel computing is unrelated to this mode-and-dynamics model."),
                ],
                instruction="Identify the model type used for the thermostat's modes and changing temperature.",
            ),
        ],
    )

    hysteresis = _choice_step(
        "choice_cps_hysteresis",
        POINTS_PER_SPLIT_TASK,
        _choice_payload(
            "An air conditioner switches to Cool at T > 25 degrees C but returns to Wait only at T < 20 degrees C. Why use two thresholds?",
            "B",
            "Correct. The 5-degree gap is hysteresis: it prevents rapid mode chatter and damaging compressor cycling near one boundary.",
            "Think about measurement noise and small temperature changes near a single switching threshold.",
            [
                _option("A", "A) The thresholds are an accidental inconsistency", "The two values are a deliberate control design."),
                _option("B", "B) The gap creates hysteresis and prevents rapid on/off switching", "Separate on and off thresholds stabilize the mode selection."),
                _option("C", "C) The gap increases the sampling frequency", "Sampling rate and switching thresholds are different design choices."),
                _option("D", "D) The gap removes the need for a temperature sensor", "The controller still needs temperature feedback."),
            ],
            instruction="Explain why the air conditioner uses different switch-on and switch-off temperatures.",
        ),
        [
            _choice_payload(
                "A pump starts when a tank falls below 30% and stops only after the tank rises above 70%. What is the main purpose of this gap?",
                "D",
                "Correct. The two thresholds create hysteresis so small level changes do not chatter the pump on and off.",
                "Consider what would happen if start and stop used the same noisy boundary.",
                [
                    _option("A", "A) It converts the level signal from analog to digital", "An ADC performs conversion; the thresholds govern mode switching."),
                    _option("B", "B) It guarantees that the tank can never leak", "Threshold selection cannot guarantee that."),
                    _option("C", "C) It makes the pump a Moore machine", "Hysteresis is a switching-band design, not an FSM output classification."),
                    _option("D", "D) It creates hysteresis and avoids rapid cycling around one level", "The gap stabilizes the switching behavior."),
                ],
                instruction="Interpret the gap between the pump's start and stop water levels.",
            ),
            _choice_payload(
                "A heater turns on below 18 degrees C and turns off above 21 degrees C. Which diagnosis is correct?",
                "A",
                "Correct. The separated thresholds form a hysteresis band that reduces chatter when temperature or measurements fluctuate.",
                "Compare the on threshold with the off threshold.",
                [
                    _option("A", "A) It deliberately uses hysteresis to stabilize switching", "Separate on and off boundaries prevent repeated switching near one value."),
                    _option("B", "B) It violates Nyquist sampling", "Nyquist concerns sampling rate, not the separation between switching thresholds."),
                    _option("C", "C) It is numeric overflow", "No representation limit is being exceeded."),
                    _option("D", "D) It is a parity check", "Parity is an error-detection method for data."),
                ],
                instruction="Interpret the heater's separate switch-on and switch-off thresholds.",
            ),
        ],
    )

    objectives.append(
        {
            "objectiveId": "cps_hybrid",
            "title": "Hybrid automata & hysteresis",
            "segments": [
                _segment(
                    "cps_hybrid_model",
                    "Discrete modes and continuous dynamics",
                    "Room_CPS_Topic_5_Hybrid",
                    "choice_cps_hybrid_automaton",
                ),
                _segment(
                    "cps_hysteresis_control",
                    "Hysteresis and stable switching",
                    "Room_CPS_Topic_5_Hysteresis",
                    "choice_cps_hysteresis",
                ),
            ],
            "transitionText": "Jim: Hybrid models connect discrete decisions to continuous physics. Next, look inside the cyber computer that runs the control.",
            "tests": [hybrid_concepts, hysteresis],
            "objectiveNumber": 5,
            "learningObjective": "Understand mixing discrete modes with continuous behavior (air-con example).",
            "excludeFromMasteryReport": False,
        }
    )

    von_neumann = _choice_step(
        "choice_cps_von_neumann",
        POINTS_PER_SPLIT_TASK,
        _choice_payload(
            "Which list names the three basic parts of a Von Neumann computer?",
            "A",
            "Correct. CPU, memory, and input/output are connected by buses; program instructions and data share memory in the classic model.",
            "Think about the processor, the stored program and data, and the path to external devices.",
            [
                _option("A", "A) CPU, memory, and input/output", "These are the core functional parts joined by buses."),
                _option("B", "B) Screen, mouse, and keyboard", "These are particular peripherals, not the three-part architecture."),
                _option("C", "C) Sensor, motor, and wire", "These are physical-system components, not the computer architecture."),
                _option("D", "D) Compiler, cloud, and battery", "These do not define the Von Neumann model."),
            ],
            instruction="Identify the main components of a Von Neumann computer.",
        ),
        [
            _choice_payload(
                "Which statement correctly describes the classic Von Neumann organization used by many controllers?",
                "C",
                "Correct. A CPU communicates with memory and I/O over buses, and program instructions and data share memory in the classic organization.",
                "Look for CPU, memory, I/O, and the shared stored-program organization.",
                [
                    _option("A", "A) Sensors execute every instruction directly without a CPU", "Sensors provide inputs; they do not replace the processor."),
                    _option("B", "B) Program instructions can never occupy the same memory system as data", "Shared program and data memory is a defining feature of the classic model."),
                    _option("C", "C) CPU, memory, and I/O communicate over buses, with program and data sharing memory", "This describes the classic Von Neumann organization."),
                    _option("D", "D) The actuator stores the program and clocks the ALU", "Actuators act on the process; they are not the program store."),
                ],
                instruction="Select the description of a classic Von Neumann controller architecture.",
            ),
            _choice_payload(
                "Inside a Von Neumann CPU, which pair performs instruction control and arithmetic or logic operations?",
                "B",
                "Correct. The control unit directs instruction execution, while the ALU performs arithmetic and logical operations.",
                "Identify the two main functional parts inside the CPU.",
                [
                    _option("A", "A) ADC and actuator driver", "Those interface with physical signals and loads, not instruction execution inside the CPU."),
                    _option("B", "B) Control unit and arithmetic-logic unit (ALU)", "Together they coordinate and perform CPU operations."),
                    _option("C", "C) Sensor and digital twin", "Those belong to the wider CPS, not the CPU core."),
                    _option("D", "D) Parity bit and PWM output", "These are data-checking and timer/output concepts."),
                ],
                instruction="Identify the CPU components responsible for instruction control and arithmetic or logic.",
            ),
        ],
    )

    fetch_execute = _choice_step(
        "choice_cps_fetch_execute",
        POINTS_PER_SPLIT_TASK,
        _choice_payload(
            "Which basic cycle does a Von Neumann CPU repeatedly perform?",
            "B",
            "Correct. The CPU fetches an instruction from memory and then decodes and executes it before repeating.",
            "Think about how the stored program reaches the CPU and is carried out.",
            [
                _option("A", "A) Cut then paste", "That is an application operation, not the processor cycle."),
                _option("B", "B) Fetch the next instruction, then decode and execute it", "This is the repeated instruction-processing cycle."),
                _option("C", "C) Sleep then erase memory", "Normal execution does not erase memory after each instruction."),
                _option("D", "D) Sample then actuate with no instruction", "A controller may sense and act, but its CPU still runs stored instructions."),
            ],
            instruction="Identify the instruction-processing cycle repeated by a Von Neumann CPU.",
        ),
        [
            _choice_payload(
                "What causes the classic Von Neumann bottleneck?",
                "D",
                "Correct. Instructions and data share memory communication resources, so transfer bandwidth can limit CPU progress.",
                "Focus on the shared path used to move both instructions and data.",
                [
                    _option("A", "A) A controller can contain only one sensor", "The architecture does not impose that sensor limit."),
                    _option("B", "B) Every instruction must be printed before execution", "Printing is unrelated to instruction execution."),
                    _option("C", "C) The ALU cannot perform logic", "Logic operations are a core ALU function."),
                    _option("D", "D) Program instructions and data compete for shared memory-transfer bandwidth", "The shared path can become the speed limit."),
                ],
                instruction="Identify the cause of the Von Neumann bottleneck.",
            ),
            _choice_payload(
                "In the Flynn taxonomy, what does SISD mean for the basic execution model described here?",
                "A",
                "Correct. SISD is a single instruction stream operating on a single data stream.",
                "Expand the letters: Single Instruction, Single Data.",
                [
                    _option("A", "A) One instruction stream operates on one data stream", "This is the definition of SISD."),
                    _option("B", "B) One sensor sends identical data to every actuator", "That does not describe an instruction/data-stream taxonomy."),
                    _option("C", "C) Several instruction streams always execute in parallel", "That would not be Single Instruction."),
                    _option("D", "D) Instructions execute without memory or data", "Execution still uses instructions and data."),
                ],
                instruction="Interpret the SISD category in Flynn's taxonomy.",
            ),
        ],
    )

    objectives.append(
        {
            "objectiveId": "cps_computer",
            "title": "The computer inside: Von Neumann model",
            "segments": [
                _segment(
                    "cps_computer_architecture",
                    "CPU, memory, input/output, and buses",
                    "Room_CPS_Topic_6_VonNeumann",
                    "choice_cps_von_neumann",
                ),
                _segment(
                    "cps_computer_execution",
                    "Fetch-execute, SISD, and the bottleneck",
                    "Room_CPS_Topic_6_VonNeumann_Execution",
                    "choice_cps_fetch_execute",
                ),
            ],
            "transitionText": "Jim: The architecture explains how control instructions run. Next, examine how its bits represent values and how overflow can become unsafe.",
            "tests": [von_neumann, fetch_execute],
            "objectiveNumber": 6,
            "learningObjective": "Understand the basic computer that runs the control.",
            "excludeFromMasteryReport": False,
        }
    )

    twos_complement = _choice_step(
        "choice_cps_twos_complement",
        POINTS_PER_SPLIT_TASK,
        _choice_payload(
            "Why is two's complement commonly used for signed integers?",
            "B",
            "Correct. Two's complement supports signed addition and subtraction with one consistent binary rule and has a single representation for zero.",
            "Think about simplifying signed arithmetic in hardware.",
            [
                _option("A", "A) It makes binary digits look like decimal digits", "The representation is still binary."),
                _option("B", "B) Signed addition and subtraction use one simple rule, with one representation of zero", "These are key advantages of two's complement."),
                _option("C", "C) It guarantees that overflow cannot occur", "Two's complement still has a finite representable range."),
                _option("D", "D) It stores every fraction exactly", "Fractions normally require fixed-point scaling or floating-point representation."),
            ],
            instruction="Identify an advantage of using two's complement for signed integers.",
        ),
        [
            _choice_payload(
                "Which statement about common numeric representations is accurate?",
                "C",
                "Correct. UINT8 is a fixed-width unsigned integer type, while IEEE-754 floating point separates sign, exponent, and significand fields.",
                "Distinguish an unsigned integer type from floating-point representation.",
                [
                    _option("A", "A) UINT8 is an IEEE-754 floating-point format", "UINT8 is an unsigned integer type, not a floating-point format."),
                    _option("B", "B) UINT8 stores values from -128 to 127", "That is the range of an 8-bit signed two's-complement integer."),
                    _option("C", "C) UINT8 is a fixed-width unsigned integer from 0 to 255; IEEE-754 floating point uses sign, exponent, and significand", "This correctly distinguishes the two representations."),
                    _option("D", "D) Every binary format represents all real numbers exactly", "Finite representations have limited range and precision."),
                ],
                instruction="Compare UINT8 integers with IEEE-754 floating-point representation.",
            ),
            _choice_payload(
                "In 8-bit two's complement, which bit pattern represents -1?",
                "D",
                "Correct. All eight bits set represents -1 in 8-bit two's complement.",
                "Form -1 by taking +1, inverting the bits, and adding one.",
                [
                    _option("A", "A) 00000001", "This represents positive 1."),
                    _option("B", "B) 10000000", "This represents -128 in 8-bit two's complement."),
                    _option("C", "C) 01111111", "This represents positive 127."),
                    _option("D", "D) 11111111", "This is the 8-bit two's-complement representation of -1."),
                ],
                instruction="Select the 8-bit two's-complement representation of negative one.",
            ),
        ],
    )

    overflow = _choice_step(
        "choice_cps_overflow_diagnosis",
        POINTS_PER_SPLIT_TASK,
        _choice_payload(
            "A 16-bit signed counter summing sensor values suddenly turns negative and the actuator slams the wrong way. Diagnose.",
            "B",
            "Correct. Signed overflow flips the sign and causes an unsafe action.",
            "The counter exceeded the maximum signed value and wrapped into the negative range.",
            [
                _option("A", "A) The cloud is down", "A cloud fault does not explain a local signed counter changing from positive to negative."),
                _option("B", "B) A signed OVERFLOW wrapped the value past the maximum into a negative number", "This sign reversal is the characteristic result of signed overflow in fixed-width arithmetic."),
                _option("C", "C) The colour is wrong", "Display colour does not change the stored numeric value or actuator command."),
                _option("D", "D) Wi-Fi", "A Wi-Fi fault does not explain fixed-width arithmetic wrapping into a negative value."),
            ],
            instruction="Diagnose the signed sensor counter's unexpected change to a negative value.",
        ),
        [
            _choice_payload(
                "An 8-bit signed counter is 127. After adding one, it becomes -128. What happened?",
                "C",
                "Correct. The signed value exceeded its maximum and overflowed into the negative range.",
                "Look for the fixed-width arithmetic fault that changes the sign after the maximum value is exceeded.",
                [
                    _option("A", "A) The sensor became analog", "Analog conversion does not explain the signed binary wrap from 127 to -128."),
                    _option("B", "B) The network disconnected", "A network fault does not cause this exact numeric boundary behavior."),
                    _option("C", "C) Signed overflow occurred", "The maximum 8-bit signed value was exceeded, so the stored result wrapped negative."),
                    _option("D", "D) The timer stopped", "A stopped timer does not explain the sign change at the numeric maximum."),
                ],
                instruction="Diagnose the 8-bit counter's change from 127 to -128 after adding one.",
            ),
            _choice_payload(
                "A signed motor-command accumulator exceeds its maximum positive value and immediately becomes negative. Which fault occurred?",
                "A",
                "Correct. Fixed-width signed overflow wrapped the result into the negative range.",
                "The key clue is that the sign changes immediately after the maximum signed value is exceeded.",
                [
                    _option("A", "A) Signed overflow", "The positive result exceeded the representable range and wrapped negative."),
                    _option("B", "B) Packet loss", "Packet loss does not produce this numeric boundary wrap."),
                    _option("C", "C) Aliasing", "Aliasing concerns under-sampled signals, not signed arithmetic range."),
                    _option("D", "D) A colour-display fault", "A display fault does not change the accumulator's signed value."),
                ],
                instruction="Diagnose the unexpected sign change in the motor-command accumulator.",
            ),
        ],
    )

    objectives.append(
        {
            "objectiveId": "cps_numbers",
            "title": "Numbers & the overflow trap",
            "segments": [
                _segment(
                    "cps_numbers_representation",
                    "Binary, unsigned, two's complement, and floating point",
                    "Room_CPS_Topic_7_Numbers",
                    "choice_cps_twos_complement",
                ),
                _segment(
                    "cps_numbers_overflow",
                    "Diagnosing and preventing overflow",
                    "Room_CPS_Topic_7_Numbers_Overflow",
                    "choice_cps_overflow_diagnosis",
                ),
            ],
            "transitionText": "Jim: The bit pattern is only safe when its type, range, and checks are designed correctly. Next, connect the computer to external devices.",
            "tests": [twos_complement, overflow],
            "objectiveNumber": 7,
            "learningObjective": "Understand binary representation and why overflow is dangerous.",
            "excludeFromMasteryReport": False,
        }
    )

    _validate_objectives(objectives)
    return objectives


def _validate_objectives(objectives):
    """Fail fast if a future edit breaks the agreed assessment contract."""

    expected_ids = list(SOURCE_QUESTION_NUMBERS)
    task_steps = [step for objective in objectives for step in objective.get("tests", [])]
    actual_ids = []
    variant_count = 0

    for step in task_steps:
        payload_key = {
            "multiple_choice": "choiceTask",
            "hotspot": "hotspotTask",
            "sequence": "sequenceTask",
        }[step["type"]]
        actual_ids.append(step[payload_key]["taskId"])

        variants = step.get("variants", [])
        if [variant.get("variantIndex") for variant in variants] != [1, 2]:
            raise ValueError(f"{actual_ids[-1]} must have variants 1 and 2")

        for variant in variants:
            if variant.get("type") != step["type"]:
                raise ValueError(f"{actual_ids[-1]} variant type differs from its base task")
            variant_payload = variant[payload_key]
            if "taskId" in variant_payload or "pointValue" in variant_payload:
                raise ValueError(f"{actual_ids[-1]} variant contains runtime identity")
        variant_count += len(variants)

    if actual_ids != expected_ids:
        raise ValueError(f"Unexpected task order: {actual_ids}")
    if len(objectives) != 7 or len(task_steps) != 12 or variant_count != 24:
        raise ValueError("CPS part 1 must contain 7 objectives, 12 tasks, and 24 variants")
