using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Pure iterator validation: no scenes, save slots, PlayerPrefs, or running coroutines.</summary>
public static class TrainingReviewUnitRoutineValidation
{
    [MenuItem("Tools/Training/Validate Review Unit Cancellation")]
    private static void FromMenu() => Debug.Log(Execute());

    public static string Execute()
    {
        int checks = 0;
        var trace = new List<string>();
        using (var routine = new TrainingReviewUnitRoutine(Outer(trace, Inner(trace, OneFrame(trace)))))
        {
            Check(routine.MoveNext() && routine.Current == null, "A nested null yield consumes one frame.", ref checks);
            Check(trace.SequenceEqual(new[] { "outer start", "inner start", "leaf start" }), "Nested iterators start in order.", ref checks);
            Check(!routine.MoveNext() && routine.Succeeded, "Natural completion unwinds the whole iterator tree.", ref checks);
            Check(trace.SequenceEqual(new[] { "outer start", "inner start", "leaf start", "leaf end", "leaf finally",
                "inner end", "inner finally", "outer end", "outer finally" }), "Every natural finally runs once.", ref checks);
            int count = trace.Count;
            routine.Dispose();
            Check(!routine.MoveNext() && trace.Count == count, "Completed handles cannot resume.", ref checks);
        }

        trace.Clear();
        var wait = new DisposableWait(trace);
        var cancelled = new TrainingReviewUnitRoutine(Outer(trace, Inner(trace, wait)));
        Check(cancelled.MoveNext() && wait.Polls == 1, "CustomYieldInstruction is polled once on the first frame.", ref checks);
        Check(cancelled.MoveNext() && wait.Polls == 2, "A waiting custom yield is polled once on each later frame.", ref checks);
        cancelled.Dispose();
        Check(cancelled.IsCompleted && cancelled.IsCancelled && !cancelled.Succeeded && cancelled.Error == null,
            "Cancellation is distinct from successful completion.", ref checks);
        Check(trace.SequenceEqual(new[] { "outer start", "inner start", "wait disposed", "inner finally", "outer finally" }),
            "Cancellation disposes nested enumerators from leaf to root, without running later statements.", ref checks);
        int cancelledTraceCount = trace.Count;
        cancelled.Dispose();
        Check(!cancelled.MoveNext() && wait.Polls == 2 && trace.Count == cancelledTraceCount,
            "Repeated cancellation and stale MoveNext calls do nothing.", ref checks);

        bool ready = false;
        int polls = 0;
        trace.Clear();
        var until = new TrainingReviewUnitRoutine(Outer(trace, new WaitUntil(() => { polls++; return ready; })));
        Check(until.MoveNext() && polls == 1, "Unity WaitUntil remains an interruptible nested IEnumerator.", ref checks);
        ready = true;
        Check(!until.MoveNext() && polls == 2 && until.Succeeded,
            "When a custom wait is ready, its parent can finish in the same scheduler step.", ref checks);

        trace.Clear();
        var seconds = new WaitForSeconds(100f);
        var timed = new TrainingReviewUnitRoutine(Outer(trace, YieldObject(seconds)));
        Check(timed.MoveNext() && ReferenceEquals(timed.Current, seconds),
            "Native YieldInstruction is handed to Unity unchanged.", ref checks);
        timed.Dispose();
        Check(timed.IsCancelled && !timed.MoveNext() && trace.Last() == "outer finally",
            "A wait owned by Unity can still be cancelled by disposing the stopped child coroutine's wrapper.", ref checks);

        trace.Clear();
        int reports = 0;
        var failed = new TrainingReviewUnitRoutine(Outer(trace, ThrowAfterFrame(trace)), _ => reports++);
        Check(failed.MoveNext(), "A unit may fail after previously yielding.", ref checks);
        Check(!failed.MoveNext() && failed.Error is InvalidOperationException && failed.IsCompleted
            && !failed.IsCancelled && !failed.Succeeded && reports == 1, "Execution errors are captured and reported once.", ref checks);
        Check(trace.Contains("throw finally") && trace.Last() == "outer finally", "Failure disposes the remaining parents.", ref checks);
        failed.Dispose();
        Check(!failed.MoveNext() && reports == 1, "A failed operation cannot resume or report twice.", ref checks);

        trace.Clear();
        var failingCleanup = new ThrowingDispose(trace);
        reports = 0;
        var cleanup = new TrainingReviewUnitRoutine(Outer(trace, failingCleanup), _ => reports++);
        Check(cleanup.MoveNext(), "The cleanup-failure test reaches its waiting leaf.", ref checks);
        cleanup.Dispose();
        Check(cleanup.Error is InvalidOperationException && reports == 1 && failingCleanup.Disposals == 1
            && trace.Last() == "outer finally", "One throwing Dispose does not prevent outer finally blocks.", ref checks);
        cleanup.Dispose();
        Check(failingCleanup.Disposals == 1, "Throwing cleanup is not repeated.", ref checks);

        trace.Clear();
        var currentFailure = new TrainingReviewUnitRoutine(Outer(trace, new ThrowingCurrent()));
        Check(!currentFailure.MoveNext() && currentFailure.Error is InvalidOperationException
            && trace.Last() == "outer finally", "Current getter failures are captured and cleaned up too.", ref checks);

        var cycleLeaf = new SelfYielding();
        var cyclic = new TrainingReviewUnitRoutine(cycleLeaf);
        Check(!cyclic.MoveNext() && cyclic.Error is InvalidOperationException && cycleLeaf.Disposals == 1,
            "A self-yielding iterator fails instead of spinning or double-disposing.", ref checks);

        trace.Clear();
        var reportFailure = new TrainingReviewUnitRoutine(Outer(trace, new ThrowingCurrent()),
            _ => throw new ApplicationException("Report sink failed."));
        Check(!reportFailure.MoveNext() && reportFailure.Error is AggregateException && trace.Last() == "outer finally",
            "An error-reporting callback cannot escape or prevent cleanup.", ref checks);

        return $"Review unit cancellation: {checks} pure iterator checks passed. No scene or player data was changed.";
    }

    private static IEnumerator Outer(List<string> trace, IEnumerator child)
    {
        trace.Add("outer start");
        try { yield return child; trace.Add("outer end"); }
        finally { trace.Add("outer finally"); }
    }
    private static IEnumerator Inner(List<string> trace, IEnumerator child)
    {
        trace.Add("inner start");
        try { yield return child; trace.Add("inner end"); }
        finally { trace.Add("inner finally"); }
    }
    private static IEnumerator OneFrame(List<string> trace)
    {
        trace.Add("leaf start");
        try { yield return null; trace.Add("leaf end"); }
        finally { trace.Add("leaf finally"); }
    }
    private static IEnumerator YieldObject(object value) { yield return value; }
    private static IEnumerator ThrowAfterFrame(List<string> trace)
    {
        try { yield return null; throw new InvalidOperationException("Expected unit failure."); }
        finally { trace.Add("throw finally"); }
    }
    private sealed class DisposableWait : CustomYieldInstruction, IDisposable
    {
        private readonly List<string> trace;
        public int Polls;
        public DisposableWait(List<string> trace) { this.trace = trace; }
        public override bool keepWaiting { get { Polls++; return true; } }
        public void Dispose() => trace.Add("wait disposed");
    }
    private sealed class ThrowingDispose : IEnumerator, IDisposable
    {
        private readonly List<string> trace;
        public int Disposals;
        public ThrowingDispose(List<string> trace) { this.trace = trace; }
        public object Current => null;
        public bool MoveNext() => true;
        public void Reset() => throw new NotSupportedException();
        public void Dispose() { Disposals++; trace.Add("throwing dispose"); throw new InvalidOperationException("Expected cleanup failure."); }
    }
    private sealed class ThrowingCurrent : IEnumerator
    {
        public object Current => throw new InvalidOperationException("Expected Current failure.");
        public bool MoveNext() => true;
        public void Reset() => throw new NotSupportedException();
    }
    private sealed class SelfYielding : IEnumerator, IDisposable
    {
        public int Disposals;
        public object Current => this;
        public bool MoveNext() => true;
        public void Reset() => throw new NotSupportedException();
        public void Dispose() => Disposals++;
    }
    private static void Check(bool condition, string message, ref int checks)
    {
        if (!condition) throw new InvalidOperationException("Review unit cancellation validation failed: " + message);
        checks++;
    }
}
