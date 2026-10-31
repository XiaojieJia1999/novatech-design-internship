using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System;
using TMPro;
using UnityEditor;
using UnityEngine.UI;
using UnityEngine;

/// <summary>Checks the authored teaching prefabs and their Yarn line bindings in each concept lab.</summary>
public static partial class TeachingScreenValidation
{
    private static readonly string[] NumericSensorTableStepIds =
    {
        "sensor_temperature",
        "sensor_position",
        "sensor_proximity",
        "sensor_force_pressure",
        "sensor_light"
    };

    [MenuItem("Tools/Training/Validate Mechatronics Sensor Table Prefabs")]
    public static void ValidateMechatronicsSensorTablePrefabsMenu()
    {
        Debug.Log(ValidateMechatronicsSensorTableText());
    }

    public static string ValidateMechatronicsSensorTableText()
    {
        int validPrefabs = 0;
        int parsedCells = 0;
        int expectedCells = 0;
        int numericDataCells = 0;
        int secondBasedResponseRows = 0;
        List<string> issues = new List<string>();

        for (int stepIndex = 0; stepIndex < NumericSensorTableStepIds.Length; stepIndex++)
        {
            string stepId = NumericSensorTableStepIds[stepIndex];
            string path = GetPrefabPath(stepId);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            int issueCountBefore = issues.Count;

            if (prefab == null)
            {
                issues.Add($"{stepId}: prefab is missing at {path}.");
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                TeachingFullScreenPage page = root.GetComponent<TeachingFullScreenPage>();
                if (page == null)
                {
                    issues.Add($"{stepId}: TeachingFullScreenPage is missing.");
                }
                else if (!string.Equals(page.stepId, stepId, StringComparison.Ordinal))
                {
                    issues.Add($"{stepId}: TeachingFullScreenPage.stepId is '{page.stepId}'.");
                }

                Transform table = root.transform.Find("EditableTable");
                if (table == null)
                {
                    issues.Add($"{stepId}: EditableTable is missing.");
                    continue;
                }

                Dictionary<int, string> headers = new Dictionary<int, string>();
                Dictionary<int, Dictionary<int, string>> rows =
                    new Dictionary<int, Dictionary<int, string>>();
                TMP_Text[] texts = table.GetComponentsInChildren<TMP_Text>(true);

                for (int textIndex = 0; textIndex < texts.Length; textIndex++)
                {
                    TMP_Text text = texts[textIndex];
                    if (text == null || text.transform.parent == null)
                    {
                        continue;
                    }

                    string cellName = text.transform.parent.name;
                    string value = text.text ?? string.Empty;
                    if (TryParseHeaderCell(cellName, out int headerColumn))
                    {
                        headers[headerColumn] = value;
                        continue;
                    }

                    if (!TryParseDataCell(cellName, out int rowIndex, out int columnIndex))
                    {
                        continue;
                    }

                    if (!rows.TryGetValue(rowIndex, out Dictionary<int, string> row))
                    {
                        row = new Dictionary<int, string>();
                        rows[rowIndex] = row;
                    }

                    row[columnIndex] = value;
                }

                int columnCount = headers.Count;
                int rowCount = rows.Count;
                expectedCells += columnCount * (rowCount + 1);
                parsedCells += headers.Count;

                ValidateContiguousIndices(headers.Keys, columnCount, stepId, "header", issues);
                ValidateContiguousIndices(rows.Keys, rowCount, stepId, "row", issues);
                ValidateNonEmptyCells(headers, stepId, "header", issues);

                int responseRowsInPrefab = 0;
                for (int rowIndex = 0; rowIndex < rowCount; rowIndex++)
                {
                    if (!rows.TryGetValue(rowIndex, out Dictionary<int, string> row))
                    {
                        continue;
                    }

                    parsedCells += row.Count;
                    if (row.Count != columnCount)
                    {
                        issues.Add($"{stepId}: row {rowIndex} has {row.Count} cells; expected {columnCount}.");
                    }

                    for (int column = 0; column < columnCount; column++)
                    {
                        if (!row.TryGetValue(column, out string value))
                        {
                            issues.Add($"{stepId}: row {rowIndex}, column {column} is missing.");
                            continue;
                        }

                        if (string.IsNullOrWhiteSpace(value))
                        {
                            issues.Add($"{stepId}: row {rowIndex}, column {column} is empty.");
                        }

                        if (column > 0 && ContainsAsciiDigit(value))
                        {
                            numericDataCells++;
                        }
                    }

                    if (!row.TryGetValue(0, out string label)
                        || !label.StartsWith("Response Time", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    responseRowsInPrefab++;
                    bool rowUsesSeconds = label.IndexOf("(s)", StringComparison.OrdinalIgnoreCase) >= 0;
                    for (int column = 1; column < columnCount; column++)
                    {
                        rowUsesSeconds &= row.TryGetValue(column, out string value) && UsesSeconds(value);
                    }

                    if (rowUsesSeconds)
                    {
                        secondBasedResponseRows++;
                    }
                    else
                    {
                        issues.Add($"{stepId}: Response Time must use seconds (s) in every data cell.");
                    }
                }

                if (responseRowsInPrefab != 1)
                {
                    issues.Add($"{stepId}: expected one Response Time row; found {responseRowsInPrefab}.");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            if (issues.Count == issueCountBefore)
            {
                validPrefabs++;
            }
        }

        StringBuilder result = new StringBuilder();
        result.Append(
            $"Mechatronics sensor prefab tables: {validPrefabs}/{NumericSensorTableStepIds.Length} valid; " +
            $"{parsedCells}/{expectedCells} cells present; {numericDataCells} numeric data cells; " +
            $"{secondBasedResponseRows}/{NumericSensorTableStepIds.Length} response-time rows use seconds; " +
            $"issues {issues.Count}.");
        for (int issueIndex = 0; issueIndex < issues.Count; issueIndex++)
        {
            result.AppendLine();
            result.Append("- ");
            result.Append(issues[issueIndex]);
        }

        return result.ToString();
    }

    private static bool TryParseHeaderCell(string objectName, out int column)
    {
        column = -1;
        const string prefix = "Header_";
        return !string.IsNullOrWhiteSpace(objectName)
            && objectName.StartsWith(prefix, StringComparison.Ordinal)
            && int.TryParse(objectName.Substring(prefix.Length), out column);
    }

    private static bool TryParseDataCell(string objectName, out int row, out int column)
    {
        row = -1;
        column = -1;
        if (string.IsNullOrWhiteSpace(objectName))
        {
            return false;
        }

        string[] parts = objectName.Split('_');
        return parts.Length == 4
            && string.Equals(parts[0], "Row", StringComparison.Ordinal)
            && string.Equals(parts[2], "Cell", StringComparison.Ordinal)
            && int.TryParse(parts[1], out row)
            && int.TryParse(parts[3], out column);
    }

    private static void ValidateContiguousIndices(
        ICollection<int> indices,
        int expectedCount,
        string stepId,
        string label,
        List<string> issues)
    {
        for (int index = 0; index < expectedCount; index++)
        {
            if (!indices.Contains(index))
            {
                issues.Add($"{stepId}: {label} index {index} is missing.");
            }
        }
    }

    private static void ValidateNonEmptyCells(
        Dictionary<int, string> cells,
        string stepId,
        string label,
        List<string> issues)
    {
        foreach (KeyValuePair<int, string> cell in cells)
        {
            if (string.IsNullOrWhiteSpace(cell.Value))
            {
                issues.Add($"{stepId}: {label} {cell.Key} is empty.");
            }
        }
    }

    private static bool UsesSeconds(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !ContainsAsciiDigit(value))
        {
            return false;
        }

        string lower = value.ToLowerInvariant();
        if (lower.Contains("hz")
            || lower.Contains(" ms")
            || lower.Contains(" us")
            || lower.Contains("µs"))
        {
            return false;
        }

        return lower.Contains(" s");
    }

    private static bool ContainsAsciiDigit(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        for (int index = 0; index < value.Length; index++)
        {
            if (value[index] >= '0' && value[index] <= '9')
            {
                return true;
            }
        }

        return false;
    }
    private const string RootPrefabFolder = "Assets/Resources/Training/TeachingScreens";
    private const string Level2MechatronicsFolder = RootPrefabFolder + "/level2/mechatronics";
    private const string Level3IotFolder = RootPrefabFolder + "/level3/iot";
    private static readonly Vector2 DesignSize = new Vector2(1360f, 884f);

    public static string ValidateLevel3IotCompactHeaders()
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { Level3IotFolder });
        int total = 0;
        int compact = 0;
        int expanded = 0;

        for (int i = 0; i < prefabGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
            if (string.IsNullOrWhiteSpace(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                total++;
                RectTransform title = FindDirectChildRect(root.transform, "Title");
                RectTransform subtitle = FindDirectChildRect(root.transform, "Subtitle");
                if (title != null && subtitle != null && title.anchorMin.y >= 0.92f && subtitle.anchorMin.y >= 0.86f)
                {
                    compact++;
                }

                if (HasExpandedLevel3Body(root.transform))
                {
                    expanded++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        return $"Level3 IoT compact headers: {compact}/{total}; expanded body prefabs: {expanded}/{total}.";
    }

    public static string ValidateIotRequirementsTextLayout()
    {
        string[] stepIds =
        {
            "iot_requirements_overview",
            "iot_requirements_checklist",
            "iot_requirements_specification"
        };

        List<string> issues = new List<string>();
        for (int i = 0; i < stepIds.Length; i++)
        {
            string path = GetRootPrefabPath(stepIds[i]);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                issues.Add($"{stepIds[i]}: missing prefab");
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
                for (int textIndex = 0; textIndex < texts.Length; textIndex++)
                {
                    TMP_Text text = texts[textIndex];
                    RectTransform rect = text.rectTransform;
                    Vector2 size = GetReferenceSize(rect);
                    if (size.x <= 1f || size.y <= 1f)
                    {
                        continue;
                    }

                    Vector2 preferred = text.GetPreferredValues(text.text, Mathf.Max(1f, size.x - 8f), 0f);
                    if (preferred.y > size.y + 6f)
                    {
                        issues.Add($"{stepIds[i]}/{text.name}: preferred height {preferred.y:0.0} > rect {size.y:0.0}");
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        if (issues.Count == 0)
        {
            return "IoT requirements text layout: no obvious TMP height overflow in 3/3 prefabs.";
        }

        StringBuilder builder = new StringBuilder("IoT requirements text layout issues:");
        for (int i = 0; i < issues.Count; i++)
        {
            builder.AppendLine();
            builder.Append("- ");
            builder.Append(issues[i]);
        }

        return builder.ToString();
    }

    public static string ValidateIotTestingTextLayout()
    {
        string[] stepIds =
        {
            "iot_testing_overview",
            "iot_testing_network_quality",
            "iot_testing_resilience_security"
        };

        List<string> issues = new List<string>();
        for (int i = 0; i < stepIds.Length; i++)
        {
            string path = GetRootPrefabPath(stepIds[i]);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                issues.Add($"{stepIds[i]}: missing prefab");
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
                for (int textIndex = 0; textIndex < texts.Length; textIndex++)
                {
                    TMP_Text text = texts[textIndex];
                    RectTransform rect = text.rectTransform;
                    Vector2 size = GetReferenceSize(rect);
                    if (size.x <= 1f || size.y <= 1f)
                    {
                        continue;
                    }

                    Vector2 preferred = text.GetPreferredValues(text.text, Mathf.Max(1f, size.x - 8f), 0f);
                    if (preferred.y > size.y + 6f)
                    {
                        issues.Add($"{stepIds[i]}/{text.name}: preferred height {preferred.y:0.0} > rect {size.y:0.0}");
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        if (issues.Count == 0)
        {
            return "IoT testing text layout: no obvious TMP height overflow in 3/3 prefabs.";
        }

        StringBuilder builder = new StringBuilder("IoT testing text layout issues:");
        for (int i = 0; i < issues.Count; i++)
        {
            builder.AppendLine();
            builder.Append("- ");
            builder.Append(issues[i]);
        }

        return builder.ToString();
    }

    private static Vector2 GetReferenceSize(Transform parent)
    {
        RectTransform rect = parent as RectTransform;
        if (rect == null)
        {
            return DesignSize;
        }

        Vector2 parentSize = rect.parent is RectTransform parentRect
            ? GetReferenceSize(parentRect)
            : DesignSize;
        Vector2 anchorSpan = rect.anchorMax - rect.anchorMin;
        return new Vector2(
            Mathf.Max(1f, anchorSpan.x * parentSize.x + rect.sizeDelta.x),
            Mathf.Max(1f, anchorSpan.y * parentSize.y + rect.sizeDelta.y));
    }

    private static string GetPrefabPath(string stepId)
    {
        return $"{GetTeachingScreenPrefabFolder(stepId)}/{stepId}.prefab";
    }

    private static string GetRootPrefabPath(string stepId)
    {
        return GetPrefabPath(stepId);
    }

    private static bool HasExpandedLevel3Body(Transform root)
    {
        if (root == null)
        {
            return false;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            RectTransform child = root.GetChild(i) as RectTransform;
            if (child == null || IsHeaderOrBackground(child.name))
            {
                continue;
            }

            if (child.anchorMax.y >= 0.84f)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsHeaderOrBackground(string objectName)
    {
        return objectName == "Background"
            || objectName == "Title"
            || objectName == "Subtitle"
            || objectName == IotHighlightContainerName;
    }

    private static bool Approximately(Vector2 a, Vector2 b)
    {
        return Mathf.Abs(a.x - b.x) < 0.0005f && Mathf.Abs(a.y - b.y) < 0.0005f;
    }

    private static RectTransform FindDirectChildRect(Transform root, string name)
    {
        if (root == null)
        {
            return null;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            RectTransform child = root.GetChild(i) as RectTransform;
            if (child != null && child.name == name)
            {
                return child;
            }
        }

        return null;
    }

    private static string GetTeachingScreenPrefabFolder(string stepId)
    {
        if (TryGetBigDataTeachingScreenPrefabFolder(stepId, out string bigDataFolder))
        {
            return bigDataFolder;
        }

        if (TryGetCpsTeachingScreenPrefabFolder(stepId, out string cpsFolder))
        {
            return cpsFolder;
        }

        switch (stepId)
        {
            case "sensor_signal":
            case "sensor_temperature":
            case "sensor_position":
            case "sensor_proximity":
            case "sensor_force_pressure":
            case "sensor_light":
            case "sensor_choice":
                return $"{Level2MechatronicsFolder}/sensors";

            case "actuator_types":
            case "actuator_choice":
                return $"{Level2MechatronicsFolder}/actuators";

            case "control_open_loop":
            case "control_closed_loop":
            case "pid_controller":
                return $"{Level2MechatronicsFolder}/control";

            case "signals_interface_flow":
            case "signals_interface_key_ideas":
                return $"{Level2MechatronicsFolder}/signals_interface";

            case "requirements_mechatronics":
            case "requirements_mechatronics_example":
                return $"{Level2MechatronicsFolder}/requirements";

            case "testing_mechatronics_overview":
            case "testing_step_response":
            case "testing_application":
                return $"{Level2MechatronicsFolder}/testing";

            case "iot_overview":
                return $"{Level3IotFolder}/broad_overview";

            case "iot_connectivity":
            case "iot_connectivity_options":
            case "iot_connectivity_selection":
                return $"{Level3IotFolder}/devices_connectivity";

            case "iot_edge_intro":
            case "iot_cloud_intro":
            case "iot_edge_cloud":
                return $"{Level3IotFolder}/edge_vs_cloud";

            case "iot_protocols_mqtt":
            case "iot_protocols_rest_coap":
            case "iot_protocols_mqtt_rest_comparison":
            case "iot_protocols_data_security":
                return $"{Level3IotFolder}/protocols_data_format";

            case "iot_cloud_pipeline":
            case "iot_cloud_ingest_store":
            case "iot_cloud_process_action":
                return $"{Level3IotFolder}/cloud_side";

            case "iot_architecture_flow":
            case "iot_architecture_summary":
                return $"{Level3IotFolder}/data_flow_architecture";

            case "iot_requirements_overview":
            case "iot_requirements_checklist":
            case "iot_requirements_specification":
                return $"{Level3IotFolder}/requirements";

            case "iot_testing_overview":
            case "iot_testing_network_quality":
            case "iot_testing_resilience_security":
                return $"{Level3IotFolder}/testing_system";

            case "iot_system_final_intro":
                return $"{Level3IotFolder}/final_system";

            default:
                if (!string.IsNullOrWhiteSpace(stepId) && stepId.StartsWith("iot_", StringComparison.Ordinal))
                {
                    return Level3IotFolder;
                }

                return Level2MechatronicsFolder;
        }
    }
}
