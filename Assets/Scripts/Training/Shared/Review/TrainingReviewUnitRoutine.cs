using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the complete IEnumerator tree for one practice unit. Start this wrapper as a separate
/// Unity coroutine; stop that coroutine before disposing the wrapper to cancel the unit.
/// Nested routines must be yielded directly, without calling StartCoroutine.
/// </summary>
public sealed class TrainingReviewUnitRoutine : IEnumerator, IDisposable
{
    private readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
    private readonly Action<Exception> reportError;
    private object current;

    /// <summary>True after natural completion, cancellation, or an error.</summary>
    public bool IsCompleted { get; private set; }
    public bool IsCancelled { get; private set; }
    public bool Succeeded => IsCompleted && !IsCancelled && Error == null;
    public Exception Error { get; private set; }
    public object Current => current;

    /// <param name="onError">
    /// Optional error reporter, invoked once after all owned iterators have been disposed.
    /// If omitted, inspect Error; this class does not write to the Unity console itself.
    /// </param>
    public TrainingReviewUnitRoutine(IEnumerator routine, Action<Exception> onError = null)
    {
        if (routine == null) throw new ArgumentNullException(nameof(routine));
        stack.Push(routine);
        reportError = onError;
    }

    public bool MoveNext()
    {
        if (IsCompleted) return false;
        current = null;
        try
        {
            while (stack.Count > 0)
            {
                IEnumerator iterator = stack.Peek();
                bool hasNext = iterator.MoveNext();
                // A predicate or callback may have synchronously cancelled this operation.
                if (IsCompleted) return false;
                if (!hasNext)
                {
                    stack.Pop();
                    (iterator as IDisposable)?.Dispose();
                    if (IsCompleted) return false;
                    continue;
                }

                object yielded = iterator.Current;
                if (IsCompleted) return false;
                if (yielded is Coroutine)
                    throw new InvalidOperationException(
                        "A targeted-review unit yielded an opaque Coroutine. Yield the nested IEnumerator directly; "
                        + "StartCoroutine creates work outside this unit's cancellation scope.");

                if (yielded is IEnumerator nested)
                {
                    if (ReferenceEquals(nested, this) || ContainsReference(nested))
                        throw new InvalidOperationException("A targeted-review iterator yielded an active ancestor or itself.");
                    stack.Push(nested);
                    continue;
                }

                // Includes null (one frame), YieldInstruction such as WaitForSeconds, and AsyncOperation.
                // Unity owns their waiting semantics. The independently running parent can still cancel us.
                // CustomYieldInstruction implements IEnumerator and is flattened above, so a waiting
                // predicate is evaluated once per frame rather than spun on in this loop.
                current = yielded;
                return true;
            }
            Finish(false, null);
        }
        catch (Exception error)
        {
            Finish(false, error);
        }
        return false;
    }

    /// <summary>Cancellation is idempotent and permanently prevents further MoveNext execution.</summary>
    public void Dispose()
    {
        if (!IsCompleted) Finish(true, null);
    }

    public void Reset() => throw new NotSupportedException("A practice unit cannot be restarted. Create a new routine.");

    private bool ContainsReference(IEnumerator iterator)
    {
        foreach (IEnumerator active in stack)
            if (ReferenceEquals(active, iterator)) return true;
        return false;
    }

    private void Finish(bool cancelled, Exception initialError)
    {
        if (IsCompleted) return;
        // Mark terminated before finally blocks execute, including any reentrant callbacks.
        IsCompleted = true;
        IsCancelled = cancelled;
        current = null;
        List<Exception> errors = initialError == null ? null : new List<Exception> { initialError };
        while (stack.Count > 0)
        {
            IEnumerator iterator = stack.Pop();
            try { (iterator as IDisposable)?.Dispose(); }
            catch (Exception error)
            {
                errors ??= new List<Exception>();
                errors.Add(error);
            }
        }

        if (errors == null || errors.Count == 0) return;
        Error = errors.Count == 1 ? errors[0] : new AggregateException("Practice unit execution or cleanup failed.", errors);
        if (reportError == null) return;
        try { reportError(Error); }
        catch (Exception reportingError)
        {
            // Reporting failure cannot undo cleanup or escape into Unity's coroutine scheduler.
            Error = new AggregateException("Practice unit error reporting failed.", Error, reportingError);
        }
    }
}
