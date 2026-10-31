#if UNITY_EDITOR
using System.Collections.Generic;
using Yarn.Unity;

/// <summary>
/// Editor-only manual async gates for ValidateOptionsCancellation. This component
/// is attached only to an inactive object in an unsaved PreviewScene, never a game scene.
/// It deliberately does not return when cancelled until the validation releases it.
/// </summary>
public sealed class OptionsCancellationProbe : DialoguePresenterBase
{
    public sealed class Request
    {
        public DialogueOption[] Options;
        public LineCancellationToken Token;
        public readonly YarnTaskCompletionSource<DialogueOption> Gate = new YarnTaskCompletionSource<DialogueOption>();
    }

    public readonly List<Request> Requests = new List<Request>();
    public bool DelaySelectedLine;
    public int Lines;
    public readonly YarnTaskCompletionSource LineGate = new YarnTaskCompletionSource();

    public override async YarnTask<DialogueOption> RunOptionsAsync(DialogueOption[] options, LineCancellationToken token)
    {
        var request = new Request { Options = options, Token = token };
        Requests.Add(request);
        return await request.Gate.Task;
    }

    public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        Lines++;
        if (DelaySelectedLine) await LineGate.Task;
    }

    public override YarnTask OnDialogueStartedAsync() => YarnTask.CompletedTask;
    public override YarnTask OnDialogueCompleteAsync() => YarnTask.CompletedTask;
}
#endif
