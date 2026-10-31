"""Level 4 CPS curriculum data: objectives 8-13 and the final challenge.

This module is intentionally data-only.  ``Tools/update_cps_level4_training.py``
imports :func:`build_objectives` and installs the returned objectives in
``training.json``.  Keeping the task construction here makes the selected
question-bank items and their two replay variants reviewable without touching
the generated JSON by hand.
"""

from __future__ import annotations


OBJECTIVE_POINT_VALUE = 7.0 / 13.0
SPLIT_OBJECTIVE_POINT_VALUE = 7.0 / 26.0
FINAL_POINT_VALUE = 3.0


def option(option_id, label, feedback):
    return {"optionId": option_id, "label": label, "feedback": feedback}


def choice_variant(
    variant_index,
    instruction,
    question,
    correct_option_id,
    correct_feedback,
    wrong_feedback,
    options,
):
    return {
        "variantIndex": variant_index,
        "type": "multiple_choice",
        "choiceTask": {
            "instruction": instruction,
            "question": question,
            "correctOptionId": correct_option_id,
            "correctFeedback": correct_feedback,
            "wrongFeedback": wrong_feedback,
            "options": options,
        },
    }


def choice_test(
    task_id,
    point_value,
    instruction,
    question,
    correct_option_id,
    correct_feedback,
    wrong_feedback,
    options,
    variants,
):
    return {
        "type": "multiple_choice",
        "choiceTask": {
            "taskId": task_id,
            "pointValue": point_value,
            "instruction": instruction,
            "coachYarnNode": "",
            "question": question,
            "correctOptionId": correct_option_id,
            "correctFeedback": correct_feedback,
            "wrongFeedback": wrong_feedback,
            "options": options,
        },
        "variants": variants,
    }


def data_function(function_id, label, description):
    return {
        "functionId": function_id,
        "label": label,
        "description": description,
        "spritePath": "",
    }


def system_function(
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


def hotspot_variant(variant_index, instruction, data_functions, system_functions):
    return {
        "variantIndex": variant_index,
        "type": "hotspot",
        "hotspotTask": {
            "instruction": instruction,
            "dataFunctions": data_functions,
            "systemFunctions": system_functions,
        },
    }


def hotspot_test(
    task_id,
    point_value,
    instruction,
    data_functions,
    system_functions,
    variants,
):
    return {
        "type": "hotspot",
        "hotspotTask": {
            "taskId": task_id,
            "pointValue": point_value,
            "instruction": instruction,
            "coachYarnNode": "",
            "dataFunctions": data_functions,
            "systemFunctions": system_functions,
        },
        "variants": variants,
    }


def sequence_card(card_id, label, correct_index, wrong_feedback):
    return {
        "cardId": card_id,
        "label": label,
        "correctIndex": correct_index,
        "wrongPosFeedback": wrong_feedback,
    }


def sequence_variant(variant_index, instruction, cards):
    return {
        "variantIndex": variant_index,
        "type": "sequence",
        "sequenceTask": {"instruction": instruction, "cards": cards},
    }


def sequence_test(task_id, point_value, instruction, cards, variants):
    return {
        "type": "sequence",
        "sequenceTask": {
            "taskId": task_id,
            "pointValue": point_value,
            "instruction": instruction,
            "coachYarnNode": "",
            "cards": cards,
        },
        "variants": variants,
    }


def assembly_module(
    module_id,
    label,
    description,
    is_required,
    missing_feedback,
    outputs,
    inputs,
):
    return {
        "moduleId": module_id,
        "label": label,
        "description": description,
        "isRequired": is_required,
        "missingFeedback": missing_feedback,
        "outputPorts": [
            {"portId": port_id, "portLabel": port_label}
            for port_id, port_label in outputs
        ],
        "inputPorts": [
            {"portId": port_id, "portLabel": port_label}
            for port_id, port_label in inputs
        ],
    }


def edge(from_module, from_port, to_module, to_port, feedback):
    return {
        "fromModuleId": from_module,
        "fromPortId": from_port,
        "toModuleId": to_module,
        "toPortId": to_port,
        "feedback": feedback,
    }


def segment(segment_id, title, teaching_node, test_task_ids):
    return {
        "segmentId": segment_id,
        "title": title,
        "teachingNode": teaching_node,
        "testTaskIds": test_task_ids,
    }


def objective(
    objective_id,
    objective_number,
    title,
    learning_objective,
    transition_text,
    segments,
    tests,
    *,
    exclude_from_mastery=False,
):
    return {
        "objectiveId": objective_id,
        "title": title,
        "segments": segments,
        "transitionText": transition_text,
        "tests": tests,
        "objectiveNumber": objective_number,
        "learningObjective": learning_objective,
        "excludeFromMasteryReport": exclude_from_mastery,
    }


def build_serial_test():
    return choice_test(
        "choice_cps_serial",
        SPLIT_OBJECTIVE_POINT_VALUE,
        "Identify how a serial interface transfers the bits of a byte.",
        "A SERIAL interface sends bits:",
        "B",
        (
            "Correct. Serial sends bits one after another using a small number "
            "of signal lines. Serial is not inherently slower; speed depends on "
            "the protocol, clock rate, and link design."
        ),
        "Compare how a serial link and a parallel link place bits on their wires.",
        [
            option(
                "A",
                "A) All at once on many data wires",
                "That describes a parallel interface, where several bits travel at once.",
            ),
            option(
                "B",
                "B) One after another on few data wires",
                "Serial transfers bits over time and therefore needs fewer signal lines.",
            ),
            option("C", "C) Never", "Serial links do send binary data."),
            option(
                "D",
                "D) Only as pictures",
                "A serial link can carry many kinds of encoded binary data.",
            ),
        ],
        [
            choice_variant(
                1,
                "Identify the interface style used by the controller's shared data path.",
                (
                    "A controller has very few spare pins, so one data path carries "
                    "the bits of each byte in sequence. Which interface style is this?"
                ),
                "C",
                "Correct. Sending the byte bit by bit over time is serial communication.",
                "Focus on whether the byte uses one sequential path or many simultaneous paths.",
                [
                    option(
                        "A",
                        "A) Parallel, because every bit uses its own data wire",
                        "The scenario says the bits share one sequential data path.",
                    ),
                    option(
                        "B",
                        "B) Analog, because pin count is limited",
                        "Pin count does not turn a digital link into an analog signal.",
                    ),
                    option(
                        "C",
                        "C) Serial, because the bits travel one after another",
                        "A sequential bit stream is the defining serial pattern.",
                    ),
                    option(
                        "D",
                        "D) Parallel, because serial is always slower",
                        "Serial is not inherently slower; actual throughput depends on the implementation.",
                    ),
                ],
            ),
            choice_variant(
                2,
                "Compare the wiring and bit-transfer patterns of serial and parallel interfaces.",
                "Which statement correctly compares serial and parallel interfaces?",
                "A",
                (
                    "Correct. Parallel presents several bits at once on several data "
                    "lines; serial presents bits sequentially on fewer lines."
                ),
                "Compare simultaneous bits per transfer with a sequential bit stream.",
                [
                    option(
                        "A",
                        "A) Parallel uses several data lines at once; serial uses fewer lines over time",
                        "This captures the central wiring and transfer-pattern difference.",
                    ),
                    option(
                        "B",
                        "B) Serial is analog; parallel is digital",
                        "Both styles can carry digital data.",
                    ),
                    option(
                        "C",
                        "C) Serial can only transmit one byte; parallel has no limit",
                        "Both styles can transfer streams of many bytes.",
                    ),
                    option(
                        "D",
                        "D) Parallel always has the higher useful data rate",
                        "Clocking, distance, skew, encoding, and protocol overhead all affect useful data rate.",
                    ),
                ],
            ),
        ],
    )


SPI_FUNCTIONS = [
    data_function("sclk", "SCLK", "Clock generated by the SPI master."),
    data_function("mosi", "MOSI", "Data path from master to slave."),
    data_function("miso", "MISO", "Data path from slave to master."),
    data_function("cs", "CS", "Chip-select line that activates one slave."),
]


def build_spi_test():
    base_feedback = "SPI uses SCLK for timing, MOSI and MISO for opposite data directions, and CS to select a slave."
    return hotspot_test(
        "hotspot_cps_spi_lines",
        SPLIT_OBJECTIVE_POINT_VALUE,
        "Match each SPI job to the line that performs it.",
        SPI_FUNCTIONS,
        [
            system_function(
                "spi_clock",
                "Carries the clock produced by the master.",
                "sclk",
                f"Correct. {base_feedback}",
                "The clock line is SCLK.",
            ),
            system_function(
                "spi_master_to_slave",
                "Carries command data from the master to a slave.",
                "mosi",
                f"Correct. {base_feedback}",
                "Master Out, Slave In is abbreviated MOSI.",
            ),
            system_function(
                "spi_slave_to_master",
                "Returns sensor data from a slave to the master.",
                "miso",
                f"Correct. {base_feedback}",
                "Master In, Slave Out is abbreviated MISO.",
            ),
            system_function(
                "spi_select",
                "Activates the selected slave for this transfer.",
                "cs",
                f"Correct. {base_feedback}",
                "CS selects the active slave.",
            ),
        ],
        [
            hotspot_variant(
                1,
                "Match each controller action to its SPI line.",
                SPI_FUNCTIONS,
                [
                    system_function(
                        "v1_pulse_timing",
                        "The master pulses this line to time valid bits.",
                        "sclk",
                        "Correct. SCLK supplies master-controlled transfer timing.",
                        "Choose the SPI clock line.",
                    ),
                    system_function(
                        "v1_send_register",
                        "The master sends a register address on this line.",
                        "mosi",
                        "Correct. MOSI carries controller-to-sensor data.",
                        "Choose Master Out, Slave In.",
                    ),
                    system_function(
                        "v1_read_register",
                        "The sensor returns the register value on this line.",
                        "miso",
                        "Correct. MISO carries sensor-to-controller data.",
                        "Choose Master In, Slave Out.",
                    ),
                    system_function(
                        "v1_enable_sensor",
                        "The master asserts this line for one selected sensor.",
                        "cs",
                        "Correct. CS activates the intended slave.",
                        "Choose the chip-select line.",
                    ),
                ],
            ),
            hotspot_variant(
                2,
                "Match each role in a multi-slave SPI bus to the correct line.",
                SPI_FUNCTIONS,
                [
                    system_function(
                        "v2_shared_clock",
                        "Shared timing signal driven by the master.",
                        "sclk",
                        "Correct. The master drives SCLK for the bus transfer.",
                        "SPI timing comes from SCLK.",
                    ),
                    system_function(
                        "v2_shared_outbound",
                        "Shared path from the master to the slaves.",
                        "mosi",
                        "Correct. MOSI is the shared outbound data path from the master.",
                        "Look for the line whose name begins with Master Out.",
                    ),
                    system_function(
                        "v2_shared_inbound",
                        "Selected slave returns bits on this shared path.",
                        "miso",
                        "Correct. MISO carries inbound data to the master.",
                        "Look for the line whose name begins with Master In.",
                    ),
                    system_function(
                        "v2_one_per_slave",
                        "One per slave, so only the selected one responds.",
                        "cs",
                        "Correct. Separate CS lines let the master choose one slave.",
                        "The per-slave selection signal is CS.",
                    ),
                ],
            ),
        ],
    )


def build_timer_mode_test():
    return choice_test(
        "choice_cps_timers",
        SPLIT_OBJECTIVE_POINT_VALUE,
        "Identify the purpose of a timer's continuous auto-reload mode.",
        "A timer in CONTINUOUS (auto-reload) mode is used to:",
        "B",
        "Correct. Auto-reload repeatedly restarts the count to create a regular time base.",
        "Compare a repeating timer with a one-shot timer that stops after one interval.",
        [
            option(
                "A",
                "A) Count one interval, then stop",
                "That is one-shot behavior, not continuous auto-reload.",
            ),
            option(
                "B",
                "B) Create a steady, repeating time base",
                "Auto-reload repeats the programmed interval for regular sampling or scheduling.",
            ),
            option("C", "C) Store sensor data", "Memory stores data; a timer measures intervals."),
            option("D", "D) Cool the chip", "A timer does not provide cooling."),
        ],
        [
            choice_variant(
                1,
                "Choose the timer mode that fits the requirement.",
                "A controller must start its sampling loop every 500 microseconds. Which timer behavior fits?",
                "D",
                "Correct. Auto-reload gives the controller a periodic 500-microsecond tick.",
                "The sampling event must recur at a fixed interval without software restarting the timer each time.",
                [
                    option("A", "A) One-shot and stop", "One-shot produces only one interval."),
                    option("B", "B) Input capture", "Input capture records when an external edge occurs."),
                    option("C", "C) Disable the clock", "A disabled clock cannot create sampling ticks."),
                    option("D", "D) Continuous auto-reload", "Auto-reload generates the repeating time base."),
                ],
            ),
            choice_variant(
                2,
                "Compare one-shot and auto-reload timer behavior.",
                "Which statement correctly compares one-shot and auto-reload timer modes?",
                "C",
                "Correct. One-shot ends after one programmed interval; auto-reload repeats that interval.",
                "Focus on whether the timer repeats automatically after reaching its terminal count.",
                [
                    option(
                        "A",
                        "A) Both repeat forever",
                        "One-shot mode stops or waits after its one interval.",
                    ),
                    option(
                        "B",
                        "B) One-shot measures voltage; auto-reload stores data",
                        "Both are timer modes, not voltage measurement or memory.",
                    ),
                    option(
                        "C",
                        "C) One-shot produces one interval; auto-reload produces periodic intervals",
                        "This is the defining difference between the two modes.",
                    ),
                    option(
                        "D",
                        "D) Auto-reload can run only once",
                        "Auto-reload is specifically used for repeated intervals.",
                    ),
                ],
            ),
        ],
    )


TIMER_FEATURES = [
    data_function(
        "input_capture",
        "Input capture",
        "Latches the timer count when an external input edge arrives.",
    ),
    data_function(
        "output_compare",
        "Output compare",
        "Triggers an output action when the timer reaches a programmed count.",
    ),
    data_function(
        "pwm",
        "PWM",
        "Produces a periodic digital waveform with a controllable duty cycle.",
    ),
]


def build_timer_feature_test():
    return hotspot_test(
        "hotspot_cps_timer_features",
        SPLIT_OBJECTIVE_POINT_VALUE,
        "Match each timing job to the timer feature that performs it.",
        TIMER_FEATURES,
        [
            system_function(
                "measure_pulse_edge",
                "Latch the count when a shaft-sensor edge arrives.",
                "input_capture",
                "Correct. Input capture timestamps an external edge by latching the timer count.",
                "Choose the feature that records a count when an input edge occurs.",
            ),
            system_function(
                "toggle_at_count",
                "Toggle a pin when the timer reaches 12,000.",
                "output_compare",
                "Correct. Output compare schedules an action at a programmed counter value.",
                "Choose the feature that compares the timer with a programmed value.",
            ),
            system_function(
                "control_motor_power",
                "A 20 kHz duty cycle controls average motor power.",
                "pwm",
                "Correct. PWM controls average actuator power by changing duty cycle.",
                "Choose the periodic waveform with adjustable duty cycle.",
            ),
        ],
        [
            hotspot_variant(
                1,
                "Match each application to input capture, output compare, or PWM.",
                TIMER_FEATURES,
                [
                    system_function(
                        "v1_echo_time",
                        "Capture both edges of an ultrasonic echo.",
                        "input_capture",
                        "Correct. Captured edge timestamps give the echo duration.",
                        "External-edge timestamps use input capture.",
                    ),
                    system_function(
                        "v1_camera_trigger",
                        "Trigger a camera at a programmed future count.",
                        "output_compare",
                        "Correct. Output compare creates a precisely scheduled output event.",
                        "A programmed future output event uses output compare.",
                    ),
                    system_function(
                        "v1_led_brightness",
                        "Duty cycle controls LED brightness.",
                        "pwm",
                        "Correct. PWM duty cycle controls the average LED power.",
                        "A variable duty-cycle waveform is PWM.",
                    ),
                ],
            ),
            hotspot_variant(
                2,
                "Match each precise timing need to the correct hardware timer feature.",
                TIMER_FEATURES,
                [
                    system_function(
                        "v2_encoder_period",
                        "Latch successive encoder edges to calculate speed.",
                        "input_capture",
                        "Correct. Input capture records the edge times needed for period measurement.",
                        "Choose the feature that latches the counter on external edges.",
                    ),
                    system_function(
                        "v2_valve_edge",
                        "Change a valve output at a programmed count.",
                        "output_compare",
                        "Correct. Output compare ties an output event to a counter match.",
                        "Choose the programmed counter-match output feature.",
                    ),
                    system_function(
                        "v2_heater_power",
                        "Adjust heater power with a fixed-period duty cycle.",
                        "pwm",
                        "Correct. PWM varies duty cycle while keeping a periodic waveform.",
                        "Choose the feature based on adjustable duty cycle.",
                    ),
                ],
            ),
        ],
    )


def build_interrupt_choice_test():
    return choice_test(
        "choice_cps_interrupts",
        SPLIT_OBJECTIVE_POINT_VALUE,
        "Compare interrupts and polling for responding to an emergency input during motion control.",
        (
            "A controller should keep calculating motion but react immediately when "
            "an emergency input arrives. Why use an interrupt instead of repeatedly polling the input?"
        ),
        "B",
        (
            "Correct. The CPU can do useful work until the event requests service, "
            "then pause, run the short ISR, and resume."
        ),
        "Choose the strategy that reacts on demand without spending the main loop busy-checking one input.",
        [
            option(
                "A",
                "A) Interrupts make the CPU ignore the input until the main loop is free",
                "An enabled interrupt requests service when the event occurs.",
            ),
            option(
                "B",
                "B) The CPU can do other work, service the event in an ISR, then resume",
                "This combines the on-demand benefit with the interrupt service and return behavior.",
            ),
            option(
                "C",
                "C) Interrupts need no ISR",
                "The ISR contains the code that services the interrupt event.",
            ),
            option(
                "D",
                "D) Polling always reacts sooner and uses no CPU time",
                "Polling consumes CPU time checking; response also depends on the polling interval.",
            ),
        ],
        [
            choice_variant(
                1,
                "Identify the benefit of an RX interrupt for occasional UART data.",
                (
                    "A UART receives bytes only occasionally while the CPU filters sensor data. "
                    "What is the main advantage of an RX interrupt over constant polling?"
                ),
                "C",
                "Correct. The CPU filters data until a byte arrives, then the ISR handles the receive event.",
                "The receive event is occasional, so consider whether the CPU must keep checking for it.",
                [
                    option(
                        "A",
                        "A) It automatically corrects every corrupted byte",
                        "Interrupt delivery does not provide error correction.",
                    ),
                    option(
                        "B",
                        "B) It removes the need to save and restore execution context",
                        "Interrupt handling still preserves the interrupted program context.",
                    ),
                    option(
                        "C",
                        "C) The CPU does useful work until a received byte requests service",
                        "On-demand service avoids continuous busy-checking.",
                    ),
                    option(
                        "D",
                        "D) It guarantees that the ISR can run for any length of time",
                        "ISRs should normally be short so other time-critical work is not delayed.",
                    ),
                ],
            ),
            choice_variant(
                2,
                "Identify the CPU's response to an accepted timer interrupt.",
                (
                    "A timer reaches its compare value during the main control calculation. "
                    "What should the CPU do when the enabled timer interrupt is accepted?"
                ),
                "A",
                "Correct. The CPU preserves the main program state, runs the timer ISR, and then returns.",
                "An interrupt temporarily redirects execution; it does not discard the main program.",
                [
                    option(
                        "A",
                        "A) Pause safely, run the timer ISR, restore context, and continue",
                        "That is the normal interrupt-and-return pattern.",
                    ),
                    option(
                        "B",
                        "B) Permanently abandon the main program",
                        "The CPU normally resumes the interrupted code after the ISR.",
                    ),
                    option(
                        "C",
                        "C) Delete memory before reacting",
                        "Interrupt handling preserves necessary execution state; it does not delete memory.",
                    ),
                    option(
                        "D",
                        "D) Keep polling until the event disappears",
                        "The enabled interrupt already signaled that the event needs service.",
                    ),
                ],
            ),
        ],
    )


def interrupt_cards(prefix="", labels=None):
    labels = labels or [
        "Event sets the interrupt request (IRQ)",
        "CPU finishes the current instruction and saves context",
        "CPU runs the interrupt service routine (ISR)",
        "CPU restores the saved context",
        "CPU resumes the main program",
    ]
    ids = ["irq", "save", "isr", "restore", "resume"]
    feedback = (
        "The lifecycle is request, finish/save, service, restore, then resume."
    )
    return [
        sequence_card(f"{prefix}{card_id}", label, index, feedback)
        for index, (card_id, label) in enumerate(zip(ids, labels))
    ]


def build_interrupt_sequence_test():
    return sequence_test(
        "sequence_cps_interrupt_lifecycle",
        SPLIT_OBJECTIVE_POINT_VALUE,
        "Order what happens when an enabled interrupt fires.",
        interrupt_cards(),
        [
            sequence_variant(
                1,
                "Put the timer-interrupt lifecycle in execution order.",
                interrupt_cards(
                    "timer_",
                    [
                        "Timer event asserts its IRQ",
                        "CPU completes the current instruction and preserves context",
                        "Timer ISR services and acknowledges the event",
                        "Return-from-interrupt restores the context",
                        "The interrupted control calculation continues",
                    ],
                ),
            ),
            sequence_variant(
                2,
                "Order the steps from an input edge to normal-program continuation.",
                interrupt_cards(
                    "input_",
                    [
                        "Input edge raises the interrupt request",
                        "CPU reaches an instruction boundary and saves execution state",
                        "The vectored handler runs the short ISR",
                        "The saved execution state is restored",
                        "Normal program execution resumes",
                    ],
                ),
            ),
        ],
    )


RELIABILITY_FUNCTIONS = [
    data_function(
        "parity_detection",
        "Parity detection",
        "Detects some bit errors in a received word; it does not correct them.",
    ),
    data_function(
        "tmr_voting",
        "TMR voting",
        "Masks one independently faulty replica by taking the 2-of-3 majority result.",
    ),
    data_function(
        "illegal_state_recovery",
        "Illegal-state recovery",
        "Detects an unused FSM code and moves the controller to a defined safe/error state.",
    ),
    data_function(
        "fail_safe_state",
        "Fail-safe state",
        "Moves the physical system to a predefined safe condition when safe control cannot continue.",
    ),
]


def build_reliability_test():
    return hotspot_test(
        "hotspot_cps_reliability",
        OBJECTIVE_POINT_VALUE,
        "Match each fault scenario to the appropriate detection or response mechanism.",
        RELIABILITY_FUNCTIONS,
        [
            system_function(
                "serial_corruption",
                "Flag a serial frame with a parity mismatch.",
                "parity_detection",
                "Correct. Parity can detect the mismatch, but it cannot reconstruct the correct data.",
                "Choose the mechanism that detects some transmission errors without correcting them.",
            ),
            system_function(
                "one_replica_wrong",
                "One replica is wrong; the other 2 agree.",
                "tmr_voting",
                "Correct. A 2-of-3 voter selects the two agreeing replica outputs and masks one faulty replica.",
                "TMR applies when one of three independent replicated results is wrong and the other two agree.",
            ),
            system_function(
                "fsm_unused_code",
                "Noise puts the FSM into an unused state code.",
                "illegal_state_recovery",
                "Correct. The implementation must detect the unused code and enter a defined safe/error state.",
                "Unused states must have defined recovery behavior, not undefined behavior.",
            ),
            system_function(
                "sensor_lost",
                "Position feedback is lost during closed-loop control.",
                "fail_safe_state",
                "Correct. The controller should command the predefined safe condition for sensor loss.",
                "Choose the response that deliberately moves the physical system to a known safe condition.",
            ),
        ],
        [
            hotspot_variant(
                1,
                "Match each factory fault to the reliability mechanism that addresses it.",
                RELIABILITY_FUNCTIONS,
                [
                    system_function(
                        "v1_uart_parity",
                        "A UART word has unexpected parity.",
                        "parity_detection",
                        "Correct. Parity reports a likely error; retry or another mechanism is needed for recovery.",
                        "Parity is an error detector, not automatic error correction.",
                    ),
                    system_function(
                        "v1_three_channels",
                        "One of 3 voting speed-control channels disagrees.",
                        "tmr_voting",
                        "Correct. The majority output masks the single disagreeing replica.",
                        "Use 2-of-3 voting when one independent replica is faulty and two agree.",
                    ),
                    system_function(
                        "v1_corrupt_mode",
                        "A mode register contains an unused binary code.",
                        "illegal_state_recovery",
                        "Correct. Detecting the code and transitioning to a safe/error state prevents undefined actuation.",
                        "Look for explicit handling of unused FSM state codes.",
                    ),
                    system_function(
                        "v1_feedback_failure",
                        "Both feedback channels fail while the machine moves.",
                        "fail_safe_state",
                        "Correct. With trustworthy control feedback lost, the defined safe response should take over.",
                        "Fail-safe means entering a predefined safe condition when control cannot remain trustworthy.",
                    ),
                ],
            ),
            hotspot_variant(
                2,
                "Match CPS data, voting, state-code, and sensor faults to the appropriate reliability mechanism.",
                RELIABILITY_FUNCTIONS,
                [
                    system_function(
                        "v2_detect_word_error",
                        "A received control word fails its even-parity check.",
                        "parity_detection",
                        "Correct. The parity failure detects possible corruption but does not identify the original bits.",
                        "A parity bit only supports error detection.",
                    ),
                    system_function(
                        "v2_replica_fault",
                        "A and B say STOP; independent C says RUN.",
                        "tmr_voting",
                        "Correct. The 2-of-3 majority is STOP, masking the one faulty replica output.",
                        "The two agreeing independent replicas determine the TMR result.",
                    ),
                    system_function(
                        "v2_unlisted_state",
                        "State code 111 is not a valid operating mode.",
                        "illegal_state_recovery",
                        "Correct. Explicit illegal-state detection should route 111 to the safe/error state.",
                        "Do not leave an unused state code with undefined next-state behavior.",
                    ),
                    system_function(
                        "v2_overtemperature_sensor_loss",
                        "Temperature feedback fails during heating.",
                        "fail_safe_state",
                        "Correct. Heating should move to its predefined safe state because temperature is unknown.",
                        "Choose the predefined physical response used when safe control is impossible.",
                    ),
                ],
            ),
        ],
    )


def build_requirements_test():
    return choice_test(
        "choice_cps_requirements",
        OBJECTIVE_POINT_VALUE,
        "Select a measurable CPS requirement for detecting dangerous vibration.",
        (
            "Stakeholder need: 'Detect dangerous vibration almost instantly and never miss it.' "
            "The vibration of concern contains frequencies up to 1 kHz. Which requirement is best?"
        ),
        "B",
        (
            "Correct. At least 2 kHz follows Nyquist for a 1 kHz signal, while the "
            "deadline and sensor-loss response make the timing and fail-safe behavior explicit."
        ),
        "Choose the statement with a justified sampling rate, a numerical reaction deadline, and a defined fail-safe response.",
        [
            option(
                "A",
                "A) React fast and be accurate",
                "Fast and accurate are goals, but they contain no measurable limits.",
            ),
            option(
                "B",
                "B) Sample at >=2 kHz, decide within 5 ms, and command a safe stop if the vibration sensor is lost",
                "The sampling rate covers the 1 kHz content, the deadline is numerical, and sensor loss has a defined response.",
            ),
            option(
                "C",
                "C) Use a timer and a large display",
                "This prescribes components without defining required CPS performance.",
            ),
            option(
                "D",
                "D) Sample at 500 Hz and stop eventually",
                "500 Hz is below the 2 kHz Nyquist minimum for 1 kHz content, and eventually is not a deadline.",
            ),
        ],
        [
            choice_variant(
                1,
                "Select a testable requirement for the spindle's vibration monitoring and automatic shutdown.",
                (
                    "A spindle monitor must detect dangerous vibration components up to 800 Hz "
                    "and shut down autonomously when danger is confirmed. Which specification is strongest?"
                ),
                "C",
                (
                    "Correct. A sampling rate of at least 1.6 kHz covers 800 Hz by Nyquist, "
                    "and the decision deadline and safe response are explicit."
                ),
                "Look for numerical sampling and timing limits plus defined autonomous and fail-safe behavior.",
                [
                    option(
                        "A",
                        "A) Watch the spindle closely",
                        "This does not state what the CPS must measure or how quickly it must act.",
                    ),
                    option(
                        "B",
                        "B) Sample at 800 Hz and respond soon",
                        "800 Hz does not meet the Nyquist minimum for content up to 800 Hz, and soon is not measurable.",
                    ),
                    option(
                        "C",
                        "C) Sample at >=1.6 kHz, decide within 4 ms, stop automatically on danger, and safe-stop on sensor loss",
                        "This gives a justified sample-rate minimum, a deadline, autonomy, and a fail-safe state.",
                    ),
                    option(
                        "D",
                        "D) Store vibration data in binary",
                        "Binary storage does not define sensing or reaction performance.",
                    ),
                ],
            ),
            choice_variant(
                2,
                "Select the requirement that covers the stated pressure-control performance and safety needs.",
                (
                    "A pressure-control CPS must cover 0-10 bar with +/-0.05 bar accuracy, "
                    "react within 8 ms, operate autonomously, and remain safe after sensor loss. Which statement fits?"
                ),
                "D",
                "Correct. The statement preserves the stated range, accuracy, deadline, autonomy, and fail-safe response.",
                "A complete CPS requirement should quantify the stated measurement and timing needs and define abnormal behavior.",
                [
                    option(
                        "A",
                        "A) Measure pressure well and react quickly",
                        "Well and quickly are not measurable limits.",
                    ),
                    option(
                        "B",
                        "B) Cover 0-10 bar but let an operator decide whenever available",
                        "This omits accuracy and deadline and contradicts autonomous operation.",
                    ),
                    option(
                        "C",
                        "C) Use a pressure sensor, a CPU, and a red lamp",
                        "A component list does not define required performance or fail-safe behavior.",
                    ),
                    option(
                        "D",
                        "D) Measure 0-10 bar to +/-0.05 bar, decide within 8 ms, control autonomously, and safe-stop if pressure feedback is lost",
                        "Every stakeholder dimension is converted into a clear requirement.",
                    ),
                ],
            ),
        ],
    )


def build_testing_test():
    return choice_test(
        "choice_cps_hil_safest_test",
        OBJECTIVE_POINT_VALUE,
        "Select a safe way to test new control software before deployment on a real machine.",
        "Before running new control software on the real machine, the safest test is:",
        "B",
        "Correct. HIL finds dangerous bugs safely before real deployment.",
        "Hardware-in-the-Loop tests the real controller against a simulated plant before the real machine is exposed.",
        [
            option("A", "A) Run it live and hope", "Running unverified software on the real machine can expose people and equipment to unsafe behavior."),
            option("B", "B) Hardware-in-the-Loop: test the real controller against a simulated plant first", "This preserves the real controller while keeping the hazardous plant simulated."),
            option("C", "C) Ask a colleague", "A colleague's opinion is not controlled verification evidence."),
            option("D", "D) Check the logo", "The logo provides no evidence about control behavior or safety."),
        ],
        [
            choice_variant(
                1,
                "Identify the setup used for Hardware-in-the-Loop testing.",
                "Which setup is Hardware-in-the-Loop testing?",
                "C",
                "Correct. HIL connects the real controller to a simulated plant.",
                "Keep the controller hardware real and the hazardous physical plant simulated.",
                [
                    option("A", "A) A simulated controller connected to the real hazardous machine", "HIL normally keeps the real controller and simulates the plant."),
                    option("B", "B) A colleague reading the source code", "Code review is useful but is not an HIL setup."),
                    option("C", "C) The real controller connected to a simulated plant", "This is the defining HIL arrangement."),
                    option("D", "D) The real machine running untested software", "That exposes the real plant before safe verification."),
                ],
            ),
            choice_variant(
                2,
                "Identify a reason to use HIL before deploying control software on a real machine.",
                "Why use HIL before deploying new control software on the real machine?",
                "A",
                "Correct. HIL can reveal dangerous controller and timing problems without risking the real plant.",
                "The main safety benefit comes from testing real controller behavior against a simulated physical process.",
                [
                    option("A", "A) It finds dangerous bugs using the real controller without exposing the real plant", "This is the main pre-deployment safety advantage of HIL."),
                    option("B", "B) It guarantees that software has no defects", "Testing provides evidence but cannot guarantee that no defect exists."),
                    option("C", "C) It removes the need for requirements", "HIL results still need explicit pass/fail requirements."),
                    option("D", "D) It checks whether the product logo is correct", "Logo appearance is unrelated to control-system verification."),
                ],
            ),
        ],
    )


def build_loop_payload(
    prefix,
    system_name,
    process_label,
    sensor_label,
    controller_label,
    actuator_label,
    timer_label,
    distractor_a_label,
    distractor_b_label,
    instruction,
):
    process_id = f"{prefix}physical_process"
    sensor_id = f"{prefix}sensor_adc"
    controller_id = f"{prefix}microcontroller"
    actuator_id = f"{prefix}actuator_driver"
    timer_id = f"{prefix}timer_clock"
    distractor_a_id = f"{prefix}wall_poster"
    distractor_b_id = f"{prefix}coffee_machine"

    return {
        "instruction": instruction,
        "missingModuleFeedback": (
            f"A closed {system_name} CPS loop needs the physical process, sensing "
            "and conversion, computation, actuation, and a sampling time base."
        ),
        "extraModuleFeedback": (
            f"This module is a distractor and is not required for the {system_name} control loop."
        ),
        "modules": [
            assembly_module(
                process_id,
                process_label,
                "The real physical process being monitored and controlled.",
                True,
                "The loop must include the physical process whose state is sensed and changed.",
                [("state_out", "Physical State")],
                [("actuation_in", "Actuation")],
            ),
            assembly_module(
                sensor_id,
                sensor_label,
                "Measures the physical state and converts it into a digital sample.",
                True,
                "The controller needs a sensor and ADC to observe the physical process.",
                [("sample_out", "Digital Sample")],
                [("state_in", "Physical State")],
            ),
            assembly_module(
                controller_id,
                controller_label,
                "Runs the CPS decision and control logic on each sample.",
                True,
                "The loop needs computation to turn samples into control commands.",
                [("control_out", "Control Command")],
                [
                    ("sample_in", "Digital Sample"),
                    ("tick_in", "Sampling Tick"),
                ],
            ),
            assembly_module(
                actuator_id,
                actuator_label,
                "Converts the controller command into a physical action.",
                True,
                "The actuator and driver are required to affect the physical process.",
                [("actuation_out", "Actuation")],
                [("control_in", "Control Command")],
            ),
            assembly_module(
                timer_id,
                timer_label,
                "Provides the periodic timing signal for sampling and control.",
                True,
                "The timer or clock is required to set the sampling rhythm.",
                [("tick_out", "Sampling Tick")],
                [],
            ),
            assembly_module(
                distractor_a_id,
                distractor_a_label,
                "A distractor that does not sense, compute, actuate, or time the loop.",
                False,
                "",
                [],
                [],
            ),
            assembly_module(
                distractor_b_id,
                distractor_b_label,
                "A distractor that is unrelated to the required closed control path.",
                False,
                "",
                [],
                [],
            ),
        ],
        "requiredEdges": [
            edge(
                process_id,
                "state_out",
                sensor_id,
                "state_in",
                "The physical state must feed the sensor and ADC.",
            ),
            edge(
                sensor_id,
                "sample_out",
                controller_id,
                "sample_in",
                "The sensor and ADC must provide a digital sample to the controller.",
            ),
            edge(
                controller_id,
                "control_out",
                actuator_id,
                "control_in",
                "The controller must send its command to the actuator and driver.",
            ),
            edge(
                actuator_id,
                "actuation_out",
                process_id,
                "actuation_in",
                "Actuation must return to the physical process to close the loop.",
            ),
            edge(
                timer_id,
                "tick_out",
                controller_id,
                "tick_in",
                "The timer or clock must drive the controller's sampling rhythm.",
            ),
        ],
        "forbiddenEdges": [
            edge(
                distractor_a_id,
                "",
                controller_id,
                "sample_in",
                f"{distractor_a_label} is a distractor and cannot provide a sensor sample.",
            ),
            edge(
                distractor_b_id,
                "",
                actuator_id,
                "control_in",
                f"{distractor_b_label} is a distractor and cannot provide a control command.",
            ),
        ],
    }


def assembly_variant(variant_index, payload):
    return {
        "variantIndex": variant_index,
        "type": "assembly",
        "assemblyTask": payload,
    }


def build_final_assembly_test():
    base_payload = build_loop_payload(
        "",
        "generic",
        "Physical Process",
        "Sensor + ADC",
        "Microcontroller (Compute)",
        "Actuator + Driver",
        "Timer / Clock",
        "Wall Poster",
        "Coffee Machine",
        "Build a closed CPS control loop.",
    )
    base_payload.update(
        {
            "taskId": "assembly_cps",
            "pointValue": FINAL_POINT_VALUE,
            "coachYarnNode": "",
        }
    )
    return {
        "type": "assembly",
        "assemblyTask": base_payload,
        "variants": [
            assembly_variant(
                1,
                build_loop_payload(
                    "oven_",
                    "conveyor-oven",
                    "Conveyor Oven",
                    "Temperature Sensor + ADC",
                    "Industrial Controller",
                    "Heater Driver + Heater",
                    "Sampling Timer",
                    "Shift Calendar",
                    "Break-room Kettle",
                    "Build the closed temperature-control CPS for a conveyor oven.",
                ),
            ),
            assembly_variant(
                2,
                build_loop_payload(
                    "tank_",
                    "tank-level",
                    "Water Tank",
                    "Level Sensor + ADC",
                    "Embedded Controller",
                    "Valve Driver + Valve",
                    "Control-loop Clock",
                    "Safety Poster",
                    "Office Printer",
                    "Build the closed level-control CPS for a water tank.",
                ),
            ),
        ],
    }


def build_objectives():
    """Return CPS objectives 8-13 plus the ungraded final-system objective."""

    serial_test = build_serial_test()
    spi_test = build_spi_test()
    timer_mode_test = build_timer_mode_test()
    timer_feature_test = build_timer_feature_test()
    interrupt_choice_test = build_interrupt_choice_test()
    interrupt_sequence_test = build_interrupt_sequence_test()
    reliability_test = build_reliability_test()
    requirements_test = build_requirements_test()
    testing_test = build_testing_test()
    final_test = build_final_assembly_test()

    return [
        objective(
            "cps_interfaces",
            8,
            "Connecting cyber to physical: interfaces",
            (
                "Compare serial and parallel transfer, understand asynchronous serial "
                "framing, and identify the purpose of each SPI line."
            ),
            (
                "Jim: Good. The interfaces now carry data in both directions. "
                "Next, timers determine exactly when the controller samples and acts."
            ),
            [
                segment(
                    "cps_interfaces_parallel_serial",
                    "Parallel and serial interfaces",
                    "Room_CPS_Topic_8_Interfaces",
                    ["choice_cps_serial"],
                ),
                segment(
                    "cps_interfaces_async_spi",
                    "Asynchronous serial and SPI",
                    "Room_CPS_Topic_8_Interfaces_AsyncSPI",
                    ["hotspot_cps_spi_lines"],
                ),
            ],
            [serial_test, spi_test],
        ),
        objective(
            "cps_timers",
            9,
            "Timing and hardware timers",
            (
                "Distinguish one-shot and auto-reload timing and select input capture, "
                "output compare, or PWM for a hardware timing job."
            ),
            (
                "Jim: Exactly. The controller has a reliable time base. "
                "Now interrupts let it react to important events without busy-waiting."
            ),
            [
                segment(
                    "cps_timers_modes",
                    "One-shot and auto-reload modes",
                    "Room_CPS_Topic_9_Timers",
                    ["choice_cps_timers"],
                ),
                segment(
                    "cps_timers_capture_compare",
                    "Input capture, output compare, and PWM",
                    "Room_CPS_Topic_9_Timers_CaptureCompare",
                    ["hotspot_cps_timer_features"],
                ),
            ],
            [timer_mode_test, timer_feature_test],
        ),
        objective(
            "cps_interrupts",
            10,
            "Polling, interrupts, and real-time reaction",
            (
                "Compare polling and interrupts, trace the interrupt lifecycle, and "
                "distinguish reactive, interactive, and vectored event handling."
            ),
            (
                "Jim: Good. Events can now reach the right handler at the right time. "
                "Because a CPS changes the physical world, we must make faults predictable and safe."
            ),
            [
                segment(
                    "cps_interrupts_polling_irq",
                    "Polling, IRQ lifecycle, and comparison",
                    "Room_CPS_Topic_10_Interrupts",
                    ["choice_cps_interrupts"],
                ),
                segment(
                    "cps_interrupts_lifecycle",
                    "Reactive, timer-triggered, and vectored interrupts",
                    "Room_CPS_Topic_10_Interrupts_Lifecycle",
                    ["sequence_cps_interrupt_lifecycle"],
                ),
            ],
            [interrupt_choice_test, interrupt_sequence_test],
        ),
        objective(
            "cps_reliability",
            11,
            "Reliability, safety, and error handling",
            (
                "Separate error detection from fault masking, recover unused FSM states, "
                "and define fail-safe physical behavior."
            ),
            (
                "Jim: That gives each important fault a defined response. "
                "Next, turn stakeholder needs into measurable CPS requirements."
            ),
            [
                segment(
                    "cps_reliability_response",
                    "Error detection, fault masking, recovery, and fail-safe response",
                    "Room_CPS_Topic_11_Reliability_Response",
                    ["hotspot_cps_reliability"],
                ),
            ],
            [reliability_test],
        ),
        objective(
            "cps_requirements",
            12,
            "Deriving measurable CPS requirements",
            (
                "Express deadline, sampling, accuracy, range, autonomy, and fail-safe "
                "needs as clear quantitative requirements."
            ),
            (
                "Jim: Correct. Those needs are now measurable specifications. "
                "Finally, gather evidence that the implemented CPS meets them safely."
            ),
            [
                segment(
                    "cps_requirements_specification",
                    "Requirement dimensions and measurable specification",
                    "Room_CPS_Topic_12_Requirements_Specification",
                    ["choice_cps_requirements"],
                ),
            ],
            [requirements_test],
        ),
        objective(
            "cps_testing",
            13,
            "Testing and verifying a CPS",
            (
                "Choose FSM, HIL, timing, boundary, and fault-injection tests and judge "
                "their measured results against explicit pass/fail limits."
            ),
            (
                "Jim: Good. The controller has evidence for behavior, timing, range, and safety. "
                "Now assemble the complete closed CPS loop."
            ),
            [
                segment(
                    "cps_testing_simulation_hil",
                    "Evidence, simulation, HIL, and targeted CPS tests",
                    "Room_CPS_Topic_13_Testing_SimulationHIL",
                    ["choice_cps_hil_safest_test"],
                ),
            ],
            [testing_test],
        ),
        objective(
            "cps_system_final",
            0,
            "Final system challenge",
            "",
            (
                "Jim: That completes the CPS loop. Return to the mentor desk for the room close-out."
            ),
            [
                segment(
                    "cps_system_final",
                    "Closed CPS control loop",
                    "Room_CPS_Final_System",
                    ["assembly_cps"],
                )
            ],
            [final_test],
            exclude_from_mastery=True,
        ),
    ]
