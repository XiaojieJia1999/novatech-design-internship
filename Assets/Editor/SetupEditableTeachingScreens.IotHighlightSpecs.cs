#if UNITY_EDITOR
using System;
using UnityEngine;

public static partial class SetupEditableTeachingScreens
{
    private static IotHighlightPageSpec[] BuildIotHighlightPageSpecs()
    {
        return new[]
        {
            IotP(
                "iot_overview",
                new[]
                {
                    IotRM(
                        "region_4",
                        "Region whole process",
                        "HighlightRegion_4",
                        new Vector2(0.35f, 0.4f),
                        new Vector2(0.65f, 0.6f),
                        new Vector2(0.000061035156f, 36.1481f),
                        new Vector2(811.56f, 231.7036f)),
                    IotRM(
                        "region_5",
                        "Region insight",
                        "HighlightRegion_5",
                        new Vector2(0.35f, 0.4f),
                        new Vector2(0.65f, 0.6f),
                        new Vector2(322.51f, 131.26f),
                        new Vector2(193.0201f, 0f)),
                    IotR("operations_value", "Remote monitoring and control", "OperationsvalueCard"),
                    IotR("history", "Cloud history", "HistoryCard"),
                    IotR("data_up", "Sensor data path", "SensingdeviceCard", "ConnectivityCard", "CloudCard", "DashboardinsightCard", "DataLine_1", "DataLine_2", "DataLine_3"),
                    IotR("command_back", "Command return path", "CommandbackCard", "ActionCard", "CommandLine_1", "CommandLine_2")
                },
                new[]
                {
                    IotB("af2a4fb5fbbe", "region_4"),
                    IotB("f983a3be98fa", "region_5", "operations_value"),
                    IotB("e9b55476ea52", "history"),
                    IotB("8afc91871ffb", "data_up"),
                    IotB("4474de379e6b", "command_back")
                }),

            IotP(
                "iot_connectivity",
                new[]
                {
                    IotR("sensor", "Sensor", "Sensor(s)Card"),
                    IotR("processor", "Small processor", "SmallprocessorCard"),
                    IotR("network_module", "Network module", "NetworkmoduleCard")
                },
                new[]
                {
                    IotB("5673d0d61f11", "sensor"),
                    IotB("de32976aec66", "processor"),
                    IotB("afedb6f2a3a9", "network_module")
                }),

            IotP(
                "iot_connectivity_options",
                new[]
                {
                    IotR("wifi_ethernet", "Wi-Fi and Ethernet", "Wi-Fi /EthernetCard"),
                    IotR("cellular", "Cellular 4G and 5G", "Cellular4G / 5GCard"),
                    IotR("lora_nbiot", "LoRa and NB-IoT", "LoRa /NB-IoTCard"),
                    IotR("zigbee_bluetooth", "Zigbee and Bluetooth", "Zigbee /BluetoothCard")
                },
                new[]
                {
                    IotB("263cc573fda3", "wifi_ethernet"),
                    IotB("9299e8bdeca4", "cellular", "lora_nbiot"),
                    IotB("193aec7a9b3d", "zigbee_bluetooth")
                }),

            IotP(
                "iot_connectivity_selection",
                new[]
                {
                    IotR("wifi_ethernet_row", "Wi-Fi and Ethernet planning row", "prefix:Row_0_Cell_"),
                    IotR("cellular_row", "Cellular planning row", "prefix:Row_1_Cell_"),
                    IotR("lora_nbiot_row", "LoRa and NB-IoT planning row", "prefix:Row_2_Cell_"),
                    IotR("zigbee_bluetooth_row", "Zigbee and Bluetooth planning row", "prefix:Row_3_Cell_"),
                    IotR("planning_caveat", "Planning values caveat", "SelectionRule"),
                    IotR("selection_criteria", "Range, rate, power, and cost", "SelectionCriteria")
                },
                new[]
                {
                    IotB("7c0dd3f7af1e", "wifi_ethernet_row"),
                    IotB("043ecf6c9c31", "cellular_row"),
                    IotB("984e45443e6c", "lora_nbiot_row"),
                    IotB("46026c2652c8", "zigbee_bluetooth_row"),
                    IotB("2499a557ad25", "planning_caveat"),
                    IotB("6c607072bb22", "selection_criteria")
                }),

            IotP(
                "iot_edge_intro",
                new[]
                {
                    IotR("edge_loop", "Local edge loop", "ReadingCard", "DecisionCard", "ActionCard", "EdgeFlowLine_1", "EdgeFlowLine_2"),
                    IotR("local_compute", "Local computation", "LocalcomputeCard"),
                    IotR("fast_local_value", "Fast and offline value", "Fast localvalueCard")
                },
                new[]
                {
                    IotB("9fcb05044507", "edge_loop"),
                    IotB("5b2aa742bd4f", "local_compute", "fast_local_value")
                }),

            IotP(
                "iot_cloud_intro",
                new[]
                {
                    IotR("shared_compute", "Shared cloud compute", "SharedcomputeCard"),
                    IotR("scale_value", "Cloud scale and history", "ScalevalueCard"),
                    IotR("cloud_jobs", "Best cloud jobs", "Best jobsCard"),
                    IotR("command_return", "Cloud result and command return", "CloudCard", "InsightCard")
                },
                new[]
                {
                    IotB("2a377ce2f322", "shared_compute"),
                    IotB("8aee02df8627", "scale_value"),
                    IotB("1eed45cde2a1", "cloud_jobs"),
                    IotB("62cecaad0ea6", "command_return")
                }),

            IotP(
                "iot_edge_cloud",
                new[]
                {
                    IotR("edge_row", "Edge computing row", "prefix:Row_0_Cell_"),
                    IotR("cloud_row", "Cloud computing row", "prefix:Row_1_Cell_")
                },
                new[]
                {
                    IotB("47e5f101a77a", "edge_row"),
                    IotB("759d26e453ef", "cloud_row")
                }),

            IotP(
                "iot_protocols_mqtt",
                new[]
                {
                    IotR("publishers", "MQTT publishers", "PublisherLabel"),
                    IotR("broker", "MQTT broker", "BrokerLabel"),
                    IotR("subscribers", "MQTT subscribers", "SubscriberLabel"),
                    IotR("qos", "MQTT quality of service", "QoS levelsCard")
                },
                new[]
                {
                    IotB("e3604a3b70ac", "publishers", "broker", "subscribers"),
                    IotB("8c3ea3e58856", "qos")
                }),

            IotP(
                "iot_protocols_rest_coap",
                new[]
                {
                    IotR("request_response", "Request and response", "RequestLabel", "ResponseLabel"),
                    IotR("http_rest", "HTTP and REST", "HTTP /RESTCard"),
                    IotR("coap", "CoAP", "CoAPCard")
                },
                new[]
                {
                    IotB("f0ec79598e1d", "request_response"),
                    IotB("b38de6a29d83", "http_rest", "coap")
                }),

            IotP(
                "iot_protocols_mqtt_rest_comparison",
                new[]
                {
                    IotR("mqtt_pattern", "MQTT message pattern", "Row_0_Cell_1"),
                    IotR("mqtt_relationship", "MQTT relationship", "Row_2_Cell_1"),
                    IotR("mqtt_best_fit", "MQTT best fit", "Row_3_Cell_1"),
                    IotR("mqtt_choose", "When to choose MQTT", "Row_6_Cell_1"),
                    IotR("rest_pattern", "HTTP and REST message pattern", "Row_0_Cell_2"),
                    IotR("rest_relationship", "HTTP and REST relationship", "Row_2_Cell_2"),
                    IotR("rest_best_fit", "HTTP and REST best fit", "Row_3_Cell_2"),
                    IotR("rest_choose", "When to choose HTTP and REST", "Row_6_Cell_2")
                },
                new[]
                {
                    IotB("9ca102b7297c", "mqtt_pattern", "mqtt_relationship", "mqtt_best_fit", "mqtt_choose"),
                    IotB("a28be4ebd1bd", "rest_pattern", "rest_relationship", "rest_best_fit", "rest_choose")
                }),

            IotP(
                "iot_protocols_data_security",
                new[]
                {
                    IotR("payload_json", "Readable JSON payload", "PayloadLabel", "JSONCard"),
                    IotR("tls", "TLS encryption", "TlsLabel", "TLSCard"),
                    IotR("identity", "Device identity", "IdentityLabel", "AuthCard"),
                    IotR("updates", "Firmware updates", "UpdateLabel", "UpdatesCard")
                },
                new[]
                {
                    IotB("fb531027b6b7", "payload_json"),
                    IotB("d2344a0e6446", "tls"),
                    IotB("76554553c6f4", "identity"),
                    IotB("39d857686fbb", "updates")
                }),

            IotP(
                "iot_cloud_pipeline",
                new[]
                {
                    IotR("ingest", "Cloud ingestion", "IngestLabel"),
                    IotR("store", "Cloud storage", "StoreLabel"),
                    IotR("process", "Cloud processing", "ProcessLabel"),
                    IotR("dashboard_alert", "Dashboard and alert", "DashboardAlertLabel"),
                    IotR("command_back", "Command back", "CommandBackLabel")
                },
                new[]
                {
                    IotB("52c5b4bc1849", "ingest"),
                    IotB("bd1ed350509d", "store"),
                    IotB("75faca684fcc", "process"),
                    IotB("6409e38e9d60", "dashboard_alert"),
                    IotB("e17956556e97", "command_back")
                }),

            IotP(
                "iot_cloud_ingest_store",
                new[]
                {
                    IotR("iot_hub", "IoT ingestion hub", "IngestHubLabel"),
                    IotR("database", "Operational database", "DatabaseLabel"),
                    IotR("data_lake", "Long-term data lake", "DataLakeLabel")
                },
                new[]
                {
                    IotB("70053aee42e7", "iot_hub"),
                    IotB("70c672a651de", "database"),
                    IotB("695647b6e792", "data_lake")
                }),

            IotP(
                "iot_cloud_process_action",
                new[]
                {
                    IotR("rules", "Rules", "RulesLabel"),
                    IotR("analytics_ml", "Analytics and machine learning", "AnalyticsLabel", "MlLabel"),
                    IotR("dashboard_alert", "Dashboard and alert", "DashAlertLabel"),
                    IotR("command", "Returned command", "CommandLabel")
                },
                new[]
                {
                    IotB("492dd1c2a11c", "rules"),
                    IotB("d9932d8bc3b2", "analytics_ml"),
                    IotB("4701294e2428", "dashboard_alert"),
                    IotB("8b30693057b8", "command")
                }),

            IotP(
                "iot_architecture_flow",
                new[]
                {
                    IotR("device_edge", "Sensor, device, and edge", "SensorLabel", "DeviceLabel", "EdgeLabel"),
                    IotR("network_protocol", "Network and protocol", "NetworkLabel"),
                    IotR("cloud_path", "Cloud ingestion, storage, and analytics", "CloudIngestLabel", "StorageAnalyticsLabel"),
                    IotR("command_back", "Command back to actuator", "CommandBackLabel")
                },
                new[]
                {
                    IotB("37725c928cf7", "device_edge"),
                    IotB("afa965c1c6db", "network_protocol"),
                    IotB("fb02547f852d", "cloud_path"),
                    IotB("ef539b2852f3", "command_back")
                }),

            IotP(
                "iot_architecture_summary",
                new[]
                {
                    IotR("raw_upload", "Raw upload", "Raw uploadCard"),
                    IotR("edge_summary", "Edge summary", "Edge summaryCard"),
                    IotR("cloud_action", "Cloud action", "Cloud actionCard")
                },
                new[]
                {
                    IotB("516ddbb20be8", "raw_upload"),
                    IotB("3bd98ffb13e6", "edge_summary"),
                    IotB("eec6daef41c5", "cloud_action")
                }),

            IotP(
                "iot_requirements_overview",
                new[]
                {
                    IotR("need", "Client need", "NeedDescription"),
                    IotR("device_behavior", "Device behavior", "DeviceDescription"),
                    IotR("targets", "Measurable targets", "TargetDescription"),
                    IotR("design", "Design choices", "DesignDescription")
                },
                new[]
                {
                    IotB("c469bba952dc", "need"),
                    IotB("0b1a4e6892dc", "device_behavior"),
                    IotB("d3b476f04345", "targets"),
                    IotB("8f9c506044fa", "design")
                }),

            IotP(
                "iot_requirements_checklist",
                new[]
                {
                    IotR("reporting_interval", "Reporting interval", "prefix:Row_0_Cell_"),
                    IotR("data_rate", "Data rate", "prefix:Row_1_Cell_"),
                    IotR("latency", "Latency", "prefix:Row_2_Cell_"),
                    IotR("reliability", "Reliability and uptime", "prefix:Row_3_Cell_"),
                    IotR("security", "Security", "prefix:Row_4_Cell_"),
                    IotR("power", "Power and battery", "prefix:Row_5_Cell_"),
                    IotR("offline", "Offline behavior", "prefix:Row_6_Cell_")
                },
                new[]
                {
                    IotB("59a0bfdfca7b", "reporting_interval"),
                    IotB("61cec11d19e2", "data_rate"),
                    IotB("5ca1a2ede8f8", "latency"),
                    IotB("02342ef9e87a", "reliability"),
                    IotB("e18faaf9a226", "security"),
                    IotB("646cf59c5ae6", "power"),
                    IotB("c97ff7316139", "offline")
                }),

            IotP(
                "iot_requirements_specification",
                new[]
                {
                    IotR("reporting_requirement", "Reporting requirement", "prefix:Row_0_Cell_"),
                    IotR("command_requirement", "Command latency requirement", "prefix:Row_1_Cell_"),
                    IotR("uptime_requirement", "Uptime requirement", "prefix:Row_2_Cell_"),
                    IotR("security_requirement", "Security requirement", "prefix:Row_3_Cell_"),
                    IotR("battery_requirement", "Battery requirement", "prefix:Row_4_Cell_"),
                    IotR("offline_requirement", "Offline requirement", "prefix:Row_5_Cell_")
                },
                new[]
                {
                    IotB("fa10ca01142a", "reporting_requirement"),
                    IotB("0b28741096c2", "command_requirement"),
                    IotB("89cfcb8795cc", "uptime_requirement"),
                    IotB("d97a431110f3", "security_requirement"),
                    IotB("6e2a87e2923f", "battery_requirement"),
                    IotB("322fb938010b", "offline_requirement")
                }),

            IotP(
                "iot_testing_overview",
                new[]
                {
                    IotR("connectivity", "Connectivity test", "ConnectivityDescription"),
                    IotR("latency", "Latency test", "LatencyDescription"),
                    IotR("integrity", "Data integrity test", "IntegrityDescription"),
                    IotR("failover", "Failover test", "FailoverDescription"),
                    IotR("load", "Load test", "LoadDescription"),
                    IotR("security", "Security test", "SecurityDescription")
                },
                new[]
                {
                    IotB("25e26bc82ae4", "connectivity"),
                    IotB("86a4727de213", "latency"),
                    IotB("28b7c6ea44ec", "integrity"),
                    IotB("2ab66e10e733", "failover"),
                    IotB("e1d93cee73f9", "load"),
                    IotB("e51f94dafe13", "security")
                }),

            IotP(
                "iot_testing_network_quality",
                new[]
                {
                    IotR("connectivity", "Message receipt evidence", "ReceiptDescription"),
                    IotR("latency", "Timestamp latency evidence", "LatencyDescription"),
                    IotR("integrity", "Sequence and payload evidence", "IntegrityDescription"),
                    IotR("pass_rule", "Repeated-trial pass rule", "NetworkQualityRule")
                },
                new[]
                {
                    IotB("28ea36cef2ad", "connectivity"),
                    IotB("a8e8b8f1996f", "latency"),
                    IotB("ecebc5381d9d", "integrity"),
                    IotB("be282504bf4c", "latency", "pass_rule")
                }),

            IotP(
                "iot_testing_resilience_security",
                new[]
                {
                    IotR("failover", "Failover behavior", "FailoverDescription"),
                    IotR("buffer_resync", "Buffer and re-synchronization", "BufferDescription"),
                    IotR("load", "Load behavior", "LoadDescription"),
                    IotR("security", "TLS and authenticated identity", "SecurityDescription")
                },
                new[]
                {
                    IotB("527b26fd7cd8", "failover"),
                    IotB("4a43963cb9b2", "buffer_resync"),
                    IotB("84cb61db5521", "load"),
                    IotB("c768b9e58ee7", "security")
                }),

            IotP(
                "iot_system_final_intro",
                new[]
                {
                    IotR("physical_edge", "Physical system and edge gateway", "PhysicalSystemModule", "EdgeGatewayModule", "DataFlow_1"),
                    IotR("network_cloud_dashboard", "Network, cloud, and dashboard", "NetworkModule", "CloudModule", "DashboardModule", "DataFlow_2", "DataFlow_3", "DataFlow_4"),
                    IotR("command_return", "Command return path", "CommandPathTitle", "CommandReturn_1", "CommandReturn_2", "CommandReturn_3", "CommandReturn_4")
                },
                new[]
                {
                    IotB("9e3c3df7613b", "physical_edge"),
                    IotB("ac3f94f25c9a", "network_cloud_dashboard"),
                    IotB("a57338638a6a", "command_return")
                })
        };
    }
}
#endif
