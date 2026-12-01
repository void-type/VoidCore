using VoidCore.Model.Guards;

namespace VoidCore.Model.Threading;

/// <summary>
/// Helpers for working with tasks.
/// </summary>
public static class TaskHelpers
{
    /// <summary>
    /// Waits for all the tasks to finish, like <see cref="Task.WhenAll{TResult}(IEnumerable{Task{TResult}})"/>. Pass the tasks inline, as an
    /// array, or as any sequence. When tasks fail, awaiting the
    /// returned task throws an <see cref="AggregateException"/> with the exception of every failed task. <c>await Task.WhenAll(...)</c>
    /// rethrows only the first one, which hides the rest. If no task failed but one was canceled, the cancellation is thrown as usual.
    /// If tasks both failed and were canceled, only the failures are included.
    /// </summary>
    /// <param name="tasks">The tasks to wait for</param>
    /// <typeparam name="T">The type of the task results</typeparam>
    /// <returns>A task that completes with the results of the tasks, in the order they were given</returns>
    /// <exception cref="ArgumentNullException">The tasks are null</exception>
    /// <exception cref="ArgumentException">One of the tasks is null</exception>
    public static Task<T[]> WhenAllAggregate<T>(params IEnumerable<Task<T>> tasks)
    {
        tasks.EnsureNotNull();

        // Task.WhenAll checks for null tasks here, so bad arguments throw when called instead of through the returned task.
        return ObserveAllResults(Task.WhenAll(tasks));
    }

    /// <inheritdoc cref="WhenAllAggregate{T}(IEnumerable{Task{T}})"/>
    public static Task WhenAllAggregate(params IEnumerable<Task> tasks)
    {
        tasks.EnsureNotNull();

        return ObserveAll(Task.WhenAll(tasks));
    }

    private static async Task<T[]> ObserveAllResults<T>(Task<T[]> allTasks)
    {
        try
        {
            return await allTasks.ConfigureAwait(false);
        }
        catch when (allTasks.IsFaulted)
        {
            // Awaiting rethrows only the first exception, but the task holds all of them. A canceled task has no exception to hold, so
            // cancellation isn't caught here and surfaces as the OperationCanceledException that await threw.
            throw allTasks.Exception;
        }
    }

    private static async Task ObserveAll(Task allTasks)
    {
        try
        {
            await allTasks.ConfigureAwait(false);
        }
        catch when (allTasks.IsFaulted)
        {
            throw allTasks.Exception;
        }
    }
}
