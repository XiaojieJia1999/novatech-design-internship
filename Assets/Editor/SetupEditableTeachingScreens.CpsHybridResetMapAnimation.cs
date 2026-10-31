#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class SetupEditableTeachingScreens
{
    private const string CpsHybridResetMapStepId = "cps_hybrid_hysteresis_summary";
    private const string LegacyCpsHybridResetRule = "impact: v := -e v";
    private const string LegacyCpsHybridCombinedRule =
        "GUARD: h = 0, v_before < 0\nRESET: v_after := -e v_before (0 < e < 1)";
    private const string LegacyCpsHybridDampedResetRule =
        "RESET: v_after := -e v_before (0 < e < 1)";
    private const string CpsHybridGuardRule = "GUARD: h = 0, v_before < 0";
    private const string CpsHybridResetRule = "RESET: v_after := -v_before (ideal e = 1)";

    [MenuItem("Tools/Training/Install CPS Hybrid Reset Map Animation (Preserve Layout)")]
    public static void InstallCpsHybridResetMapAnimation()
    {
        CpsScreenDefinition definition = FindCpsHybridResetMapDefinition();
        if (definition == null)
        {
            Debug.LogError("SetupEditableTeachingScreens: missing CPS hybrid reset-map screen definition.");
            return;
        }

        string path = GetCpsPrefabPath(definition);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogError("SetupEditableTeachingScreens: missing CPS hybrid reset-map prefab at " + path);
            return;
        }

        bool changed = false;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform resetMap = FindCpsHybridDescendant(root.transform, "ResetMap");
            if (resetMap == null)
            {
                Debug.LogError("SetupEditableTeachingScreens: ResetMap is missing from " + path);
                return;
            }

            changed = ConfigureCpsHybridResetMapAnimation(resetMap);
            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: CPS hybrid reset-map animation installed. Changed: " + changed + ".");
        Debug.Log(ValidateCpsHybridResetMapAnimation());
    }

    public static string ValidateCpsHybridResetMapAnimation()
    {
        List<string> issues = new List<string>();
        CpsScreenDefinition definition = FindCpsHybridResetMapDefinition();
        if (definition == null)
        {
            issues.Add("missing CPS hybrid reset-map screen definition");
        }
        else
        {
            string path = GetCpsPrefabPath(definition);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                issues.Add("missing prefab: " + path);
            }
            else
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    ValidateCpsHybridResetMapAnimation(root, definition, issues);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        return issues.Count == 0
            ? "CPS hybrid reset-map animation validation passed."
            : "CPS hybrid reset-map animation validation found " + issues.Count
                + " issue(s):\n- " + string.Join("\n- ", issues);
    }

    private static bool ConfigureCpsHybridResetMapAnimation(Transform resetMap)
    {
        if (resetMap == null)
        {
            return false;
        }

        bool changed = false;
        CpsHybridResetMapAnimator animator = resetMap.GetComponent<CpsHybridResetMapAnimator>();
        if (animator == null)
        {
            animator = resetMap.gameObject.AddComponent<CpsHybridResetMapAnimator>();
            changed = true;
        }
        changed |= UpgradeCpsHybridIdealBounceDefaults(animator);

        RectTransform fallingBall = FindCpsHybridDescendant(resetMap, "BallBefore") as RectTransform;
        RectTransform risingBall = FindCpsHybridDescendant(resetMap, "BallAfter") as RectTransform;
        RectTransform guardRule = FindCpsHybridDescendant(resetMap, "GuardRule") as RectTransform;
        RectTransform resetRule = FindCpsHybridDescendant(resetMap, "ResetRule") as RectTransform;
        if (guardRule == null)
        {
            CreateCpsTransitionLabel(
                resetMap,
                "GuardRule",
                CpsHybridGuardRule,
                new Vector2(0.485f, 0.645f),
                new Vector2(0.215f, 0.085f),
                20f,
                20f);
            guardRule = FindCpsHybridDescendant(resetMap, "GuardRule") as RectTransform;
            changed = true;
        }
        if (resetRule == null)
        {
            CreateCpsTransitionLabel(
                resetMap,
                "ResetRule",
                CpsHybridResetRule,
                new Vector2(0.485f, 0.315f),
                new Vector2(0.215f, 0.085f),
                20f,
                20f);
            resetRule = FindCpsHybridDescendant(resetMap, "ResetRule") as RectTransform;
            changed = true;
        }

        changed |= ConfigureCpsHybridGuardRuleLabel(guardRule);
        changed |= ConfigureCpsHybridResetRuleLabel(resetRule);

        changed |= AssignCpsHybridRectIfInvalid(ref animator.fallingBall, fallingBall, resetMap);
        changed |= AssignCpsHybridRectIfInvalid(ref animator.risingBall, risingBall, resetMap);
        changed |= AssignCpsHybridRectIfInvalid(ref animator.resetPulseTarget, resetRule, resetMap);

        changed |= AssignCpsHybridGraphicsIfInvalid(
            ref animator.fallingVisuals,
            CollectCpsHybridGraphics(resetMap, "BallBefore", "VelocityDown"),
            resetMap);
        changed |= AssignCpsHybridGraphicsIfInvalid(
            ref animator.guardVisuals,
            CollectCpsHybridGraphics(resetMap, "Floor", "GuardRule"),
            resetMap);
        changed |= AssignCpsHybridGraphicsIfInvalid(
            ref animator.resetVisuals,
            CollectCpsHybridGraphics(resetMap, "ResetArrow", "ResetArrow_Head", "ResetRule"),
            resetMap);
        changed |= AssignCpsHybridGraphicsIfInvalid(
            ref animator.risingVisuals,
            CollectCpsHybridGraphics(resetMap, "BallAfter", "VelocityUp"),
            resetMap);

        if (changed)
        {
            EditorUtility.SetDirty(animator);
            EditorUtility.SetDirty(resetMap.gameObject);
        }
        return changed;
    }

    private static bool UpgradeCpsHybridIdealBounceDefaults(CpsHybridResetMapAnimator animator)
    {
        if (animator == null)
        {
            return false;
        }

        bool generatedDampedDefaults = Mathf.Approximately(animator.cycleSeconds, 4.8f)
            && Mathf.Approximately(animator.fallEnd, 0.42f)
            && Mathf.Approximately(animator.impactEnd, 0.58f)
            && Mathf.Approximately(animator.riseEnd, 0.88f)
            && Mathf.Approximately(animator.fallStartOffset, 22f)
            && Mathf.Approximately(animator.impactOffset, -54f);
        if (!generatedDampedDefaults)
        {
            return false;
        }

        animator.cycleSeconds = 4f;
        animator.fallEnd = 0.42f;
        animator.impactEnd = 0.50f;
        animator.riseEnd = 0.92f;
        animator.impactOffset = -44f;
        EditorUtility.SetDirty(animator);
        return true;
    }

    private static bool ConfigureCpsHybridGuardRuleLabel(RectTransform guardRule)
    {
        if (guardRule == null)
        {
            return false;
        }

        TMP_Text text = guardRule.GetComponentInChildren<TMP_Text>(true);
        if (text == null)
        {
            return false;
        }

        bool managedText = string.IsNullOrWhiteSpace(text.text)
            || string.Equals(text.text.Trim(), CpsHybridGuardRule, StringComparison.Ordinal);
        bool generatedFirstLayout = Approximately(guardRule.anchorMin, new Vector2(0.27f, 0.59f))
            && Approximately(guardRule.anchorMax, new Vector2(0.67f, 0.72f));
        bool generatedCurrentLayout = Approximately(guardRule.anchorMin, new Vector2(0.27f, 0.56f))
            && Approximately(guardRule.anchorMax, new Vector2(0.70f, 0.73f));
        if (!managedText || !(generatedFirstLayout || generatedCurrentLayout))
        {
            return false;
        }

        bool changed = !string.Equals(text.text, CpsHybridGuardRule, StringComparison.Ordinal)
            || !generatedCurrentLayout
            || !Mathf.Approximately(text.fontSize, 20f)
            || !Mathf.Approximately(text.fontSizeMin, 20f)
            || !Mathf.Approximately(text.fontSizeMax, 20f)
            || text.textWrappingMode != TextWrappingModes.NoWrap
            || text.overflowMode != TextOverflowModes.Overflow;
        if (!changed)
        {
            return false;
        }

        guardRule.anchorMin = new Vector2(0.27f, 0.56f);
        guardRule.anchorMax = new Vector2(0.70f, 0.73f);
        text.text = CpsHybridGuardRule;
        text.fontSize = 20f;
        text.fontSizeMin = 20f;
        text.fontSizeMax = 20f;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        EditorUtility.SetDirty(text);
        EditorUtility.SetDirty(guardRule);
        return true;
    }

    private static bool ConfigureCpsHybridResetRuleLabel(RectTransform resetRule)
    {
        if (resetRule == null)
        {
            return false;
        }

        TMP_Text text = resetRule.GetComponentInChildren<TMP_Text>(true);
        if (text == null)
        {
            return false;
        }

        string trimmedText = text.text != null ? text.text.Trim() : string.Empty;
        bool managedText = string.IsNullOrWhiteSpace(trimmedText)
            || string.Equals(trimmedText, LegacyCpsHybridResetRule, StringComparison.Ordinal)
            || string.Equals(trimmedText, LegacyCpsHybridCombinedRule, StringComparison.Ordinal)
            || string.Equals(trimmedText, LegacyCpsHybridDampedResetRule, StringComparison.Ordinal)
            || string.Equals(trimmedText, CpsHybridResetRule, StringComparison.Ordinal);
        bool generatedLegacyLayout = Approximately(resetRule.anchorMin, new Vector2(0.34f, 0.49f))
            && Approximately(resetRule.anchorMax, new Vector2(0.60f, 0.69f));
        bool generatedFirstAnimationLayout = Approximately(resetRule.anchorMin, new Vector2(0.28f, 0.475f))
            && Approximately(resetRule.anchorMax, new Vector2(0.66f, 0.705f));
        bool generatedTallLayout = Approximately(resetRule.anchorMin, new Vector2(0.27f, 0.405f))
            && Approximately(resetRule.anchorMax, new Vector2(0.67f, 0.745f));
        bool generatedCombinedLayout = Approximately(resetRule.anchorMin, new Vector2(0.27f, 0.23f))
            && Approximately(resetRule.anchorMax, new Vector2(0.67f, 0.47f));
        bool generatedFirstSplitLayout = Approximately(resetRule.anchorMin, new Vector2(0.27f, 0.27f))
            && Approximately(resetRule.anchorMax, new Vector2(0.67f, 0.40f));
        bool generatedCurrentLayout = Approximately(resetRule.anchorMin, new Vector2(0.27f, 0.23f))
            && Approximately(resetRule.anchorMax, new Vector2(0.70f, 0.40f));
        if (!managedText
            || !(generatedLegacyLayout
                || generatedFirstAnimationLayout
                || generatedTallLayout
                || generatedCombinedLayout
                || generatedFirstSplitLayout
                || generatedCurrentLayout))
        {
            return false;
        }

        bool changed = !string.Equals(text.text, CpsHybridResetRule, StringComparison.Ordinal)
            || !generatedCurrentLayout
            || !Mathf.Approximately(text.fontSize, 20f)
            || !Mathf.Approximately(text.fontSizeMin, 20f)
            || !Mathf.Approximately(text.fontSizeMax, 20f)
            || text.textWrappingMode != TextWrappingModes.NoWrap
            || text.overflowMode != TextOverflowModes.Overflow;
        if (!changed)
        {
            return false;
        }

        resetRule.anchorMin = new Vector2(0.27f, 0.23f);
        resetRule.anchorMax = new Vector2(0.70f, 0.40f);
        text.text = CpsHybridResetRule;
        text.fontSize = 20f;
        text.fontSizeMin = 20f;
        text.fontSizeMax = 20f;
        text.lineSpacing = 0f;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        EditorUtility.SetDirty(text);
        EditorUtility.SetDirty(resetRule);
        return true;
    }

    private static void ValidateCpsHybridResetMapAnimation(
        GameObject root,
        CpsScreenDefinition definition,
        List<string> issues)
    {
        if (root == null
            || definition == null
            || !string.Equals(definition.stepId, CpsHybridResetMapStepId, StringComparison.Ordinal))
        {
            return;
        }

        Transform resetMap = FindCpsHybridDescendant(root.transform, "ResetMap");
        if (resetMap == null)
        {
            issues.Add(CpsHybridResetMapStepId + ": missing ResetMap");
            return;
        }

        CpsHybridResetMapAnimator[] animators = root.GetComponentsInChildren<CpsHybridResetMapAnimator>(true);
        if (animators.Length != 1)
        {
            issues.Add(CpsHybridResetMapStepId + ": expected exactly one reset-map animator, found " + animators.Length);
            return;
        }

        CpsHybridResetMapAnimator animator = animators[0];
        if (animator.transform != resetMap)
        {
            issues.Add(CpsHybridResetMapStepId + ": reset-map animator must be attached to ResetMap");
        }

        ValidateCpsHybridRect(animator.fallingBall, resetMap, "fallingBall", issues);
        ValidateCpsHybridRect(animator.risingBall, resetMap, "risingBall", issues);
        ValidateCpsHybridRect(animator.resetPulseTarget, resetMap, "resetPulseTarget", issues);
        ValidateCpsHybridGraphics(
            animator.fallingVisuals,
            resetMap,
            "fallingVisuals",
            issues,
            "BallBefore",
            "VelocityDown");
        ValidateCpsHybridGraphics(
            animator.guardVisuals,
            resetMap,
            "guardVisuals",
            issues,
            "Floor",
            "GuardRule");
        ValidateCpsHybridGraphics(
            animator.resetVisuals,
            resetMap,
            "resetVisuals",
            issues,
            "ResetArrow",
            "ResetArrow_Head",
            "ResetRule");
        ValidateCpsHybridGraphics(
            animator.risingVisuals,
            resetMap,
            "risingVisuals",
            issues,
            "BallAfter",
            "VelocityUp");
        ValidateCpsHybridGraphicGroupsDoNotOverlap(animator, issues);

        if (!(animator.fallEnd > 0f
            && animator.fallEnd < animator.impactEnd
            && animator.impactEnd < animator.riseEnd
            && animator.riseEnd < 1f))
        {
            issues.Add(CpsHybridResetMapStepId + ": animation timing must satisfy 0 < fallEnd < impactEnd < riseEnd < 1");
        }
        if (animator.cycleSeconds <= 0f)
        {
            issues.Add(CpsHybridResetMapStepId + ": cycleSeconds must be positive");
        }
        if (!(animator.impactOffset < animator.fallStartOffset))
        {
            issues.Add(CpsHybridResetMapStepId
                + ": ideal bounce motion must satisfy impactOffset < fallStartOffset");
        }

        float fallTravel = animator.fallStartOffset - animator.impactOffset;
        if (fallTravel <= 0f)
        {
            issues.Add(CpsHybridResetMapStepId
                + ": ideal bounce travel must be positive");
        }

        float fallDuration = animator.fallEnd;
        float riseDuration = animator.riseEnd - animator.impactEnd;
        if (!Mathf.Approximately(fallDuration, riseDuration))
        {
            issues.Add(CpsHybridResetMapStepId
                + ": ideal e = 1 fall and rise phases must have equal duration");
        }
        if (animator.resetPulseScale <= 0f)
        {
            issues.Add(CpsHybridResetMapStepId + ": resetPulseScale must visibly mark the instantaneous reset");
        }

        ValidateCpsHybridRuleLabel(
            resetMap,
            "GuardRule",
            "guard label",
            issues,
            "GUARD:",
            "h = 0",
            "v_before < 0");
        ValidateCpsHybridRuleLabel(
            resetMap,
            "ResetRule",
            "reset label",
            issues,
            "RESET:",
            "v_after",
            "-v_before",
            "e = 1");

        ValidateCpsHybridAnimationSamples(animator, issues);
    }

    private static void ValidateCpsHybridRuleLabel(
        Transform resetMap,
        string objectName,
        string labelName,
        List<string> issues,
        params string[] requiredFragments)
    {
        Transform rule = FindCpsHybridDescendant(resetMap, objectName);
        TMP_Text text = rule != null ? rule.GetComponentInChildren<TMP_Text>(true) : null;
        if (text == null)
        {
            issues.Add(CpsHybridResetMapStepId + ": missing " + labelName);
            return;
        }

        string value = text.text ?? string.Empty;
        for (int i = 0; i < requiredFragments.Length; i++)
        {
            if (!value.Contains(requiredFragments[i]))
            {
                issues.Add(CpsHybridResetMapStepId + ": " + labelName
                    + " is missing " + requiredFragments[i]);
            }
        }

        Vector2 textSize = GetReferenceSize(text.rectTransform);
        Vector2 preferred = text.GetPreferredValues(value);
        if (preferred.x > textSize.x + 2f || preferred.y > textSize.y + 2f)
        {
            issues.Add(CpsHybridResetMapStepId + ": " + labelName + " is clipped");
        }
        if (text.overflowMode == TextOverflowModes.Ellipsis)
        {
            issues.Add(CpsHybridResetMapStepId + ": " + labelName + " must not use ellipsis overflow");
        }
    }

    private static void ValidateCpsHybridAnimationSamples(
        CpsHybridResetMapAnimator animator,
        List<string> issues)
    {
        if (animator == null
            || animator.fallingBall == null
            || animator.risingBall == null
            || animator.resetPulseTarget == null)
        {
            return;
        }

        Vector2 fallingBase = animator.fallingBall.anchoredPosition;
        Vector2 risingBase = animator.risingBall.anchoredPosition;
        Vector3 fallingScale = animator.fallingBall.localScale;
        Vector3 risingScale = animator.risingBall.localScale;
        Vector3 resetScale = animator.resetPulseTarget.localScale;
        try
        {
            animator.SampleNormalizedTime(0f);
            float fallingStartY = animator.fallingBall.anchoredPosition.y;
            float risingImpactY = animator.risingBall.anchoredPosition.y;

            float guardSample = Mathf.Lerp(animator.fallEnd, animator.impactEnd, 0.14f);
            animator.SampleNormalizedTime(guardSample);
            bool guardPulsed = (animator.fallingBall.localScale - fallingScale).sqrMagnitude > 0.000001f;

            float resetSample = Mathf.Lerp(animator.fallEnd, animator.impactEnd, 0.64f);
            animator.SampleNormalizedTime(resetSample);
            bool resetPulsed = (animator.resetPulseTarget.localScale - resetScale).sqrMagnitude > 0.000001f;

            animator.SampleNormalizedTime(Mathf.Lerp(animator.impactEnd, animator.riseEnd, 0.5f));
            float risingMidY = animator.risingBall.anchoredPosition.y;

            animator.SampleNormalizedTime(animator.riseEnd);
            float risingPeakY = animator.risingBall.anchoredPosition.y;

            if (!(fallingStartY > fallingBase.y && risingImpactY < risingBase.y))
            {
                issues.Add(CpsHybridResetMapStepId + ": sampled fall does not move both state depictions toward impact");
            }
            if (!guardPulsed)
            {
                issues.Add(CpsHybridResetMapStepId + ": sampled impact phase does not visibly mark the guard");
            }
            if (!resetPulsed)
            {
                issues.Add(CpsHybridResetMapStepId + ": sampled reset phase does not pulse the reset rule");
            }
            if (risingMidY <= risingImpactY)
            {
                issues.Add(CpsHybridResetMapStepId + ": sampled post-reset state does not rebound upward");
            }

            float fallHeight = fallingStartY - fallingBase.y;
            float riseHeight = risingPeakY - risingBase.y;
            if (Mathf.Abs(fallHeight - riseHeight) > 0.01f)
            {
                issues.Add(CpsHybridResetMapStepId
                    + ": ideal e = 1 rebound peak must match the pre-impact start height");
            }

            float[] mirroredPhases = { 0.25f, 0.5f, 0.75f };
            for (int i = 0; i < mirroredPhases.Length; i++)
            {
                float phase = mirroredPhases[i];
                animator.SampleNormalizedTime(animator.fallEnd * (1f - phase));
                float fallingOffset = animator.fallingBall.anchoredPosition.y - fallingBase.y;
                animator.SampleNormalizedTime(
                    animator.impactEnd + (animator.riseEnd - animator.impactEnd) * phase);
                float risingOffset = animator.risingBall.anchoredPosition.y - risingBase.y;
                if (Mathf.Abs(fallingOffset - risingOffset) > 0.01f)
                {
                    issues.Add(CpsHybridResetMapStepId
                        + ": ideal e = 1 fall and rise trajectories are not mirrored at phase " + phase);
                    break;
                }
            }
        }
        finally
        {
            animator.RestoreVisualState();
        }

        if ((animator.fallingBall.anchoredPosition - fallingBase).sqrMagnitude > 0.000001f
            || (animator.risingBall.anchoredPosition - risingBase).sqrMagnitude > 0.000001f
            || (animator.fallingBall.localScale - fallingScale).sqrMagnitude > 0.000001f
            || (animator.risingBall.localScale - risingScale).sqrMagnitude > 0.000001f
            || (animator.resetPulseTarget.localScale - resetScale).sqrMagnitude > 0.000001f)
        {
            issues.Add(CpsHybridResetMapStepId + ": animation preview does not restore the editable base layout");
        }
    }

    private static CpsScreenDefinition FindCpsHybridResetMapDefinition()
    {
        for (int i = 0; i < CpsScreens.Length; i++)
        {
            CpsScreenDefinition definition = CpsScreens[i];
            if (definition != null
                && string.Equals(definition.stepId, CpsHybridResetMapStepId, StringComparison.Ordinal))
            {
                return definition;
            }
        }
        return null;
    }

    private static Transform FindCpsHybridDescendant(Transform root, string objectName)
    {
        if (root == null || string.IsNullOrWhiteSpace(objectName))
        {
            return null;
        }

        RectTransform[] descendants = root.GetComponentsInChildren<RectTransform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            if (string.Equals(descendants[i].name, objectName, StringComparison.Ordinal))
            {
                return descendants[i];
            }
        }
        return null;
    }

    private static Graphic[] CollectCpsHybridGraphics(Transform root, params string[] objectNames)
    {
        List<Graphic> graphics = new List<Graphic>();
        HashSet<Graphic> seen = new HashSet<Graphic>();
        for (int nameIndex = 0; nameIndex < objectNames.Length; nameIndex++)
        {
            Transform target = FindCpsHybridDescendant(root, objectNames[nameIndex]);
            if (target == null)
            {
                continue;
            }

            Graphic[] found = target.GetComponentsInChildren<Graphic>(true);
            for (int graphicIndex = 0; graphicIndex < found.Length; graphicIndex++)
            {
                Graphic graphic = found[graphicIndex];
                if (graphic != null && seen.Add(graphic))
                {
                    graphics.Add(graphic);
                }
            }
        }
        return graphics.ToArray();
    }

    private static bool AssignCpsHybridRectIfInvalid(
        ref RectTransform current,
        RectTransform recommended,
        Transform resetMap)
    {
        if (current != null && IsCpsHybridDescendant(current.transform, resetMap))
        {
            return false;
        }
        if (current == recommended)
        {
            return false;
        }

        current = recommended;
        return true;
    }

    private static bool AssignCpsHybridGraphicsIfInvalid(
        ref Graphic[] current,
        Graphic[] recommended,
        Transform resetMap)
    {
        if (!AreCpsHybridGraphicsUsable(current, resetMap))
        {
            current = recommended ?? Array.Empty<Graphic>();
            return true;
        }

        List<Graphic> merged = new List<Graphic>(current);
        HashSet<Graphic> seen = new HashSet<Graphic>(current);
        bool changed = false;
        Graphic[] expected = recommended ?? Array.Empty<Graphic>();
        for (int i = 0; i < expected.Length; i++)
        {
            Graphic graphic = expected[i];
            if (graphic != null && seen.Add(graphic))
            {
                merged.Add(graphic);
                changed = true;
            }
        }
        if (changed)
        {
            current = merged.ToArray();
        }
        return changed;
    }

    private static bool AreCpsHybridGraphicsUsable(Graphic[] graphics, Transform resetMap)
    {
        if (graphics == null || graphics.Length == 0)
        {
            return false;
        }

        HashSet<Graphic> seen = new HashSet<Graphic>();
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];
            if (graphic == null
                || !IsCpsHybridDescendant(graphic.transform, resetMap)
                || !seen.Add(graphic))
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsCpsHybridDescendant(Transform candidate, Transform root)
    {
        return candidate != null
            && root != null
            && (candidate == root || candidate.IsChildOf(root));
    }

    private static void ValidateCpsHybridRect(
        RectTransform target,
        Transform resetMap,
        string fieldName,
        List<string> issues)
    {
        if (target == null || !IsCpsHybridDescendant(target.transform, resetMap))
        {
            issues.Add(CpsHybridResetMapStepId + ": " + fieldName + " is missing or outside ResetMap");
        }
    }

    private static void ValidateCpsHybridGraphics(
        Graphic[] graphics,
        Transform resetMap,
        string fieldName,
        List<string> issues,
        params string[] expectedObjectNames)
    {
        if (!AreCpsHybridGraphicsUsable(graphics, resetMap))
        {
            issues.Add(CpsHybridResetMapStepId + ": " + fieldName + " contains missing, duplicate, or external graphics");
            return;
        }

        HashSet<Graphic> actual = new HashSet<Graphic>(graphics);
        Graphic[] expected = CollectCpsHybridGraphics(resetMap, expectedObjectNames);
        for (int i = 0; i < expected.Length; i++)
        {
            if (!actual.Contains(expected[i]))
            {
                issues.Add(CpsHybridResetMapStepId + ": " + fieldName
                    + " does not include " + expected[i].transform.name);
            }
        }
    }

    private static void ValidateCpsHybridGraphicGroupsDoNotOverlap(
        CpsHybridResetMapAnimator animator,
        List<string> issues)
    {
        Dictionary<Graphic, string> owners = new Dictionary<Graphic, string>();
        RegisterCpsHybridGraphicGroup(animator.fallingVisuals, "fallingVisuals", owners, issues);
        RegisterCpsHybridGraphicGroup(animator.guardVisuals, "guardVisuals", owners, issues);
        RegisterCpsHybridGraphicGroup(animator.resetVisuals, "resetVisuals", owners, issues);
        RegisterCpsHybridGraphicGroup(animator.risingVisuals, "risingVisuals", owners, issues);
    }

    private static void RegisterCpsHybridGraphicGroup(
        Graphic[] graphics,
        string groupName,
        Dictionary<Graphic, string> owners,
        List<string> issues)
    {
        if (graphics == null)
        {
            return;
        }

        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];
            if (graphic == null)
            {
                continue;
            }
            if (owners.TryGetValue(graphic, out string existingGroup))
            {
                issues.Add(CpsHybridResetMapStepId + ": " + graphic.transform.name
                    + " is shared by " + existingGroup + " and " + groupName);
            }
            else
            {
                owners.Add(graphic, groupName);
            }
        }
    }
}
#endif
