using System;
using System.Collections.Generic;

namespace ArcanumAscendant.Infrastructure.Lifecycle;

internal sealed class CleanupScope : IDisposable
{
    private readonly object sync = new();

    private readonly Stack<Action> actions = new();

    private bool disposed;
    private bool disposing;

    public void Add(Action cleanup)
    {
        ArgumentNullException.ThrowIfNull(cleanup);

        lock (sync)
        {
            if (disposed)
            {
                throw new ObjectDisposedException(
                    nameof(CleanupScope));
            }

            actions.Push(cleanup);
        }
    }

    public void Dispose()
    {
        Action[] pending;

        lock (sync)
        {
            if (disposing)
            {
                throw new InvalidOperationException(
                    "Cleanup is already in progress.");
            }

            disposed = true;

            if (actions.Count == 0)
            {
                return;
            }

            disposing = true;

            pending = actions.ToArray();

            actions.Clear();
        }

        var errors = new List<Exception>();
        var failed = new List<Action>();

        try
        {
            foreach (Action cleanup in pending)
            {
                try
                {
                    cleanup();
                }
                catch (Exception ex)
                {
                    failed.Add(cleanup);
                    errors.Add(ex);
                }
            }
        }
        finally
        {
            lock (sync)
            {
                // Restore failed operations in their
                // original execution order.
                for (int i = failed.Count - 1; i >= 0; i--)
                {
                    actions.Push(failed[i]);
                }

                disposing = false;
            }
        }

        if (errors.Count > 0)
        {
            throw new AggregateException(
                "One or more cleanup operations failed.",
                errors);
        }
    }
}