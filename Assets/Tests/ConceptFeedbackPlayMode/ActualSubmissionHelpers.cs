#if UNITY_EDITOR
// Temporary Play Mode harness helpers. These only manipulate answers through the
// same game handlers as the UI, then invoke the real Submit button. Never sets a
// MiniGameResult, attempts, state, score, IsFinished, or a coordinator checkpoint.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public static class ActualSubmissionHelpers
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    public static string Submit(MonoBehaviour controller, bool correct)
    {
        if (!Application.isPlaying || controller == null || !controller.isActiveAndEnabled)
            throw new InvalidOperationException("A live, active gameplay controller is required.");
        MiniGameResult result = Read<MiniGameResult>(controller, "result");
        if (result == null || !result.CanAttempt()) throw new InvalidOperationException("Task has no available attempt.");
        int previousAttempts = result.attempts;
        Button submit;
        if (controller is HotspotMinigameController hotspot)
        {
            AnswerHotspot(hotspot, correct);
            submit = hotspot.submitButton;
        }
        else if (controller is SequenceMinigameController sequence)
        {
            AnswerSequence(sequence, correct);
            submit = sequence.submitButton;
        }
        else if (controller is AssemblyMinigameController assembly)
        {
            AnswerAssembly(assembly, correct);
            submit = assembly.submitButton;
        }
        else throw new ArgumentException("Expected hotspot, sequence or assembly controller.");
        if (submit == null || !submit.gameObject.activeInHierarchy || !submit.interactable)
            throw new InvalidOperationException("The real Submit button is not ready.");
        submit.onClick.Invoke();
        if (result.attempts != previousAttempts + 1)
            throw new InvalidOperationException("The real Submit handler did not record exactly one attempt.");
        return controller.GetType().Name + ": attempts=" + result.attempts + ", state=" + result.state;
    }

    private static void AnswerHotspot(HotspotMinigameController controller, bool correct)
    {
        var cards = Read<List<HotspotObject>>(controller, "dataFunctionCards");
        var rows = Read<List<HotspotSystemFunctionRowView>>(controller, "systemRows");
        var answers = Read<Dictionary<string, string>>(controller, "selectedDataFunctionBySystemFunction");
        if (!correct && rows.Any(row => !answers.ContainsKey(row.SystemFunction.functionId))) return;
        if (!correct)
        {
            foreach (var row in rows)
            {
                var wrong = cards.FirstOrDefault(card => card.FunctionId != row.SystemFunction.correctDataFunctionId);
                if (wrong == null) continue;
                Invoke(controller, "OnDataFunctionDropped", wrong, row);
                return;
            }
            throw new InvalidOperationException("No selectable wrong match; use a fresh, unanswered task for this failure case.");
        }
        foreach (var row in rows)
            Invoke(controller, "OnDataFunctionDropped",
                cards.Single(card => card.FunctionId == row.SystemFunction.correctDataFunctionId), row);
    }

    private static void AnswerSequence(SequenceMinigameController controller, bool correct)
    {
        var cards = Read<List<SequenceCardView>>(controller, "cardViews");
        for (int targetIndex = 0; targetIndex < cards.Count; targetIndex++)
        {
            var card = cards.Single(view => view.Data.correctIndex == targetIndex);
            controller.MoveCard(card, targetIndex - cards.IndexOf(card));
        }
        if (!correct)
        {
            if (cards.Count < 2) throw new InvalidOperationException("A sequence needs at least two cards to answer incorrectly.");
            controller.MoveCard(cards[0], 1);
        }
    }

    private static void AnswerAssembly(AssemblyMinigameController controller, bool correct)
    {
        var task = Read<AssemblyTaskData>(controller, "taskData");
        var placed = Read<Dictionary<string, AssemblyModuleView>>(controller, "placedModules");
        if (!correct)
        {
            var required = task.modules.First(module => module.isRequired);
            if (placed.ContainsKey(required.moduleId)) controller.RemoveModule(required.moduleId);
            return;
        }
        foreach (var module in task.modules.Where(module => !module.isRequired))
            if (placed.ContainsKey(module.moduleId)) controller.RemoveModule(module.moduleId);
        controller.clearConnectionsButton.onClick.Invoke();
        foreach (var module in task.modules.Where(module => module.isRequired))
            if (!placed.ContainsKey(module.moduleId))
                controller.modulePalette.Find(module.moduleId + "_PaletteButton").GetComponent<Button>().onClick.Invoke();
        var ports = controller.workspace.GetComponentsInChildren<AssemblyPortView>();
        foreach (var edge in task.requiredEdges)
        {
            var output = ports.Single(port => port.IsOutput && port.ModuleId == edge.fromModuleId && port.PortId == edge.fromPortId);
            var input = ports.Single(port => !port.IsOutput && port.ModuleId == edge.toModuleId && port.PortId == edge.toPortId);
            output.GetComponent<Button>().onClick.Invoke();
            input.GetComponent<Button>().onClick.Invoke();
        }
    }

    private static T Read<T>(object target, string field)
        => (T)target.GetType().GetField(field, PrivateInstance).GetValue(target);

    private static void Invoke(object target, string method, params object[] arguments)
        => target.GetType().GetMethod(method, PrivateInstance).Invoke(target, arguments);
}

#endif
