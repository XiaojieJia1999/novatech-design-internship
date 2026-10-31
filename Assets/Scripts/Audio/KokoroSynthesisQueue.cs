using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public enum KokoroSpeechPriority { CurrentLine = 0, NextLine = 1, Room = 2 }

// Only cache misses enter this queue. An active native synthesis is not preempted.
public sealed class KokoroSynthesisQueue<T>
{
    public sealed class Ticket
    {
        internal readonly Func<Task<T>> Work;
        internal readonly CancellationToken Cancellation;
        internal readonly TaskCompletionSource<T> Completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        internal CancellationTokenRegistration Registration;
        internal volatile KokoroSpeechPriority Priority;
        public Task<T> Task => Completion.Task;
        internal Ticket(Func<Task<T>> work, KokoroSpeechPriority priority, CancellationToken cancellation)
        {
            Work = work;
            Priority = priority;
            Cancellation = cancellation;
            Registration = cancellation.Register(() => Completion.TrySetCanceled());
        }
        public void Promote() => SetPriority(KokoroSpeechPriority.CurrentLine);
        public void Demote() => SetPriority(KokoroSpeechPriority.NextLine);
        public void SetPriority(KokoroSpeechPriority priority) => Priority = priority;
    }

    private readonly object gate = new object();
    private readonly List<Ticket> pending = new List<Ticket>();
    private bool running;

    public Ticket Enqueue(Func<Task<T>> work, bool foreground, CancellationToken cancellation)
        => Enqueue(work, foreground ? KokoroSpeechPriority.CurrentLine : KokoroSpeechPriority.NextLine, cancellation);

    public Ticket Enqueue(Func<Task<T>> work, KokoroSpeechPriority priority, CancellationToken cancellation)
    {
        var ticket = new Ticket(work, priority, cancellation);
        lock (gate)
        {
            pending.Add(ticket);
            if (!running)
            {
                running = true;
                _ = Task.Run(Drain);
            }
        }
        return ticket;
    }

    public void CancelPending()
    {
        lock (gate)
        {
            foreach (Ticket ticket in pending)
            {
                ticket.Completion.TrySetCanceled();
                ticket.Registration.Dispose();
            }
            pending.Clear();
        }
    }

    private async Task Drain()
    {
        while (true)
        {
            Ticket ticket;
            lock (gate)
            {
                if (pending.Count == 0) { running = false; return; }
                int index = 0;
                for (int i = 1; i < pending.Count; i++)
                    if (!pending[i].Task.IsCompleted
                        && (pending[index].Task.IsCompleted || pending[i].Priority < pending[index].Priority)) index = i;
                ticket = pending[index];
                pending.RemoveAt(index);
            }
            try
            {
                if (ticket.Task.IsCompleted) continue;
                ticket.Cancellation.ThrowIfCancellationRequested();
                T value = await ticket.Work();
                ticket.Cancellation.ThrowIfCancellationRequested();
                ticket.Completion.TrySetResult(value);
            }
            catch (OperationCanceledException) { ticket.Completion.TrySetCanceled(); }
            catch (Exception exception) { ticket.Completion.TrySetException(exception); }
            finally { ticket.Registration.Dispose(); }
        }
    }
}
