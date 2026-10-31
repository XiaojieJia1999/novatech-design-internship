import json
from pathlib import Path


TRAINING_JSON = Path("Assets/Resources/Training/training.json")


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


def assembly_variant(
    variant_index,
    instruction,
    system_name,
    setpoint_label,
    sensor_label,
    controller_label,
    actuator_label,
    process_output_label,
    distractor_label,
):
    return {
        "variantIndex": variant_index,
        "type": "assembly",
        "assemblyTask": {
            "instruction": instruction,
            "missingModuleFeedback": (
                f"A {system_name} needs a set-point input, feedback sensor, "
                "controller, and actuator."
            ),
            "extraModuleFeedback": (
                f"This module is not required for the {system_name}."
            ),
            "modules": [
                assembly_module(
                    "set_point_input",
                    setpoint_label,
                    f"Provides the target value for the {system_name}.",
                    True,
                    "The controller needs the set-point so it knows the target.",
                    [("setpoint_out", "Set-point")],
                    [],
                ),
                assembly_module(
                    "temperature_sensor",
                    sensor_label,
                    f"Measures the actual output for feedback in the {system_name}.",
                    True,
                    "The loop needs a sensor to measure the actual output.",
                    [("temp_out", "Measured Output")],
                    [("oil_heat_in", process_output_label)],
                ),
                assembly_module(
                    "controller",
                    controller_label,
                    "Compares set-point and feedback, then sends the actuator command.",
                    True,
                    "The controller is needed to compare the target with feedback.",
                    [("heater_cmd_out", "Actuator Command")],
                    [("setpoint_in", "Set-point"), ("sensor_in", "Feedback")],
                ),
                assembly_module(
                    "heater",
                    actuator_label,
                    f"Changes the plant output in the {system_name}.",
                    True,
                    "The actuator is needed to change the controlled output.",
                    [("heat_out", process_output_label)],
                    [("cmd_in", "Actuator Command")],
                ),
                assembly_module(
                    "wifi_router",
                    "Wi-Fi Router",
                    "Network equipment that is not part of this local feedback loop.",
                    False,
                    "",
                    [],
                    [],
                ),
                assembly_module(
                    "printer",
                    distractor_label,
                    "A distractor device that is not part of the control loop.",
                    False,
                    "",
                    [],
                    [],
                ),
            ],
            "requiredEdges": [
                edge(
                    "set_point_input",
                    "setpoint_out",
                    "controller",
                    "setpoint_in",
                    "The set-point must feed the controller.",
                ),
                edge(
                    "temperature_sensor",
                    "temp_out",
                    "controller",
                    "sensor_in",
                    "The measured output must feed back to the controller.",
                ),
                edge(
                    "controller",
                    "heater_cmd_out",
                    "heater",
                    "cmd_in",
                    "The controller must command the actuator.",
                ),
                edge(
                    "heater",
                    "heat_out",
                    "temperature_sensor",
                    "oil_heat_in",
                    (
                        "The actuator changes the plant output, and the sensor "
                        "measures that result as feedback."
                    ),
                ),
            ],
            "forbiddenEdges": [
                edge(
                    "wifi_router",
                    "",
                    "controller",
                    "sensor_in",
                    "A Wi-Fi router is a distractor and should not feed the controller.",
                ),
                edge(
                    "printer",
                    "",
                    "heater",
                    "cmd_in",
                    (
                        f"{distractor_label} is a distractor and should not "
                        "command the actuator."
                    ),
                ),
            ],
        },
    }


SENSOR_DATA = [
    data_function("position", "Position", "A measured location, angle, or displacement."),
    data_function("temperature", "Temperature", "A measured thermal condition."),
    data_function("force", "Force", "A measured push, pull, load, or pressure."),
    data_function("light", "Light", "A measured light level or optical signal."),
]


ACTUATOR_DATA = [
    data_function(
        "dc_motor",
        "Direct-current motor",
        "Continuous electrical rotary motion.",
    ),
    data_function(
        "stepper_motor",
        "Stepper motor",
        "Step-by-step electrical rotary positioning.",
    ),
    data_function(
        "servo_motor",
        "Servo motor",
        "Feedback-controlled position, speed, and torque.",
    ),
    data_function(
        "solenoid",
        "Solenoid",
        "Fast on/off short-stroke linear motion.",
    ),
    data_function(
        "pneumatic_cylinder",
        "Pneumatic cylinder",
        "Fast compressed-air linear motion.",
    ),
    data_function(
        "hydraulic_cylinder",
        "Hydraulic cylinder",
        "Very high-force pressurized-oil linear motion.",
    ),
]


VARIANTS = {
    "sequence_mech_overview": [
        {
            "variantIndex": 1,
            "type": "sequence",
            "sequenceTask": {
                "instruction": "Put the smart-machine action chain in order.",
                "cards": [
                    {
                        "cardId": "controller_decides",
                        "label": "Controller decides the response",
                        "correctIndex": 1,
                        "wrongPosFeedback": (
                            "The controller decides after the sensor information is available."
                        ),
                    },
                    {
                        "cardId": "actuator_changes",
                        "label": "Actuator changes the machine output",
                        "correctIndex": 2,
                        "wrongPosFeedback": (
                            "The actuator acts after the controller chooses what to do."
                        ),
                    },
                    {
                        "cardId": "sensor_measures",
                        "label": "Sensor measures the physical state",
                        "correctIndex": 0,
                        "wrongPosFeedback": (
                            "A mechatronic system starts by sensing the real physical state."
                        ),
                    },
                ],
            },
        },
        {
            "variantIndex": 2,
            "type": "sequence",
            "sequenceTask": {
                "instruction": "Order the mechatronic information-to-action flow.",
                "cards": [
                    {
                        "cardId": "logic_runs",
                        "label": "Logic compares the input with the goal",
                        "correctIndex": 1,
                        "wrongPosFeedback": (
                            "Logic needs sensor input before it can compare and decide."
                        ),
                    },
                    {
                        "cardId": "physical_input",
                        "label": "Physical condition is measured",
                        "correctIndex": 0,
                        "wrongPosFeedback": (
                            "The system must measure the physical condition first."
                        ),
                    },
                    {
                        "cardId": "motion_output",
                        "label": "Motor or actuator produces the action",
                        "correctIndex": 2,
                        "wrongPosFeedback": "The action happens after the decision stage.",
                    },
                ],
            },
        },
    ],
    "hotspot_mech_sensors": [
        hotspot_variant(
            1,
            "Match each sensor example to the physical property it measures.",
            SENSOR_DATA,
            [
                system_function(
                    "rtd",
                    "Resistance temperature detector",
                    "temperature",
                    (
                        "Correct. A resistance temperature detector measures "
                        "temperature accurately and stably."
                    ),
                    "A resistance temperature detector belongs with temperature.",
                ),
                system_function(
                    "lvdt",
                    "Linear variable differential transformer",
                    "position",
                    (
                        "Correct. A linear variable differential transformer "
                        "measures linear displacement."
                    ),
                    (
                        "A linear variable differential transformer belongs with "
                        "position or linear displacement."
                    ),
                ),
                system_function(
                    "strain_gauge",
                    "Strain gauge",
                    "force",
                    (
                        "Correct. A strain gauge is used to measure strain related "
                        "to force or load."
                    ),
                    "A strain gauge belongs with force or load measurement.",
                ),
                system_function(
                    "photodiode",
                    "Photodiode",
                    "light",
                    "Correct. A photodiode converts light into an electrical signal.",
                    "A photodiode belongs with light measurement.",
                ),
            ],
        ),
        hotspot_variant(
            2,
            "Match each sensor example to the physical property it measures.",
            SENSOR_DATA,
            [
                system_function(
                    "thermistor",
                    "Thermistor",
                    "temperature",
                    "Correct. A thermistor measures temperature over a limited range.",
                    "A thermistor belongs with temperature.",
                ),
                system_function(
                    "potentiometer",
                    "Linear potentiometer",
                    "position",
                    (
                        "Correct. A linear potentiometer measures displacement through "
                        "a moving contact."
                    ),
                    "A linear potentiometer belongs with position or displacement.",
                ),
                system_function(
                    "pressure_transducer",
                    "Pressure transducer",
                    "force",
                    (
                        "Correct. Pressure is force distributed over area, so this "
                        "belongs with force or pressure measurement."
                    ),
                    "A pressure transducer belongs with force or pressure measurement.",
                ),
                system_function(
                    "phototransistor",
                    "Phototransistor",
                    "light",
                    (
                        "Correct. A phototransistor detects light and produces an "
                        "electrical response."
                    ),
                    "A phototransistor belongs with light measurement.",
                ),
            ],
        ),
    ],
    "choice_mech_sensors_highest_accuracy_temperature": [
        choice_variant(
            1,
            "Choose the temperature sensor with the best accuracy and stability.",
            (
                "A water bath needs stable temperature feedback around 80 degrees "
                "Celsius, and accuracy matters more than low cost. Best sensor?"
            ),
            "B",
            (
                "Correct. A resistance temperature detector is the best fit when "
                "temperature accuracy and stability are the priority."
            ),
            (
                "Choose by the requirement: accuracy and stability are more important "
                "than cost or extreme range."
            ),
            [
                option(
                    "A",
                    "A) Thermocouple",
                    (
                        "A thermocouple is rugged and wide-range, but it is not usually "
                        "the most accurate option here."
                    ),
                ),
                option(
                    "B",
                    "B) Resistance temperature detector",
                    (
                        "A resistance temperature detector is accurate and stable for "
                        "controlled temperature measurement."
                    ),
                ),
                option(
                    "C",
                    "C) Thermistor",
                    (
                        "A thermistor is sensitive and cheap over a limited range, but "
                        "it is not the best industrial stability choice."
                    ),
                ),
                option("D", "D) Encoder", "An encoder measures position or rotation, not temperature."),
            ],
        ),
        choice_variant(
            2,
            "Choose the temperature sensor with the best accuracy and stability.",
            (
                "A calibration oven needs highly stable temperature measurement near "
                "200 degrees Celsius. Which sensor is usually best?"
            ),
            "C",
            (
                "Correct. A resistance temperature detector is usually chosen for high "
                "accuracy and stable temperature measurement."
            ),
            "Look for the temperature sensor whose strength is accuracy and stability.",
            [
                option(
                    "A",
                    "A) Thermistor",
                    (
                        "A thermistor is low cost and sensitive, but usually over a "
                        "narrower range with less long-term stability."
                    ),
                ),
                option(
                    "B",
                    "B) Thermocouple",
                    (
                        "A thermocouple is excellent for rugged high-temperature ranges, "
                        "but not the highest-accuracy choice here."
                    ),
                ),
                option(
                    "C",
                    "C) Resistance temperature detector",
                    (
                        "A resistance temperature detector is the best fit for accurate, "
                        "stable temperature measurement."
                    ),
                ),
                option("D", "D) Load cell", "A load cell measures force or weight, not temperature."),
            ],
        ),
    ],
    "choice_mech_sensors_furnace_range_ruggedness": [
        choice_variant(
            1,
            "Choose the best temperature sensor for a hot rugged measurement.",
            (
                "Measure exhaust gas up to 900 degrees Celsius in a vibrating duct. "
                "Wide range and ruggedness matter more than fine accuracy. Best sensor?"
            ),
            "A",
            "Correct. A thermocouple is rugged and covers high temperature ranges.",
            "This requirement prioritizes temperature range and ruggedness.",
            [
                option("A", "A) Thermocouple", "A thermocouple is rugged and suitable for high-temperature measurement."),
                option("B", "B) Thermistor", "A thermistor is too limited for this high-temperature rugged setting."),
                option("C", "C) Photodiode", "A photodiode measures light, not exhaust gas temperature."),
                option("D", "D) Linear potentiometer", "A linear potentiometer measures displacement, not temperature."),
            ],
        ),
        choice_variant(
            2,
            "Choose the best temperature sensor for a hot rugged measurement.",
            (
                "A kiln must be measured from room temperature to about 1100 degrees "
                "Celsius. Cost and ruggedness matter more than laboratory accuracy. "
                "Best sensor?"
            ),
            "D",
            "Correct. A thermocouple is the practical choice for high-temperature kiln measurement.",
            "Choose the sensor with wide high-temperature range and rugged industrial suitability.",
            [
                option("A", "A) Light dependent resistor", "A light dependent resistor measures light level, not kiln temperature."),
                option(
                    "B",
                    "B) Resistance temperature detector",
                    (
                        "A resistance temperature detector is accurate, but its "
                        "temperature range is usually not as wide as a thermocouple "
                        "for this case."
                    ),
                ),
                option("C", "C) Encoder", "An encoder measures position or rotation, not temperature."),
                option("D", "D) Thermocouple", "A thermocouple is rugged and suitable for very high temperature ranges."),
            ],
        ),
    ],
    "choice_mech_sensors_position_linear_displacement": [
        choice_variant(
            1,
            "Choose the best position sensor for the stated property requirements.",
            (
                "A hydraulic press must measure ram displacement accurately without "
                "sliding contact, and the environment is harsh. Best sensor?"
            ),
            "C",
            (
                "Correct. A linear variable differential transformer gives accurate "
                "non-contact linear displacement measurement and is rugged."
            ),
            (
                "Match the sensor to linear displacement, non-contact operation, "
                "accuracy, and ruggedness."
            ),
            [
                option(
                    "A",
                    "A) Incremental encoder",
                    (
                        "An incremental encoder is strong for rotary feedback, but this "
                        "is harsh non-contact linear displacement."
                    ),
                ),
                option("B", "B) Linear potentiometer", "A linear potentiometer is simple, but the sliding contact can wear."),
                option(
                    "C",
                    "C) Linear variable differential transformer",
                    (
                        "A linear variable differential transformer is non-contact, "
                        "accurate, and rugged for linear displacement."
                    ),
                ),
                option("D", "D) Thermocouple", "A thermocouple measures temperature, not displacement."),
            ],
        ),
        choice_variant(
            2,
            "Choose the best position sensor for the stated property requirements.",
            (
                "A valve stem needs reliable linear displacement feedback with "
                "excellent accuracy and no mechanical contact. Best sensor?"
            ),
            "A",
            (
                "Correct. A linear variable differential transformer is a strong fit "
                "for accurate non-contact linear displacement feedback."
            ),
            "The key requirements are linear displacement, non-contact measurement, and excellent accuracy.",
            [
                option(
                    "A",
                    "A) Linear variable differential transformer",
                    (
                        "A linear variable differential transformer is accurate and "
                        "non-contact for linear displacement."
                    ),
                ),
                option(
                    "B",
                    "B) Linear potentiometer",
                    (
                        "A linear potentiometer uses contact, so it is not the best fit "
                        "when contact wear must be avoided."
                    ),
                ),
                option("C", "C) Photodiode", "A photodiode measures light, not valve stem position."),
                option("D", "D) Thermistor", "A thermistor measures temperature, not displacement."),
            ],
        ),
    ],
    "choice_mech_sensors_light_fast_precise": [
        choice_variant(
            1,
            "Choose the best light sensor for the stated property requirements.",
            (
                "A machine counts tiny parts by detecting a fast beam break. Response "
                "time and precision matter more than low cost. Best sensor?"
            ),
            "B",
            (
                "Correct. A photodiode responds quickly and is suitable for precise "
                "high-speed optical detection."
            ),
            "High-speed optical counting needs a fast light sensor.",
            [
                option(
                    "A",
                    "A) Light dependent resistor",
                    (
                        "A light dependent resistor is cheap but usually too slow for "
                        "high-speed beam-break counting."
                    ),
                ),
                option("B", "B) Photodiode", "A photodiode is very fast and suitable for precise optical detection."),
                option("C", "C) Load cell", "A load cell measures force or weight, not light."),
                option("D", "D) Resistance temperature detector", "A resistance temperature detector measures temperature, not light."),
            ],
        ),
        choice_variant(
            2,
            "Choose the best light sensor for the stated property requirements.",
            (
                "A rotating disk has dark and bright marks that pass the sensor very "
                "quickly. Which sensor best supports fast, precise light measurement?"
            ),
            "C",
            "Correct. A photodiode is the best fit for fast and precise light changes.",
            "Focus on response time and precision for optical measurement.",
            [
                option("A", "A) Thermistor", "A thermistor measures temperature, not light."),
                option(
                    "B",
                    "B) Light dependent resistor",
                    "A light dependent resistor is simple and low cost, but too slow for this fast signal.",
                ),
                option("C", "C) Photodiode", "A photodiode has very fast response for changing light signals."),
                option("D", "D) Strain gauge", "A strain gauge measures strain related to force, not light."),
            ],
        ),
    ],
    "hotspot_mech_actuators_selection_profiles": [
        hotspot_variant(
            1,
            "Match each compact requirement profile to the actuator that fits best.",
            ACTUATOR_DATA,
            [
                system_function("profile_conveyor_speed", "Electrical; continuous rotary; broad speed.", "dc_motor", "Correct. A direct-current motor fits continuous rotary speed control.", "Continuous electrical rotary motion points to a direct-current motor."),
                system_function("profile_indexing_steps", "Electrical; repeatable steps; small torque.", "stepper_motor", "Correct. A stepper motor fits repeatable step-by-step positioning.", "Repeatable electrical steps point to a stepper motor."),
                system_function("profile_robot_feedback", "Electrical; feedback precision; changing load.", "servo_motor", "Correct. A servo motor uses feedback for precise controlled motion.", "Feedback precision with changing load points to a servo motor."),
                system_function("profile_latch", "Electrical; short stroke; on/off.", "solenoid", "Correct. A solenoid fits fast on/off short-stroke motion.", "Short on/off electrical motion points to a solenoid."),
                system_function("profile_fast_air_slide", "Compressed air; fast linear; moderate force.", "pneumatic_cylinder", "Correct. A pneumatic cylinder fits fast compressed-air linear motion.", "Fast linear motion using compressed air points to a pneumatic cylinder."),
                system_function("profile_oil_press", "Pressurized oil; very high force; slower motion.", "hydraulic_cylinder", "Correct. A hydraulic cylinder fits very high force using oil pressure.", "Very high force using pressurized oil points to a hydraulic cylinder."),
            ],
        ),
        hotspot_variant(
            2,
            "Match each compact requirement profile to the actuator that fits best.",
            ACTUATOR_DATA,
            [
                system_function("profile_fan_rotary", "Electrical; continuous spin; moderate torque.", "dc_motor", "Correct. A direct-current motor fits continuous rotary spinning.", "Continuous electrical rotation points to a direct-current motor."),
                system_function("profile_dosing_wheel", "Electrical; fixed angle increments.", "stepper_motor", "Correct. A stepper motor fits fixed-angle incremental motion.", "Fixed-angle increments point to a stepper motor."),
                system_function("profile_precise_axis", "Electrical; closed-loop position and speed.", "servo_motor", "Correct. A servo motor fits closed-loop position and speed control.", "Closed-loop position and speed control points to a servo motor."),
                system_function("profile_eject_pin", "Electrical; quick push/retract only.", "solenoid", "Correct. A solenoid fits quick push/retract on/off action.", "Quick on/off push-retract motion points to a solenoid."),
                system_function("profile_package_pusher", "Compressed air; rapid straight strokes.", "pneumatic_cylinder", "Correct. A pneumatic cylinder fits rapid straight strokes with compressed air.", "Rapid straight strokes using compressed air point to a pneumatic cylinder."),
                system_function("profile_mold_lift", "Pressurized oil; heavy load; high force.", "hydraulic_cylinder", "Correct. A hydraulic cylinder fits heavy-load high-force motion.", "Heavy high-force motion using pressurized oil points to a hydraulic cylinder."),
            ],
        ),
    ],
    "hotspot_mech_actuators_application_cases": [
        hotspot_variant(
            1,
            (
                "Match each application to the actuator that best fits its force, "
                "speed, precision, and energy source."
            ),
            ACTUATOR_DATA,
            [
                system_function("case_mixer_shaft", "Mixer shaft: electrical, continuous rotation, variable speed.", "dc_motor", "Correct. A direct-current motor fits continuous variable-speed rotation.", "Continuous rotary motion with electrical power points to a direct-current motor."),
                system_function("case_camera_pan", "Camera pan: electrical, repeatable small angle steps.", "stepper_motor", "Correct. A stepper motor fits repeatable step positioning.", "Repeatable step positioning points to a stepper motor."),
                system_function("case_robot_wrist", "Robot wrist: electrical, feedback precision, changing torque.", "servo_motor", "Correct. A servo motor fits feedback-controlled robot motion.", "Feedback precision with changing torque points to a servo motor."),
                system_function("case_sorting_gate", "Sorting gate pin: electrical, fast on/off short stroke.", "solenoid", "Correct. A solenoid fits fast on/off short-stroke action.", "Fast short-stroke on/off motion points to a solenoid."),
                system_function("case_packaging_slide", "Packaging slide: compressed air, fast linear motion.", "pneumatic_cylinder", "Correct. A pneumatic cylinder fits fast compressed-air linear motion.", "Fast linear motion with compressed air points to a pneumatic cylinder."),
                system_function("case_heavy_clamp", "Heavy clamp: pressurized oil, very high force.", "hydraulic_cylinder", "Correct. A hydraulic cylinder fits very high-force clamping.", "Very high force with pressurized oil points to a hydraulic cylinder."),
            ],
        ),
        hotspot_variant(
            2,
            (
                "Match each application to the actuator that best fits its force, "
                "speed, precision, and energy source."
            ),
            ACTUATOR_DATA,
            [
                system_function("case_cooling_fan", "Cooling fan: electrical, continuous rotary speed.", "dc_motor", "Correct. A direct-current motor fits continuous rotary speed.", "Continuous electrical rotation points to a direct-current motor."),
                system_function("case_label_indexer", "Label indexer: electrical, precise repeated steps.", "stepper_motor", "Correct. A stepper motor fits precise repeated steps.", "Precise repeated steps point to a stepper motor."),
                system_function("case_robot_axis", "Robot axis: electrical, closed-loop position and torque.", "servo_motor", "Correct. A servo motor fits closed-loop position and torque control.", "Closed-loop position and torque control points to a servo motor."),
                system_function("case_door_bolt", "Door bolt: electrical, on/off linear latch.", "solenoid", "Correct. A solenoid fits on/off linear latch motion.", "On/off electrical latch motion points to a solenoid."),
                system_function("case_air_pusher", "Air pusher: compressed air, fast moderate-force stroke.", "pneumatic_cylinder", "Correct. A pneumatic cylinder fits fast moderate-force strokes using air.", "Fast moderate-force strokes using compressed air point to a pneumatic cylinder."),
                system_function("case_press_table", "Press table lift: pressurized oil, massive load.", "hydraulic_cylinder", "Correct. A hydraulic cylinder fits massive-load lifting.", "Massive high-force motion with pressurized oil points to a hydraulic cylinder."),
            ],
        ),
    ],
    "choice_mech_control_feedback": [
        choice_variant(
            1,
            "Choose the best description of closed-loop control.",
            (
                "A room heater measures actual temperature, compares it with the "
                "set-point, and changes heat output. What makes this closed-loop?"
            ),
            "C",
            (
                "Correct. The sensor feedback lets the controller compare actual "
                "output with the set-point and correct error."
            ),
            "Closed-loop control depends on measuring the output and feeding that result back.",
            [
                option("A", "A) It runs for a fixed time only", "A fixed-time action is open-loop because it does not check the result."),
                option("B", "B) It has no sensor", "Closed-loop control needs feedback sensing."),
                option("C", "C) It uses feedback to correct the output", "Feedback is the key feature of closed-loop control."),
                option("D", "D) It ignores disturbances", "Closed-loop control is useful because it can respond to disturbances."),
            ],
        ),
        choice_variant(
            2,
            "Explain why closed-loop control is useful when accuracy and disturbances matter.",
            "Why is closed-loop control preferred when accuracy and disturbances matter?",
            "B",
            "Correct. Feedback lets the controller detect output error and adjust continuously.",
            "The advantage is not just automation; it is correction based on measured output.",
            [
                option("A", "A) It removes the need for a controller", "Closed-loop control still needs a controller."),
                option("B", "B) It measures output and corrects error", "Feedback allows the system to compare actual output with the set-point and correct error."),
                option("C", "C) It always uses less energy", "Closed-loop control may improve performance, but it does not always use less energy."),
                option("D", "D) It cannot oscillate", "Closed-loop systems can oscillate if poorly tuned."),
            ],
        ),
    ],
    "choice_mech_control_pid_oscillation": [
        choice_variant(
            1,
            "Select a corrective action for a motor speed loop that repeatedly overshoots its target.",
            "A motor speed loop repeatedly overshoots the target and hunts up and down. Best fix?",
            "B",
            "Correct. Repeated overshoot and hunting indicate a tuning or stability issue.",
            "Oscillation in a feedback loop is usually a controller tuning and stability problem.",
            [
                option("A", "A) Remove all feedback", "Removing feedback prevents correction and does not solve the controlled performance requirement."),
                option("B", "B) Tune the controller gains to stabilise the loop", "Controller gain tuning can reduce oscillation and improve stability."),
                option("C", "C) Change the target speed only", "Changing the set-point does not fix instability."),
                option("D", "D) Replace the sensor with a printer", "A printer is unrelated to feedback control."),
            ],
        ),
        choice_variant(
            2,
            "Decide what to check when an oven temperature keeps swinging around its target.",
            (
                "A thermostat-controlled oven swings above and below the set-point "
                "and never settles. What should be checked first?"
            ),
            "A",
            "Correct. PID tuning affects overshoot, damping, and settling.",
            "Persistent oscillation points to controller tuning and stability.",
            [
                option("A", "A) Tune the proportional, integral, and derivative gains", "PID gain tuning is the right first fix for oscillation."),
                option("B", "B) Raise the set-point", "A higher set-point changes the target but does not fix oscillation."),
                option("C", "C) Disable the temperature sensor", "Disabling feedback removes closed-loop correction."),
                option("D", "D) Add a light sensor", "A light sensor does not address temperature-loop oscillation."),
            ],
        ),
    ],
    "choice_mech_adc": [
        choice_variant(
            1,
            "Select an interface for reading a pressure sensor voltage with a digital controller.",
            (
                "A pressure sensor outputs 0 to 5 volts, but the controller runs "
                "digital logic. What interface is needed?"
            ),
            "B",
            (
                "Correct. An analog-to-digital converter turns analog voltage into "
                "digital numbers for the controller."
            ),
            "The controller needs a digital representation of the analog sensor signal.",
            [
                option("A", "A) A hydraulic cylinder", "A hydraulic cylinder is an actuator, not a signal interface."),
                option("B", "B) An analog-to-digital converter", "An analog-to-digital converter converts analog voltage into digital values."),
                option("C", "C) A toaster timer", "A toaster timer is an open-loop controller example, not a sensor interface."),
                option("D", "D) A light dependent resistor", "A light dependent resistor is a light sensor, not the converter for this signal."),
            ],
        ),
        choice_variant(
            2,
            "Identify why a microcontroller uses an ADC when reading a thermistor voltage.",
            "A microcontroller must read a thermistor voltage. Why does it use an analog-to-digital converter?",
            "C",
            (
                "Correct. The analog-to-digital converter converts the analog voltage "
                "into a numeric value the microcontroller can process."
            ),
            "Think about analog sensor voltage entering digital logic.",
            [
                option("A", "A) To increase motor torque", "Motor torque is handled by actuators and drivers, not by an analog-to-digital converter."),
                option("B", "B) To create compressed air", "Compressed air is an actuator energy source, not a signal conversion method."),
                option("C", "C) To convert analog voltage into digital data", "That is exactly what an analog-to-digital converter does."),
                option("D", "D) To remove the need for sampling", "Analog-to-digital conversion requires sampling the signal."),
            ],
        ),
    ],
    "choice_mech_signals_sampling_rate": [
        choice_variant(
            1,
            "Choose the minimum sampling rate.",
            "A vibration signal contains useful components up to 200 hertz. Minimum sampling rate?",
            "B",
            (
                "Correct. Nyquist requires at least two times the highest frequency, "
                "so 200 hertz needs at least 400 hertz."
            ),
            "Use Nyquist: sample at least two times the highest frequency.",
            [
                option("A", "A) 100 hertz", "100 hertz is below the highest signal frequency."),
                option("B", "B) 400 hertz", "400 hertz is two times 200 hertz, so it meets the Nyquist minimum."),
                option("C", "C) 200 hertz", "200 hertz equals the highest frequency, but Nyquist requires at least twice that."),
                option("D", "D) 50 hertz", "50 hertz is much too slow for a 200 hertz signal component."),
            ],
        ),
        choice_variant(
            2,
            "Choose the minimum sampling rate.",
            (
                "An optical sensor signal has components up to 1.5 kilohertz. "
                "Minimum sampling rate?"
            ),
            "D",
            (
                "Correct. Two times 1.5 kilohertz is 3 kilohertz, so the minimum "
                "sampling rate is 3000 hertz."
            ),
            "Use Nyquist: at least two times the highest frequency component.",
            [
                option("A", "A) 750 hertz", "750 hertz is below the highest signal frequency and far below Nyquist."),
                option("B", "B) 1500 hertz", "1500 hertz equals the highest frequency, but Nyquist requires at least twice that."),
                option("C", "C) 2000 hertz", "2000 hertz is still below two times 1.5 kilohertz."),
                option("D", "D) 3000 hertz", "3000 hertz is two times 1.5 kilohertz, so it meets the Nyquist minimum."),
            ],
        ),
    ],
    "choice_mech_requirements": [
        choice_variant(
            1,
            "Choose the best measurable requirement pair.",
            "Need: 'pick up glass bottles quickly without breaking them.' Best requirements?",
            "B",
            (
                "Correct. This turns the need into measurable force, time, and "
                "operating-condition requirements."
            ),
            "A good requirement is specific, measurable, and testable.",
            [
                option("A", "A) 'be careful' and 'move fast'", "These are still vague and cannot be verified directly."),
                option(
                    "B",
                    "B) Grip force 8 newtons plus or minus 1 newton and complete the pick within 1.5 seconds for a 0.5 kilogram bottle",
                    "This gives measurable force, response time, and load conditions.",
                ),
                option("C", "C) Use the strongest gripper available", "Choosing a component is not the same as stating the requirement."),
                option("D", "D) Make the robot look smooth", "This is not a measurable engineering requirement."),
            ],
        ),
        choice_variant(
            2,
            "Choose the best measurable requirement pair.",
            "Need: 'place caps accurately on bottles at production speed.' Best requirements?",
            "C",
            "Correct. Position tolerance and cycle time make the need measurable and testable.",
            "Turn vague needs into quantities, tolerances, response times, and conditions.",
            [
                option("A", "A) Place caps nicely", "This is not specific or measurable."),
                option("B", "B) Use a servo motor", "A component choice does not define the required performance."),
                option(
                    "C",
                    "C) Place each cap within plus or minus 0.3 millimetres and finish each cycle within 2.0 seconds at the specified bottle speed",
                    "This gives measurable accuracy, time, and operating context.",
                ),
                option("D", "D) Increase the controller speed", "This is an implementation idea, not a testable requirement."),
            ],
        ),
    ],
    "choice_mech_requirements_operating_conditions": [
        choice_variant(
            1,
            "Identify why a cycle-time requirement specifies load and power supply conditions.",
            (
                "Why should a cycle-time requirement say the load, supply pressure, "
                "or supply voltage used during the test?"
            ),
            "B",
            (
                "Correct. Those conditions affect performance, so the pass/fail "
                "result only means something when conditions are stated."
            ),
            "A requirement is testable only when the conditions are known.",
            [
                option("A", "A) To make the sentence longer", "Length is not the purpose of an engineering requirement."),
                option("B", "B) Because performance changes with operating conditions", "Load, temperature, and supply can change response time and accuracy."),
                option("C", "C) Because conditions never affect motion", "Conditions often affect speed, force, accuracy, and stability."),
                option("D", "D) To avoid measuring the result", "Stating conditions supports measurement; it does not replace it."),
            ],
        ),
        choice_variant(
            2,
            "Explain the purpose of temperature, voltage, and load conditions in a response-time requirement.",
            (
                "A response-time requirement says 'reach target within 0.8 seconds at "
                "25 degrees Celsius, 24 volt supply, and 2 kilogram load.' Why include "
                "those conditions?"
            ),
            "A",
            (
                "Correct. The requirement can be tested consistently only under stated "
                "operating conditions."
            ),
            "Operating conditions make the metric meaningful and repeatable.",
            [
                option("A", "A) They make the pass/fail test repeatable and meaningful", "Stated conditions let different testers judge the same requirement fairly."),
                option("B", "B) They replace the accuracy requirement", "Operating conditions do not replace accuracy; they define the context for testing."),
                option("C", "C) They prove no calibration is needed", "Calibration may still be needed."),
                option("D", "D) They make the controller open-loop", "Operating conditions do not determine whether a controller is open-loop."),
            ],
        ),
    ],
    "choice_mech_testing": [
        choice_variant(
            1,
            "Choose the best verification test and pass rule.",
            (
                "Verify 'move to 100 millimetres within 0.5 seconds with overshoot "
                "below 1 millimetre.' Best test and pass rule?"
            ),
            "B",
            (
                "Correct. A step-response test directly measures rise time, overshoot, "
                "and settling against the requirement."
            ),
            "Verification needs a method, metric, and pass/fail threshold tied to the requirement.",
            [
                option("A", "A) Listen to the motor and decide by feel", "That gives no measured evidence or pass/fail threshold."),
                option(
                    "B",
                    "B) Command a position step, record position versus time, pass if time is 0.5 seconds or less and overshoot is below 1 millimetre",
                    "This directly tests the required response time and overshoot.",
                ),
                option("C", "C) Check only the power supply label", "The supply label does not prove the motion requirement is met."),
                option("D", "D) Run it once without recording data", "Without recorded metrics, the requirement cannot be verified."),
            ],
        ),
        choice_variant(
            2,
            "Choose the best verification test and pass rule.",
            (
                "Verify 'recover to 300 kilopascals plus or minus 5 kilopascals within "
                "2 seconds after a load disturbance.' Best test and pass rule?"
            ),
            "C",
            "Correct. A disturbance test directly measures recovery time and final error.",
            "Match the test method and metric to the exact requirement.",
            [
                option("A", "A) Ask whether the pressure feels stable", "This is not a measured pass/fail test."),
                option("B", "B) Measure only the sensor cable length", "Cable length does not verify pressure recovery."),
                option(
                    "C",
                    "C) Apply a known disturbance, record pressure, pass if it returns to 295 to 305 kilopascals within 2 seconds",
                    "This directly checks recovery time and tolerance.",
                ),
                option("D", "D) Disable the pressure sensor and run the pump", "Disabling the sensor removes the measurement needed for verification."),
            ],
        ),
    ],
    "choice_mech_testing_constant_offset": [
        choice_variant(
            1,
            "Assess placement accuracy and repeatability from a robot's repeated height error.",
            (
                "A robot places every part 0.8 millimetres too high, with almost no "
                "spread between trials. This is:"
            ),
            "B",
            (
                "Correct. A consistent offset means repeatability is good but accuracy "
                "is poor until calibrated."
            ),
            "Separate random spread from systematic offset.",
            [
                option("A", "A) Poor repeatability only", "Poor repeatability would show random spread between trials."),
                option("B", "B) Good repeatability, poor accuracy - calibrate the offset", "The error is systematic, so calibration can correct it."),
                option("C", "C) A sampling-rate calculation", "This is a position accuracy and repeatability issue, not sampling-rate selection."),
                option("D", "D) Proof that the target is wrong", "The evidence shows a consistent placement offset, not necessarily a wrong target."),
            ],
        ),
        choice_variant(
            2,
            "Diagnose a force sensor whose readings are consistently above reference values.",
            "A force sensor reads 2 newtons too high on every known reference weight. This is:",
            "A",
            (
                "Correct. A constant offset is systematic error and can often be "
                "corrected by calibration."
            ),
            "A constant bias is different from random repeatability error.",
            [
                option("A", "A) Good repeatability, poor accuracy - calibrate the offset", "The same +2 newton error every time is systematic and correctable."),
                option("B", "B) Poor repeatability from random noise", "Random noise would produce changing readings, not the same offset every time."),
                option("C", "C) A closed-loop oscillation", "This is a measurement offset, not a control stability problem."),
                option("D", "D) No test evidence", "Known reference weights provide calibration evidence."),
            ],
        ),
    ],
    "assembly_mech_control_loop": [
        assembly_variant(
            1,
            "Build the oven temperature control loop.",
            "oven temperature control loop",
            "Temperature Set-point",
            "Oven Temperature Sensor",
            "Temperature Controller",
            "Heating Element",
            "Oven Temperature",
            "Office Printer",
        ),
        assembly_variant(
            2,
            "Build the tank level control loop.",
            "tank level control loop",
            "Level Set-point",
            "Level Sensor",
            "Level Controller",
            "Inlet Valve",
            "Tank Level",
            "Barcode Printer",
        ),
    ],
}


def get_step_task_id(step):
    for key in ("choiceTask", "hotspotTask", "sequenceTask", "assemblyTask"):
        task = step.get(key)
        if task and task.get("taskId"):
            return task["taskId"]
    return None


def main():
    data = json.loads(TRAINING_JSON.read_text(encoding="utf-8"))
    room = next(room for room in data["rooms"] if room.get("roomId") == "mechatronics")

    steps = {}
    for objective in room.get("learningObjectives", []):
        for step in objective.get("tests", []):
            task_id = get_step_task_id(step)
            if task_id:
                steps[task_id] = step

    missing = [task_id for task_id in VARIANTS if task_id not in steps]
    if missing:
        raise RuntimeError(f"Missing mechatronics task ids: {missing}")

    for task_id, variants in VARIANTS.items():
        steps[task_id]["variants"] = variants

    TRAINING_JSON.write_text(
        json.dumps(data, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    print(
        f"Wrote {sum(len(variants) for variants in VARIANTS.values())} "
        f"variants across {len(VARIANTS)} mechatronics tests."
    )


if __name__ == "__main__":
    main()
