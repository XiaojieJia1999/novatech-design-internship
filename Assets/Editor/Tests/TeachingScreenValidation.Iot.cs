using System.Collections.Generic;
using System.Linq;
using System;
using UnityEditor;
using UnityEngine;

public static partial class TeachingScreenValidation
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
    [MenuItem("Tools/Training/Validate Level3 IoT Teaching Screens")]
    public static void ValidateIotTeachingScreensMenu()
    {
        Debug.Log(ValidateIotTeachingScreens());
    }

    public static string ValidateIotTeachingScreens()
    {
        List<string> issues = new List<string>();
        HashSet<string> globalLineIds = new HashSet<string>(StringComparer.Ordinal);
        Dictionary<string, IotHighlightPageSpec> specsByStep = BuildIotHighlightPageSpecs()
            .ToDictionary(spec => spec.stepId, StringComparer.Ordinal);
        int totalLineCount = 0;
        int playerLineCount = 0;
        int regionCount = 0;
        int boundLineCount = 0;

        for (int i = 0; i < IotHighlightStepIds.Length; i++)
        {
            string stepId = IotHighlightStepIds[i];
            string path = GetPrefabPath(stepId);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                issues.Add(stepId + ": missing prefab " + path);
                continue;
            }
            if (!specsByStep.TryGetValue(stepId, out IotHighlightPageSpec pageSpec))
            {
                issues.Add(stepId + ": missing expected highlight specification");
                continue;
            }

            ValidateIotDialogueHighlights(
                stepId,
                prefab,
                pageSpec,
                issues,
                globalLineIds,
                ref totalLineCount,
                ref playerLineCount,
                ref regionCount,
                ref boundLineCount);
        }

        string summary = $"Level3 IoT dialogue highlights: {IotHighlightStepIds.Length} prefabs, "
            + $"{totalLineCount} screen-context lines, {playerLineCount} player lines, "
            + $"{regionCount} semantic regions, {boundLineCount} bound Emily lines.";
        return issues.Count == 0
            ? summary + " Validation passed."
            : summary + $" Validation found {issues.Count} issue(s):\n- " + string.Join("\n- ", issues);
    }

    private static void ValidateIotDialogueHighlights(
        string stepId,
        GameObject prefab,
        IotHighlightPageSpec pageSpec,
        List<string> issues,
        HashSet<string> globalLineIds,
        ref int totalLineCount,
        ref int playerLineCount,
        ref int regionCount,
        ref int boundLineCount)
    {
        IReadOnlyList<DialogueHighlightYarnLine> lines = DialogueHighlightYarnIndex.GetLines(stepId);
        totalLineCount += lines.Count;
        HashSet<string> currentLineIds = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> playerLineIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < lines.Count; i++)
        {
            DialogueHighlightYarnLine line = lines[i];
            string normalizedLineId = NormalizeIotHighlightLineId(line.LineId);
            if (string.IsNullOrWhiteSpace(normalizedLineId))
            {
                issues.Add(stepId + $": dialogue line {i} has no stable #line ID");
                continue;
            }
            currentLineIds.Add(normalizedLineId);
            if (!globalLineIds.Add(normalizedLineId))
            {
                issues.Add(stepId + ": duplicate dialogue line ID " + normalizedLineId);
            }
            if (string.Equals(line.Speaker, "You", StringComparison.OrdinalIgnoreCase))
            {
                playerLineCount++;
                playerLineIds.Add(normalizedLineId);
            }
        }

        DialogueHighlightAuthoring authoring = prefab.GetComponent<DialogueHighlightAuthoring>();
        if (authoring == null)
        {
            issues.Add(stepId + ": missing DialogueHighlightAuthoring");
            return;
        }

        RectTransform rootRect = prefab.transform as RectTransform;
        float rootArea = rootRect == null ? 0f : Mathf.Abs(rootRect.rect.width * rootRect.rect.height);
        Dictionary<string, IotHighlightRegionSpec> expectedRegionsById = new Dictionary<string, IotHighlightRegionSpec>(StringComparer.Ordinal);
        for (int i = 0; i < pageSpec.regions.Length; i++)
        {
            IotHighlightRegionSpec expectedRegion = pageSpec.regions[i];
            if (expectedRegion == null || string.IsNullOrWhiteSpace(expectedRegion.id))
            {
                issues.Add(stepId + ": specification contains a highlight region without an ID");
                continue;
            }
            if (!expectedRegionsById.TryAdd(expectedRegion.id, expectedRegion))
            {
                issues.Add(stepId + ": duplicate expected highlight region ID " + expectedRegion.id);
            }
        }

        DialogueHighlightRegion[] regions = prefab.GetComponentsInChildren<DialogueHighlightRegion>(true);
        regionCount += regions.Length;
        Dictionary<string, DialogueHighlightRegion> regionsById = new Dictionary<string, DialogueHighlightRegion>(StringComparer.Ordinal);
        for (int i = 0; i < regions.Length; i++)
        {
            DialogueHighlightRegion region = regions[i];
            if (region == null || string.IsNullOrWhiteSpace(region.RegionId))
            {
                issues.Add(stepId + ": contains a highlight region without a region ID");
                continue;
            }
            if (!regionsById.TryAdd(region.RegionId, region))
            {
                issues.Add(stepId + ": duplicate highlight region ID " + region.RegionId);
            }
            if (!expectedRegionsById.TryGetValue(region.RegionId, out IotHighlightRegionSpec expectedRegion))
            {
                issues.Add(stepId + ": unexpected highlight region " + region.RegionId);
            }

            RectTransform rect = region.RectTransform;
            if (rect == null || rect.rect.width <= 0.5f || rect.rect.height <= 0.5f)
            {
                issues.Add(stepId + ": highlight region has no visible area " + region.RegionId);
                continue;
            }
            float area = Mathf.Abs(rect.rect.width * rect.rect.height);
            if (rootArea > 0f && area / rootArea > 0.92f)
            {
                issues.Add(stepId + ": highlight region is effectively full-screen " + region.RegionId);
            }
            if (expectedRegion != null && expectedRegion.useExplicitRect)
            {
                ValidateIotExplicitRegion(stepId, region, expectedRegion, issues);
            }
        }

        Dictionary<string, HashSet<string>> actualBindings = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        for (int i = 0; i < authoring.Bindings.Count; i++)
        {
            DialogueHighlightBinding binding = authoring.Bindings[i];
            if (binding == null)
            {
                issues.Add(stepId + ": contains a null dialogue-highlight binding");
                continue;
            }

            string lineId = NormalizeIotHighlightLineId(binding.LineId);
            if (!currentLineIds.Contains(lineId))
            {
                issues.Add(stepId + ": binding references stale line ID " + binding.LineId);
            }
            if (playerLineIds.Contains(lineId))
            {
                issues.Add(stepId + ": player dialogue must not highlight content (" + binding.LineId + ")");
            }

            if (!actualBindings.TryGetValue(lineId, out HashSet<string> ids))
            {
                ids = new HashSet<string>(StringComparer.Ordinal);
                actualBindings.Add(lineId, ids);
                boundLineCount++;
            }
            for (int regionIndex = 0; regionIndex < binding.Regions.Count; regionIndex++)
            {
                DialogueHighlightRegion region = binding.Regions[regionIndex];
                if (region == null)
                {
                    issues.Add(stepId + ": binding " + binding.LineId + " contains a missing region reference");
                    continue;
                }
                ids.Add(region.RegionId);
            }
        }

        Dictionary<string, HashSet<string>> expectedBindings = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        for (int i = 0; i < pageSpec.bindings.Length; i++)
        {
            IotHighlightBindingSpec expectedBinding = pageSpec.bindings[i];
            string lineId = NormalizeIotHighlightLineId(expectedBinding.lineId);
            if (!expectedBindings.TryAdd(lineId, new HashSet<string>(expectedBinding.regionIds, StringComparer.Ordinal)))
            {
                issues.Add(stepId + ": duplicate expected dialogue-highlight binding " + lineId);
            }
            for (int regionIndex = 0; regionIndex < expectedBinding.regionIds.Length; regionIndex++)
            {
                if (!expectedRegionsById.ContainsKey(expectedBinding.regionIds[regionIndex]))
                {
                    issues.Add(stepId + ": expected binding " + lineId
                        + " references undefined region " + expectedBinding.regionIds[regionIndex]);
                }
            }
        }

        foreach (string actualLineId in actualBindings.Keys)
        {
            if (!expectedBindings.ContainsKey(actualLineId))
            {
                issues.Add(stepId + ": unexpected dialogue-highlight binding " + actualLineId);
            }
        }

        for (int i = 0; i < pageSpec.regions.Length; i++)
        {
            if (!regionsById.ContainsKey(pageSpec.regions[i].id))
            {
                issues.Add(stepId + ": missing expected highlight region " + pageSpec.regions[i].id);
            }
        }

        for (int i = 0; i < pageSpec.bindings.Length; i++)
        {
            IotHighlightBindingSpec expected = pageSpec.bindings[i];
            string lineId = NormalizeIotHighlightLineId(expected.lineId);
            DialogueHighlightYarnLine line = lines.FirstOrDefault(
                item => string.Equals(NormalizeIotHighlightLineId(item.LineId), lineId, StringComparison.Ordinal));
            if (line == null)
            {
                issues.Add(stepId + ": expected binding references missing line " + lineId);
                continue;
            }
            if (!string.Equals(line.Speaker, "Emily", StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(stepId + ": expected binding is not Emily dialogue " + lineId);
                continue;
            }
            if (!actualBindings.TryGetValue(lineId, out HashSet<string> actualRegionIds))
            {
                issues.Add(stepId + ": dialogue line has no highlight binding " + lineId);
                continue;
            }
            for (int regionIndex = 0; regionIndex < expected.regionIds.Length; regionIndex++)
            {
                if (!actualRegionIds.Contains(expected.regionIds[regionIndex]))
                {
                    issues.Add(stepId + ": dialogue line " + lineId + " is not bound to " + expected.regionIds[regionIndex]);
                }
            }
            HashSet<string> expectedRegionIds = expectedBindings[lineId];
            foreach (string actualRegionId in actualRegionIds)
            {
                if (!expectedRegionIds.Contains(actualRegionId))
                {
                    issues.Add(stepId + ": dialogue line " + lineId
                        + " has unexpected region binding " + actualRegionId);
                }
            }
        }
    }

    private static void ValidateIotExplicitRegion(
        string stepId,
        DialogueHighlightRegion region,
        IotHighlightRegionSpec expected,
        List<string> issues)
    {
        RectTransform rect = region.RectTransform;
        bool matches = rect != null
            && string.Equals(rect.name, expected.objectName, StringComparison.Ordinal)
            && string.Equals(region.DisplayName, expected.label, StringComparison.Ordinal)
            && IotApproximately(rect.anchorMin, expected.anchorMin)
            && IotApproximately(rect.anchorMax, expected.anchorMax)
            && IotApproximately(rect.pivot, expected.pivot)
            && IotApproximately(rect.anchoredPosition, expected.anchoredPosition)
            && IotApproximately(rect.sizeDelta, expected.sizeDelta)
            && IotApproximatelyEuler(rect.localEulerAngles, expected.localEulerAngles)
            && IotApproximately(rect.localScale, expected.localScale)
            && rect.gameObject.activeSelf == expected.activeSelf;
        if (!matches)
        {
            issues.Add(stepId + ": explicit highlight region differs from specification " + expected.id);
        }
    }

    private static bool IotApproximately(Vector2 actual, Vector2 expected)
    {
        return Mathf.Abs(actual.x - expected.x) <= 0.01f
            && Mathf.Abs(actual.y - expected.y) <= 0.01f;
    }

    private static bool IotApproximately(Vector3 actual, Vector3 expected)
    {
        return Mathf.Abs(actual.x - expected.x) <= 0.01f
            && Mathf.Abs(actual.y - expected.y) <= 0.01f
            && Mathf.Abs(actual.z - expected.z) <= 0.01f;
    }

    private static bool IotApproximatelyEuler(Vector3 actual, Vector3 expected)
    {
        return Mathf.Abs(Mathf.DeltaAngle(actual.x, expected.x)) <= 0.01f
            && Mathf.Abs(Mathf.DeltaAngle(actual.y, expected.y)) <= 0.01f
            && Mathf.Abs(Mathf.DeltaAngle(actual.z, expected.z)) <= 0.01f;
    }
    private const string IotHighlightContainerName = "DialogueHighlightRegions";

    private static readonly string[] IotHighlightStepIds =
    {
        "iot_overview",
        "iot_connectivity",
        "iot_connectivity_options",
        "iot_connectivity_selection",
        "iot_edge_intro",
        "iot_cloud_intro",
        "iot_edge_cloud",
        "iot_protocols_mqtt",
        "iot_protocols_rest_coap",
        "iot_protocols_mqtt_rest_comparison",
        "iot_protocols_data_security",
        "iot_cloud_pipeline",
        "iot_cloud_ingest_store",
        "iot_cloud_process_action",
        "iot_architecture_flow",
        "iot_architecture_summary",
        "iot_requirements_overview",
        "iot_requirements_checklist",
        "iot_requirements_specification",
        "iot_testing_overview",
        "iot_testing_network_quality",
        "iot_testing_resilience_security",
        "iot_system_final_intro"
    };

    private sealed class IotHighlightRegionSpec
    {
        public string id;
        public string label;
        public string[] selectors;
        public bool useNormalizedRect;
        public Vector2 normalizedMin;
        public Vector2 normalizedMax;
        public float padding = 9f;
        public bool useExplicitRect;
        public string objectName;
        public Vector2 anchorMin;
        public Vector2 anchorMax;
        public Vector2 pivot = new Vector2(0.5f, 0.5f);
        public Vector2 anchoredPosition;
        public Vector2 sizeDelta;
        public Vector3 localEulerAngles;
        public Vector3 localScale = Vector3.one;
        public bool activeSelf = true;
    }

    private sealed class IotHighlightBindingSpec
    {
        public string lineId;
        public string[] regionIds;
    }

    private sealed class IotHighlightPageSpec
    {
        public string stepId;
        public IotHighlightRegionSpec[] regions;
        public IotHighlightBindingSpec[] bindings;
    }

    private static string NormalizeIotHighlightLineId(string lineId)
    {
        if (string.IsNullOrWhiteSpace(lineId))
        {
            return string.Empty;
        }
        string trimmed = lineId.Trim();
        return trimmed.StartsWith("line:", StringComparison.Ordinal) ? trimmed : "line:" + trimmed;
    }

    private static IotHighlightRegionSpec IotR(string id, string label, params string[] selectors)
    {
        return new IotHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = selectors,
            normalizedMin = Vector2.zero,
            normalizedMax = Vector2.one
        };
    }

    private static IotHighlightRegionSpec IotRM(
        string id,
        string label,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        return new IotHighlightRegionSpec
        {
            id = id,
            label = label,
            selectors = Array.Empty<string>(),
            useExplicitRect = true,
            objectName = objectName,
            anchorMin = anchorMin,
            anchorMax = anchorMax,
            pivot = new Vector2(0.5f, 0.5f),
            anchoredPosition = anchoredPosition,
            sizeDelta = sizeDelta,
            localEulerAngles = Vector3.zero,
            localScale = Vector3.one,
            activeSelf = true
        };
    }

    private static IotHighlightBindingSpec IotB(string lineId, params string[] regionIds)
    {
        return new IotHighlightBindingSpec
        {
            lineId = NormalizeIotHighlightLineId(lineId),
            regionIds = regionIds
        };
    }

    private static IotHighlightPageSpec IotP(
        string stepId,
        IotHighlightRegionSpec[] regions,
        IotHighlightBindingSpec[] bindings)
    {
        return new IotHighlightPageSpec
        {
            stepId = stepId,
            regions = regions ?? Array.Empty<IotHighlightRegionSpec>(),
            bindings = bindings ?? Array.Empty<IotHighlightBindingSpec>()
        };
    }
}
