#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

public static partial class SetupEditableTeachingScreens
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
}
#endif
