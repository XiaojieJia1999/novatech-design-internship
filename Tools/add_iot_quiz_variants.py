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
        "sequenceTask": {
            "instruction": instruction,
            "cards": cards,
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


CONNECTIVITY_DATA = [
    data_function(
        "wifi_ethernet",
        "Wi-Fi / Ethernet",
        "High data rate on a local site when power and LAN access are available.",
    ),
    data_function(
        "cellular_4g_5g",
        "Cellular 4G / 5G",
        "Wide-area or mobile connection with public coverage and service cost.",
    ),
    data_function(
        "lora_nb_iot",
        "LoRa / NB-IoT",
        "Low-power, long-range option for small, infrequent messages.",
    ),
    data_function(
        "zigbee_bluetooth",
        "Zigbee / Bluetooth",
        "Short-range option for nearby devices, local clusters, or low-power mesh.",
    ),
]


IOT_DEVICE_COMPONENT_DATA = [
    data_function(
        "sensor",
        "Sensor(s)",
        "Input component that observes a physical condition.",
    ),
    data_function(
        "small_processor",
        "Small processor",
        "Local computing component that handles readings and local logic.",
    ),
    data_function(
        "network_module",
        "Network module",
        "Communication component that links the device to a network.",
    ),
]


IOT_TEST_DATA = [
    data_function(
        "reaches_cloud",
        "Data reaches cloud",
        "Checks that telemetry arrives at the cloud service.",
    ),
    data_function(
        "delay",
        "Measure delay",
        "Checks end-to-end delay for data or commands.",
    ),
    data_function(
        "offline_resync",
        "Edge works offline & re-syncs",
        "Checks local operation during outage and upload after recovery.",
    ),
    data_function(
        "encrypted_authenticated",
        "Link is encrypted & authenticated",
        "Checks protected communication and trusted device identity.",
    ),
]


def monitoring_chain_variant(
    variant_index,
    instruction,
    system_name,
    sensor_id,
    sensor_label,
    edge_id,
    edge_label,
    network_id,
    network_label,
    cloud_id,
    cloud_label,
    dashboard_id,
    dashboard_label,
    actuator_id,
    actuator_label,
    distractor_a_id,
    distractor_a_label,
    distractor_b_id,
    distractor_b_label,
):
    return {
        "variantIndex": variant_index,
        "type": "assembly",
        "assemblyTask": {
            "instruction": instruction,
            "missingModuleFeedback": (
                f"The {system_name} needs sensing, edge processing, a network "
                "path, cloud analysis, a dashboard, and a command target."
            ),
            "extraModuleFeedback": (
                f"This module is not required for the {system_name}."
            ),
            "modules": [
                assembly_module(
                    sensor_id,
                    sensor_label,
                    "Reads the physical condition and produces telemetry.",
                    True,
                    "Without a sensor, the IoT chain has no data source.",
                    [("data_out", "Data")],
                    [],
                ),
                assembly_module(
                    edge_id,
                    edge_label,
                    "Filters local data and bridges commands between field and cloud.",
                    True,
                    "The edge layer is needed for local processing and two-way routing.",
                    [
                        ("network_data_out", "Network Data"),
                        ("actuator_command_out", "Actuator Command"),
                    ],
                    [
                        ("sensor_data_in", "Sensor Data"),
                        ("command_in", "Command"),
                    ],
                ),
                assembly_module(
                    network_id,
                    network_label,
                    "Carries telemetry up and commands back down.",
                    True,
                    "Missing the network breaks the path between edge and cloud.",
                    [
                        ("cloud_data_out", "Cloud Data"),
                        ("edge_command_out", "Command"),
                    ],
                    [
                        ("edge_data_in", "Edge Data"),
                        ("cloud_command_in", "Cloud Command"),
                    ],
                ),
                assembly_module(
                    cloud_id,
                    cloud_label,
                    "Ingests, stores, analyses, and routes IoT messages.",
                    True,
                    "The cloud service is required for storage, analytics, and command routing.",
                    [
                        ("dashboard_data_out", "Dashboard Data"),
                        ("command_out", "Command"),
                    ],
                    [
                        ("data_in", "IoT Data"),
                        ("dashboard_command_in", "Dashboard Command"),
                    ],
                ),
                assembly_module(
                    dashboard_id,
                    dashboard_label,
                    "Shows status or alerts and can send an operator command.",
                    True,
                    "The dashboard is needed to show results and initiate commands.",
                    [("command_out", "Command")],
                    [("status_in", "Status")],
                ),
                assembly_module(
                    actuator_id,
                    actuator_label,
                    "Receives the command that changes the physical system.",
                    True,
                    "Two-way IoT control needs an actuator or machine command target.",
                    [],
                    [("command_in", "Command")],
                ),
                assembly_module(
                    distractor_a_id,
                    distractor_a_label,
                    "A distractor that is not part of this IoT chain.",
                    False,
                    "",
                    [],
                    [],
                ),
                assembly_module(
                    distractor_b_id,
                    distractor_b_label,
                    "A distractor that is not part of this IoT chain.",
                    False,
                    "",
                    [],
                    [],
                ),
            ],
            "requiredEdges": [
                edge(
                    sensor_id,
                    "data_out",
                    edge_id,
                    "sensor_data_in",
                    "Sensor telemetry must first reach the edge layer.",
                ),
                edge(
                    edge_id,
                    "network_data_out",
                    network_id,
                    "edge_data_in",
                    "Processed edge data must be sent through the network.",
                ),
                edge(
                    network_id,
                    "cloud_data_out",
                    cloud_id,
                    "data_in",
                    "The network carries data into the cloud service.",
                ),
                edge(
                    cloud_id,
                    "dashboard_data_out",
                    dashboard_id,
                    "status_in",
                    "Cloud results feed the dashboard or alert view.",
                ),
                edge(
                    dashboard_id,
                    "command_out",
                    cloud_id,
                    "dashboard_command_in",
                    "Operator commands return through the cloud side.",
                ),
                edge(
                    cloud_id,
                    "command_out",
                    network_id,
                    "cloud_command_in",
                    "Cloud commands must go back through the network.",
                ),
                edge(
                    network_id,
                    "edge_command_out",
                    edge_id,
                    "command_in",
                    "The network returns commands to the edge layer.",
                ),
                edge(
                    edge_id,
                    "actuator_command_out",
                    actuator_id,
                    "command_in",
                    "The edge layer sends the final command to the physical target.",
                ),
            ],
            "forbiddenEdges": [
                edge(
                    distractor_a_id,
                    "",
                    cloud_id,
                    "data_in",
                    f"{distractor_a_label} is a distractor and should not feed the cloud.",
                ),
                edge(
                    distractor_b_id,
                    "",
                    network_id,
                    "edge_data_in",
                    f"{distractor_b_label} is a distractor and should not join the network path.",
                ),
            ],
        },
    }


VARIANTS = {
    "sequence_iot_overview_flow": [
        sequence_variant(
            1,
            "Order the basic IoT monitoring flow.",
            [
                sequence_card(
                    "cloud_ingests",
                    "Cloud receives and stores the message",
                    2,
                    "The cloud step happens after connectivity carries the data.",
                ),
                sequence_card(
                    "device_senses",
                    "Device sensor senses a physical condition",
                    0,
                    "The overview flow starts by sensing the physical world.",
                ),
                sequence_card(
                    "network_carries",
                    "Connectivity carries the data upward",
                    1,
                    "Connectivity follows sensing and moves data toward the cloud.",
                ),
                sequence_card(
                    "dashboard_acts",
                    "Dashboard, alert, or command creates action",
                    3,
                    "Insight or action comes after cloud data is available.",
                ),
            ],
        ),
        sequence_variant(
            2,
            "Put the IoT overview pattern in order.",
            [
                sequence_card(
                    "insight_action",
                    "Insight or act from the data",
                    3,
                    "Insight and action are the result of the earlier sensing, connection, and cloud steps.",
                ),
                sequence_card(
                    "cloud_step",
                    "Cloud stores or processes the data",
                    2,
                    "The cloud handles data after the connected device sends it.",
                ),
                sequence_card(
                    "sense_step",
                    "Sense the physical condition",
                    0,
                    "Sensing is the first step in the IoT overview pattern.",
                ),
                sequence_card(
                    "connect_step",
                    "Connect and send the data",
                    1,
                    "The connection moves sensed data before the cloud uses it.",
                ),
            ],
        ),
    ],
    "hotspot_iot_device_components": [
        hotspot_variant(
            1,
            "Match each device job to the IoT component that performs it.",
            IOT_DEVICE_COMPONENT_DATA,
            [
                system_function(
                    "detect_physical_change",
                    "Detects temperature, pressure, motion, or vibration and produces a reading.",
                    "sensor",
                    "Correct. Sensors convert physical conditions into readings.",
                    "Choose the component that directly observes the physical world.",
                ),
                system_function(
                    "calculate_local_result",
                    "Calculates a summary, checks a threshold, or formats the reading.",
                    "small_processor",
                    "Correct. The small processor performs local computation on sensor data.",
                    "Choose the component that runs calculations and local logic.",
                ),
                system_function(
                    "exchange_network_messages",
                    "Publishes telemetry and receives settings or control commands.",
                    "network_module",
                    "Correct. The network module exchanges messages with other systems.",
                    "Choose the component that provides network communication.",
                ),
            ],
        ),
        hotspot_variant(
            2,
            "Match each function to the correct part of an IoT device.",
            IOT_DEVICE_COMPONENT_DATA,
            [
                system_function(
                    "create_device_input",
                    "Turns a physical condition into an electrical or digital input.",
                    "sensor",
                    "Correct. A sensor creates the device's measurement input.",
                    "Which component converts a physical condition into a reading?",
                ),
                system_function(
                    "prepare_device_message",
                    "Processes the input, runs local rules, and prepares data for sending.",
                    "small_processor",
                    "Correct. The processor turns readings into usable local results or messages.",
                    "Which component runs instructions and prepares the data?",
                ),
                system_function(
                    "provide_data_link",
                    "Provides the Wi-Fi, cellular, LoRa, Zigbee, Bluetooth, or wired data link.",
                    "network_module",
                    "Correct. The network module provides the device's communication link.",
                    "Which component connects the device to its chosen network?",
                ),
            ],
        ),
    ],
    "hotspot_iot_connectivity_requirements": [
        hotspot_variant(
            1,
            "Match each requirement to the best IoT connectivity option.",
            CONNECTIVITY_DATA,
            [
                system_function(
                    "req_factory_video_logs",
                    "Factory line; frequent diagnostics; power and LAN available.",
                    "wifi_ethernet",
                    "Correct. High data rate plus local infrastructure points to Wi-Fi or Ethernet.",
                    "Focus on high data rate, local range, available power, and site LAN.",
                ),
                system_function(
                    "req_service_vehicle",
                    "Mobile service unit; public coverage across sites; plan OK.",
                    "cellular_4g_5g",
                    "Correct. Wide-area mobility and public coverage point to cellular.",
                    "The strongest clues are movement, public coverage, and acceptable service cost.",
                ),
                system_function(
                    "req_field_meter",
                    "Outdoor meter; tiny daily readings; multi-year battery.",
                    "lora_nb_iot",
                    "Correct. Long range, tiny data, and long battery life point to LoRa or NB-IoT.",
                    "Long range plus very small data and battery life points to LPWAN.",
                ),
                system_function(
                    "req_local_sensor_mesh",
                    "Nearby low-power nodes; short status; gateway available.",
                    "zigbee_bluetooth",
                    "Correct. Nearby low-power nodes and local mesh point to Zigbee or Bluetooth.",
                    "Short range and local low-power clustering are the key clues.",
                ),
            ],
        ),
        hotspot_variant(
            2,
            "Match each IoT deployment need to the most suitable connectivity option.",
            CONNECTIVITY_DATA,
            [
                system_function(
                    "req_lab_streaming",
                    "Lab bench devices; frequent diagnostics; Ethernet and power.",
                    "wifi_ethernet",
                    "Correct. A powered local site with high data needs fits Wi-Fi or Ethernet.",
                    "Local powered devices with frequent data usually fit Wi-Fi or Ethernet.",
                ),
                system_function(
                    "req_remote_asset",
                    "City asset; no site LAN; needs public network.",
                    "cellular_4g_5g",
                    "Correct. City-wide public coverage points to cellular 4G/5G.",
                    "When the device is mobile and outside a fixed LAN, cellular is the best match.",
                ),
                system_function(
                    "req_rural_soil",
                    "Rural sensor; small soil readings; rare battery replacement.",
                    "lora_nb_iot",
                    "Correct. Small data, long range, and long battery life point to LoRa or NB-IoT.",
                    "The small, sparse, long-range telemetry clues point to LoRa or NB-IoT.",
                ),
                system_function(
                    "req_wearable_tool",
                    "Wearable near gateway; short-range status; low power.",
                    "zigbee_bluetooth",
                    "Correct. Short-range low-power communication near a gateway fits Zigbee/Bluetooth.",
                    "Nearby devices and low power are the clues for Zigbee or Bluetooth.",
                ),
            ],
        ),
    ],
    "choice_iot_edge": [
        choice_variant(
            1,
            "Select the IoT task best suited to processing near the device.",
            "Which job should stay at the EDGE?",
            "B",
            "Correct. Safety or critical local reactions should not wait on a cloud round trip.",
            "Edge is the right place when fast local reaction or offline behavior matters.",
            [
                option("A", "A) Archive years of raw history", "Large historical storage usually belongs in the cloud."),
                option("B", "B) Stop a motor locally when a safety limit is crossed", "This needs low latency near the machine."),
                option("C", "C) Generate a company-wide monthly report", "Company-wide reporting needs cloud aggregation."),
                option("D", "D) Train a very large analytics model", "Heavy model training usually belongs in cloud infrastructure."),
            ],
        ),
        choice_variant(
            2,
            "Decide where an IoT task should run when internet access is lost.",
            "A machine must keep reacting locally when the internet is unavailable. Where should this job run?",
            "B",
            "Correct. This job belongs at the edge so local reaction does not depend on a cloud connection.",
            "Choose the location that supports fast local action and offline operation.",
            [
                option("A", "A) Only in a remote cloud data lake", "A cloud-only path cannot guarantee local reaction during an outage."),
                option("B", "B) At the edge near the machine", "Edge processing keeps the reaction local and available offline."),
                option("C", "C) Only in a company-wide dashboard", "A dashboard is for visibility, not dependable local reaction."),
                option("D", "D) In a monthly reporting service", "Monthly reporting cannot provide immediate local control."),
            ],
        ),
    ],
    "choice_iot_cloud": [
        choice_variant(
            1,
            "Select the IoT task best suited to a cloud service.",
            "Which job is best done in the CLOUD?",
            "C",
            "Correct. Cloud computing is best for fleet-wide storage, heavy analytics, and dashboards.",
            "Cloud is strongest when the work needs large storage, aggregated history, heavy processing, or shared dashboards.",
            [
                option("A", "A) Stop a motor locally within milliseconds", "This is an edge task because latency and local safety matter."),
                option("B", "B) Keep basic control running during an internet outage", "Offline local control belongs at the edge."),
                option("C", "C) Store years of data and run analytics across many devices", "This uses cloud strengths: storage, compute, and aggregation."),
                option("D", "D) Read the raw voltage from a sensor pin", "Reading a sensor happens on the device or edge, not in the cloud."),
            ],
        ),
        choice_variant(
            2,
            "Choose where to run analytics and monitoring across multiple IoT sites.",
            "A system needs long-term history, dashboards, alerts, and model training across many sites. Best place?",
            "B",
            "Correct. Those needs fit cloud computing because they depend on shared storage and scalable compute.",
            "Look for storage, dashboards, fleet-wide analysis, and heavy compute.",
            [
                option("A", "A) Only inside the sensor package", "A sensor package is too small for fleet-wide history and analytics."),
                option("B", "B) Cloud services", "Cloud services are the best fit for shared storage, dashboards, alerts, and heavy analytics."),
                option("C", "C) A local emergency stop circuit only", "Emergency stop logic is important, but it does not provide cloud history or dashboards."),
                option("D", "D) Paper inspection sheets", "Paper sheets cannot provide scalable cloud analytics or real-time dashboards."),
            ],
        ),
    ],
    "choice_iot_edge_feature_extraction": [
        choice_variant(
            1,
            "Choose a monitoring design when streaming raw acoustic data from many devices is too costly.",
            "Raw acoustic samples from many devices are too expensive to stream. Best design?",
            "B",
            "Correct. Edge feature extraction keeps useful meaning while cutting bandwidth.",
            "Reduce high-rate raw data near the device before sending it upward.",
            [
                option("A", "A) Send all raw samples anyway", "That ignores the bandwidth and cost problem."),
                option("B", "B) Extract event counts and key features at the edge, then send summaries", "This preserves useful information with far less data."),
                option("C", "C) Stop collecting measurements", "Stopping collection loses the signal entirely."),
                option("D", "D) Write the samples on paper", "Paper logs cannot support high-rate IoT monitoring."),
            ],
        ),
        choice_variant(
            2,
            "Choose a monitoring design when pump current samples overload the network link.",
            "A 1 kHz current signal from many pumps overloads the link. Best design?",
            "B",
            "Correct. The edge can send RMS, trend, and anomaly flags instead of every raw sample.",
            "The goal is to send useful features rather than the whole raw stream.",
            [
                option("A", "A) Buy bandwidth only and keep every raw sample", "More bandwidth does not reduce the data torrent."),
                option("B", "B) Compute RMS/trend/anomaly flags at the edge and send compact features", "Edge feature extraction turns raw samples into smaller useful messages."),
                option("C", "C) Disable monitoring during busy hours", "That creates blind spots rather than solving data volume."),
                option("D", "D) Replace the cloud with a printer", "A printer is not an IoT analytics path."),
            ],
        ),
    ],
    "choice_iot_mqtt": [
        choice_variant(
            1,
            "Identify the messaging model in the described IoT broker setup.",
            "A device publishes telemetry to a broker topic and dashboards subscribe. Which messaging model is this?",
            "A",
            "Correct. MQTT uses the publish/subscribe model through broker topics.",
            "Identify the model formed by publishers, subscribers, topics, and a broker.",
            [
                option("A", "A) Publish/subscribe", "Publishers send to topics and subscribers receive matching topics."),
                option("B", "B) Request/response", "Request/response uses direct requests for resources rather than broker topics."),
                option("C", "C) Manual file transfer", "Manual file transfer is not MQTT's messaging model."),
                option("D", "D) No messaging model", "MQTT has a defined publish/subscribe model."),
            ],
        ),
        choice_variant(
            2,
            "Identify the messaging model that connects IoT senders and receivers through broker topics.",
            "Which model lets publishers and subscribers exchange messages through broker topics without calling each other directly?",
            "C",
            "Correct. Publish/subscribe decouples senders and receivers through topics and a broker.",
            "MQTT is defined by publishers, subscribers, brokered topics, and decoupled delivery.",
            [
                option("A", "A) Point-to-point wiring", "Point-to-point wiring does not describe brokered topic messaging."),
                option("B", "B) Request/response", "Request/response directly asks a service for a resource or result."),
                option("C", "C) Publish/subscribe", "Publish/subscribe uses broker topics to decouple publishers and subscribers."),
                option("D", "D) Manual polling on paper", "Manual polling is not an MQTT communication model."),
            ],
        ),
    ],
    "choice_iot_rest_coap": [
        choice_variant(
            1,
            "Identify the communication pattern in the HTTP/REST device-resource example.",
            "An HTTP/REST client requests a device resource and receives a result. Which communication pattern is this?",
            "B",
            "Correct. HTTP/REST normally uses a request/response pattern between a client and a resource or service.",
            "Focus on the exchange pattern, not the deployment scenario.",
            [
                option("A", "A) Publish/subscribe through broker topics", "Brokered publish/subscribe describes MQTT rather than HTTP/REST."),
                option("B", "B) Request/response between client and resource", "The client requests a resource and the service returns a response."),
                option("C", "C) No message exchange", "A request and a response are both network messages."),
                option("D", "D) Manual paper logging", "Paper logging is not a network communication pattern."),
            ],
        ),
        choice_variant(
            2,
            "Identify the communication pattern in the CoAP resource-access example.",
            "A constrained device uses CoAP to ask for a resource and receive a reply. Which communication pattern does it use?",
            "C",
            "Correct. CoAP uses a lightweight request/response pattern.",
            "CoAP is lighter than HTTP, but the communication pattern is still request/response.",
            [
                option("A", "A) Publish/subscribe through a broker", "Brokered publish/subscribe describes MQTT rather than CoAP."),
                option("B", "B) No messages between endpoints", "CoAP still exchanges request and response messages."),
                option("C", "C) Request/response between client and resource", "CoAP provides a compact request/response exchange."),
                option("D", "D) Manual file copying", "Manual file copying is not CoAP's communication pattern."),
            ],
        ),
    ],
    "choice_iot_tls_auth": [
        choice_variant(
            1,
            "Select protection for telemetry and device identity on a public network.",
            "Telemetry crosses a public network. Which design protects it in transit and verifies the sending device?",
            "B",
            "Correct. TLS protects the data in transit, while unique credentials or certificates authenticate the device.",
            "The design needs both encrypted transport and proof of device identity.",
            [
                option("A", "A) Plaintext messages with a shared device name", "Plaintext exposes data, and a name alone does not prove identity."),
                option("B", "B) TLS encryption plus unique device credentials or a certificate", "TLS protects transport and unique credentials authenticate the sender."),
                option("C", "C) A larger sensor enclosure", "Enclosure size does not protect network data or authenticate a device."),
                option("D", "D) No protection if the payload is JSON", "JSON is a data format, not encryption or authentication."),
            ],
        ),
        choice_variant(
            2,
            "Choose how to secure transmitted IoT messages and verify the sending device.",
            "Which pair protects an IoT message in transit and prevents an unknown device from being trusted?",
            "C",
            "Correct. TLS encrypts the connection and device authentication proves the sender's identity.",
            "Both transport protection and device identity are required.",
            [
                option("A", "A) JSON plus a dashboard title", "JSON and titles do not encrypt transport or prove device identity."),
                option("B", "B) A louder alarm plus a larger battery", "Alarm volume and battery size are unrelated to network security."),
                option("C", "C) TLS encryption plus device authentication", "This pair protects the connection and verifies the device."),
                option("D", "D) Plaintext plus one shared public password", "Plaintext is exposed and shared credentials do not uniquely identify devices."),
            ],
        ),
    ],
    "choice_iot_dashboard": [
        choice_variant(
            1,
            "Identify how a cloud dashboard supports IoT monitoring.",
            "Cloud dashboards mainly help people:",
            "B",
            "Correct. Dashboards turn cloud data into status, trends, and alerts people can act on.",
            "The cloud side stores and processes data, then presents useful information.",
            [
                option("A", "A) Replace every sensor", "Dashboards use sensor data; they do not replace sensors."),
                option("B", "B) Monitor status, trends, and alerts", "Dashboards show current and historical information for decisions."),
                option("C", "C) Remove all network protocols", "Dashboards still depend on data arriving through protocols."),
                option("D", "D) Prevent devices from sending data", "A dashboard needs device data to be useful."),
            ],
        ),
        choice_variant(
            2,
            "Select the information an operations team needs from an IoT dashboard.",
            "An operations team opens a cloud dashboard. What should it provide?",
            "C",
            "Correct. A dashboard presents current status, trends, and alerts so people can act.",
            "A dashboard turns cloud data into information people can monitor and use.",
            [
                option("A", "A) Replace the physical sensors", "The dashboard displays sensor data; it does not replace sensors."),
                option("B", "B) Hide all incoming telemetry", "A useful dashboard makes relevant telemetry visible."),
                option("C", "C) Show current status, trends, and alerts", "These views help people monitor the system and make decisions."),
                option("D", "D) Remove the cloud ingestion service", "The dashboard depends on data arriving through cloud services."),
            ],
        ),
    ],
    "sequence_iot_cloud_event_flow": [
        sequence_variant(
            1,
            "Order the cloud event flow from telemetry to command return.",
            [
                sequence_card(
                    "cloud_rules_evaluate",
                    "Rules or analytics evaluate the stored data",
                    3,
                    "Cloud processing follows ingestion and storage.",
                ),
                sequence_card(
                    "cloud_gateway_accepts",
                    "Cloud IoT gateway accepts the telemetry",
                    1,
                    "The cloud gateway ingests data immediately after the device sends it.",
                ),
                sequence_card(
                    "cloud_setting_returns",
                    "A command or setting returns to the device",
                    5,
                    "The return path follows the dashboard, alert, or action decision.",
                ),
                sequence_card(
                    "device_publishes_reading",
                    "Device publishes a telemetry reading",
                    0,
                    "The cloud event starts when the device sends a reading.",
                ),
                sequence_card(
                    "cloud_database_records",
                    "Database or data lake records the message",
                    2,
                    "Storage happens after ingestion and before analysis in this cloud flow.",
                ),
                sequence_card(
                    "cloud_result_presented",
                    "Dashboard or alert presents the result",
                    4,
                    "People or services see the result after cloud processing.",
                ),
            ],
        ),
        sequence_variant(
            2,
            "Put the cloud monitoring events in order.",
            [
                sequence_card(
                    "monitoring_view_updates",
                    "Dashboard or alert presents the new status",
                    4,
                    "The monitoring view updates after cloud analysis produces a result.",
                ),
                sequence_card(
                    "device_status_sent",
                    "Device sends a status message",
                    0,
                    "The sequence begins with the connected device sending data.",
                ),
                sequence_card(
                    "hub_receives_status",
                    "IoT hub receives the message",
                    1,
                    "The IoT hub is the first cloud service to receive the incoming message.",
                ),
                sequence_card(
                    "control_message_returns",
                    "Control message travels back to the device",
                    5,
                    "The control message returns after the cloud result is available.",
                ),
                sequence_card(
                    "analytics_checks_history",
                    "Rules, analytics, or ML process the stored values",
                    3,
                    "Processing uses data after it has entered cloud storage.",
                ),
                sequence_card(
                    "history_is_saved",
                    "Database or data lake saves the message",
                    2,
                    "The message is stored after ingestion and before processing in this sequence.",
                ),
            ],
        ),
    ],
    "sequence_iot_process_sequencing": [
        sequence_variant(
            1,
            "Order the IoT data-up and command-back pipeline.",
            [
                sequence_card(
                    "edge_filters",
                    "Edge filters or extracts features",
                    1,
                    "The edge works after the sensor has produced data.",
                ),
                sequence_card(
                    "sensor_measures",
                    "Sensor measures a physical condition",
                    0,
                    "The pipeline starts with sensing the physical condition.",
                ),
                sequence_card(
                    "cloud_history",
                    "Cloud stores and analyses history",
                    3,
                    "Cloud storage and analytics happen after the message is sent up.",
                ),
                sequence_card(
                    "alert_view",
                    "Dashboard or alert shows the result",
                    4,
                    "The dashboard or alert follows cloud processing.",
                ),
                sequence_card(
                    "network_mqtt",
                    "Network sends the message by protocol",
                    2,
                    "The processed data must travel through a network protocol before cloud analysis.",
                ),
                sequence_card(
                    "actuator_command",
                    "Command reaches actuator",
                    5,
                    "The command returns after cloud/dashboard action.",
                ),
            ],
        ),
        sequence_variant(
            2,
            "Put the two-way IoT control flow in order.",
            [
                sequence_card(
                    "actuator_receives",
                    "Actuator receives command",
                    5,
                    "Command back to the actuator is the final step in this flow.",
                ),
                sequence_card(
                    "dashboard_reviews",
                    "Dashboard or user reviews alert",
                    4,
                    "The dashboard appears after cloud analytics runs.",
                ),
                sequence_card(
                    "device_packages",
                    "Device or edge packages reading",
                    1,
                    "The device packages data after the sensor captures it.",
                ),
                sequence_card(
                    "cloud_analytics_runs",
                    "Cloud analytics runs",
                    3,
                    "Cloud analytics happens after the message arrives through a protocol.",
                ),
                sequence_card(
                    "sensor_captures",
                    "Sensor captures value",
                    0,
                    "Sensing is the first step.",
                ),
                sequence_card(
                    "protocol_carries",
                    "Protocol carries message to cloud",
                    2,
                    "The protocol carries packaged data before cloud analytics.",
                ),
            ],
        ),
    ],
    "choice_iot_requirements": [
        choice_variant(
            1,
            "Choose the measurable IoT requirement.",
            "Which statement is testable?",
            "C",
            "Correct. It gives interval, latency, and security requirements that can be checked.",
            "A requirement should use measurable timing, reliability, security, power, or offline targets.",
            [
                option("A", "A) Make the system modern", "Modern is too vague to test."),
                option("B", "B) Send useful data whenever possible", "Whenever possible is not a clear pass/fail target."),
                option("C", "C) Send status every 30 s; dashboard latency <= 3 s; encrypted link", "These are measurable and verifiable."),
                option("D", "D) Use a nice-looking dashboard", "This is not a measurable IoT performance requirement."),
            ],
        ),
        choice_variant(
            2,
            "Identify what makes an IoT requirement specific enough to test.",
            "A vague IoT need becomes useful when it states:",
            "B",
            "Correct. Numbers, limits, and conditions turn needs into requirements.",
            "Useful requirements are measurable and testable.",
            [
                option("A", "A) Only the brand of the device", "A brand name does not define the required performance."),
                option("B", "B) Numbers, limits, and operating conditions", "These make the requirement testable."),
                option("C", "C) A slogan for the dashboard", "A slogan does not specify engineering performance."),
                option("D", "D) No timing or reliability target", "IoT requirements often need timing and reliability targets."),
            ],
        ),
    ],
    "choice_iot_requirements_latency": [
        choice_variant(
            1,
            "Interpret a two-second latency limit in an IoT requirement.",
            "A 2 s latency requirement means:",
            "C",
            "Correct. Latency is the end-to-end delay from source to arrival or use.",
            "Latency is about delay, not weight, color, or price.",
            [
                option("A", "A) The device weighs 2 kg", "Weight is not latency."),
                option("B", "B) The battery lasts 2 months", "Battery life is a power requirement, not latency."),
                option("C", "C) The end-to-end delay must be no more than 2 s", "This is the meaning of a latency target."),
                option("D", "D) The dashboard has 2 colors", "Color is unrelated to latency."),
            ],
        ),
        choice_variant(
            2,
            "Identify the interval used to measure end-to-end IoT latency.",
            "Which interval is the IoT system's end-to-end latency?",
            "B",
            "Correct. Latency is the delay from data creation at the source to arrival or use at the destination.",
            "Choose the interval that describes end-to-end delay.",
            [
                option("A", "A) From buying the device to installing it", "Installation time is not message latency."),
                option("B", "B) From data creation to arrival or use at the destination", "This is the end-to-end delay called latency."),
                option("C", "C) From charging the battery to replacing it", "Battery lifetime is a power measure, not latency."),
                option("D", "D) From choosing a color to printing a label", "Label preparation is unrelated to IoT latency."),
            ],
        ),
    ],
    "hotspot_iot": [
        hotspot_variant(
            1,
            "Match each IoT test observation to the requirement it verifies.",
            IOT_TEST_DATA,
            [
                system_function(
                    "hub_message_seen",
                    "Message appears in the IoT hub after the device publishes.",
                    "reaches_cloud",
                    "Correct. This verifies that device data reaches the cloud.",
                    "This observation is about whether telemetry arrives at the cloud.",
                ),
                system_function(
                    "timestamp_delta",
                    "Compare source time with cloud or actuator arrival time.",
                    "delay",
                    "Correct. Timestamp differences verify latency.",
                    "This observation measures end-to-end delay.",
                ),
                system_function(
                    "network_unplugged",
                    "Network is pulled; local control continues; backlog uploads after reconnect.",
                    "offline_resync",
                    "Correct. This verifies offline behavior and re-sync.",
                    "This observation checks outage behavior and recovery.",
                ),
                system_function(
                    "cert_verified",
                    "TLS certificate is accepted and the device identity is verified.",
                    "encrypted_authenticated",
                    "Correct. This verifies encryption and authentication.",
                    "This observation checks protected communication and trusted identity.",
                ),
            ],
        ),
        hotspot_variant(
            2,
            "Match each evidence item to the IoT test purpose.",
            IOT_TEST_DATA,
            [
                system_function(
                    "dashboard_telemetry_seen",
                    "Dashboard receives current telemetry from the device path.",
                    "reaches_cloud",
                    "Correct. This proves the data path reaches the cloud/dashboard side.",
                    "This evidence is about data arrival, so it matches connectivity.",
                ),
                system_function(
                    "percentile_command_delay",
                    "Calculate the 95th or 99th percentile command delay.",
                    "delay",
                    "Correct. Delay percentiles verify a latency target over many trials.",
                    "This evidence measures command timing.",
                ),
                system_function(
                    "buffer_replay",
                    "Buffered readings replay after reconnection without losing order.",
                    "offline_resync",
                    "Correct. Buffer replay verifies offline recovery and re-sync.",
                    "This evidence is about behavior during and after a network drop.",
                ),
                system_function(
                    "trusted_publishers_only",
                    "Only trusted devices can publish messages to the cloud topic.",
                    "encrypted_authenticated",
                    "Correct. Trusted publishing verifies authentication and protected access.",
                    "This evidence is about device trust and secure communication.",
                ),
            ],
        ),
    ],
    "choice_iot_testing_latency_verification": [
        choice_variant(
            1,
            "Select a test for verifying that device data reaches a dashboard within five seconds.",
            "To prove dashboard data arrives within 5 s:",
            "B",
            "Correct. Timestamped trials give measured evidence for the latency target.",
            "Latency verification needs measured source and destination times over many messages.",
            [
                option("A", "A) Look at the dashboard once and guess", "Guessing is not evidence."),
                option("B", "B) Timestamp at device and dashboard over many messages; check the pass threshold", "This directly measures end-to-end delay."),
                option("C", "C) Change the device color", "Color does not verify latency."),
                option("D", "D) Assume the internet is fast enough", "Assumption does not prove the system meets the requirement."),
            ],
        ),
        choice_variant(
            2,
            "Select evidence that verifies compliance with an IoT command-latency requirement.",
            "Best evidence for a command latency specification is:",
            "B",
            "Correct. Repeated timestamped trials show whether the requirement is met.",
            "Use objective timing data and a pass/fail threshold.",
            [
                option("A", "A) A statement that it feels quick", "Feeling quick is subjective and not enough evidence."),
                option("B", "B) Many trials with synchronized timestamps and a pass/fail threshold", "This measures the command delay against the requirement."),
                option("C", "C) A bigger sensor enclosure", "Enclosure size does not prove command timing."),
                option("D", "D) A screenshot of the logo", "A logo does not verify latency."),
            ],
        ),
    ],
    "assembly_iot": [
        monitoring_chain_variant(
            1,
            "Build the IoT condition-monitoring chain.",
            "condition-monitoring IoT chain",
            "vibration_sensor",
            "Vibration Sensor",
            "edge_analyzer",
            "Edge Analyzer",
            "mqtt_network",
            "MQTT Network",
            "cloud_iot_hub",
            "Cloud IoT Hub",
            "maintenance_dashboard",
            "Maintenance Dashboard",
            "actuator_controller",
            "Actuator Controller",
            "clipboard",
            "Clipboard",
            "coffee_machine",
            "Coffee Machine",
        ),
        monitoring_chain_variant(
            2,
            "Build the IoT energy-monitoring chain.",
            "energy-monitoring IoT chain",
            "power_meter",
            "Power Meter",
            "edge_gateway",
            "Edge Gateway",
            "cellular_link",
            "Cellular Link",
            "cloud_analytics",
            "Cloud Analytics",
            "operations_dashboard",
            "Operations Dashboard",
            "load_controller",
            "Load Controller",
            "barcode_scanner",
            "Barcode Scanner",
            "office_printer",
            "Office Printer",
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
    room = next(room for room in data["rooms"] if room.get("roomId") == "iot")

    steps = {}
    for objective in room.get("learningObjectives", []):
        for step in objective.get("tests", []):
            task_id = get_step_task_id(step)
            if task_id:
                steps[task_id] = step

    missing = [task_id for task_id in VARIANTS if task_id not in steps]
    if missing:
        raise RuntimeError(f"Missing IoT task ids: {missing}")

    for task_id, variants in VARIANTS.items():
        steps[task_id]["variants"] = variants

    TRAINING_JSON.write_text(
        json.dumps(data, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    print(
        f"Wrote {sum(len(variants) for variants in VARIANTS.values())} "
        f"variants across {len(VARIANTS)} IoT tests."
    )


if __name__ == "__main__":
    main()
