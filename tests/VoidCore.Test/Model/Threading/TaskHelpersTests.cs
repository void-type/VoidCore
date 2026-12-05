using VoidCore.Model.Threading;
using Xunit;

namespace VoidCore.Test.Model.Threading;

public class TaskHelpersTests
{
    [Fact]
    public async Task Results_are_returned_in_the_order_the_tasks_were_given()
    {
        var slow = new TaskCompletionSource<int>();
        var all = TaskHelpers.WhenAllAggregate(slow.Task, Task.FromResult(2), Task.FromResult(3));

        slow.SetResult(1);

        int[] expected = [1, 2, 3];
        Assert.Equal(expected, await all);
    }

    [Fact]
    public async Task Sequences_are_accepted_and_enumerated_once()
    {
        var enumerations = 0;

        IEnumerable<Task<int>> Tasks()
        {
            enumerations++;
            yield return Task.FromResult(1);
            yield return Task.FromResult(2);
        }

        var results = await TaskHelpers.WhenAllAggregate(Tasks());

        Assert.Equal([1, 2], results);
        Assert.Equal(1, enumerations);
    }

    [Fact]
    public async Task Lists_and_arrays_of_tasks_are_accepted()
    {
        List<Task<int>> list = [Task.FromResult(1), Task.FromResult(2)];
        Task<int>[] array = [Task.FromResult(3)];

        int[] expectedFromList = [1, 2];
        int[] expectedFromArray = [3];

        Assert.Equal(expectedFromList, await TaskHelpers.WhenAllAggregate(list));
        Assert.Equal(expectedFromArray, await TaskHelpers.WhenAllAggregate(array));

        await TaskHelpers.WhenAllAggregate(new List<Task> { Task.CompletedTask });
    }

    [Fact]
    public async Task An_empty_set_of_tasks_completes_with_no_results()
    {
        Assert.Empty(await TaskHelpers.WhenAllAggregate(Array.Empty<Task<int>>()));
        await TaskHelpers.WhenAllAggregate(Array.Empty<Task>());
    }

    [Fact]
    public async Task Non_generic_tasks_complete_when_they_all_succeed()
    {
        await TaskHelpers.WhenAllAggregate(Task.CompletedTask, Task.Delay(1));
    }

    [Fact]
    public async Task Every_failure_is_included_where_a_plain_await_only_shows_the_first()
    {
        Task<int>[] tasks = [FailAsync<int>("first"), Task.FromResult(1), FailAsync<int>("second"), FailAsync<int>("third")];

        var plain = await Assert.ThrowsAsync<InvalidOperationException>(async () => await Task.WhenAll(tasks));
        Assert.Equal("first", plain.Message);

        var aggregate = await Assert.ThrowsAsync<AggregateException>(() => TaskHelpers.WhenAllAggregate(tasks));

        Assert.Equal(["first", "second", "third"], aggregate.InnerExceptions.Select(e => e.Message));
    }

    [Fact]
    public async Task Every_failure_of_non_generic_tasks_is_included()
    {
        var aggregate = await Assert.ThrowsAsync<AggregateException>(() =>
            TaskHelpers.WhenAllAggregate(FailAsync<int>("first"), Task.CompletedTask, FailAsync<string>("second")));

        Assert.Equal(["first", "second"], aggregate.InnerExceptions.Select(e => e.Message));
    }

    [Fact]
    public async Task A_single_failure_is_still_an_aggregate_exception()
    {
        var aggregate = await Assert.ThrowsAsync<AggregateException>(() => TaskHelpers.WhenAllAggregate(FailAsync<int>("only"), Task.FromResult(1)));

        var inner = Assert.Single(aggregate.InnerExceptions);
        Assert.IsType<InvalidOperationException>(inner);
    }

    [Fact]
    public async Task Failures_are_thrown_only_after_all_the_tasks_have_finished()
    {
        var slow = new TaskCompletionSource<int>();
        var all = TaskHelpers.WhenAllAggregate(FailAsync<int>("fast"), slow.Task);

        await Task.Delay(20);
        Assert.False(all.IsCompleted);

        slow.SetException(new ArgumentException("slow"));

        var aggregate = await Assert.ThrowsAsync<AggregateException>(() => all);
        Assert.Equal(["fast", "slow"], aggregate.InnerExceptions.Select(e => e.Message));
    }

    [Fact]
    public async Task Cancellation_without_failures_is_thrown_as_a_cancellation()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var generic = TaskHelpers.WhenAllAggregate(Task.FromResult(1), Task.FromCanceled<int>(cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => generic);
        Assert.True(generic.IsCanceled);

        var nonGeneric = TaskHelpers.WhenAllAggregate(Task.CompletedTask, Task.FromCanceled(cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => nonGeneric);
        Assert.True(nonGeneric.IsCanceled);
    }

    [Fact]
    public async Task Failures_win_over_cancellations()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var aggregate = await Assert.ThrowsAsync<AggregateException>(() =>
            TaskHelpers.WhenAllAggregate(FailAsync<int>("failed"), Task.FromCanceled<int>(cts.Token)));

        Assert.Equal(["failed"], aggregate.InnerExceptions.Select(e => e.Message));
    }

    [Fact]
    public void Null_arguments_are_rejected_when_called_instead_of_through_the_task()
    {
        Assert.Throws<ArgumentNullException>(() => { _ = TaskHelpers.WhenAllAggregate((IEnumerable<Task<int>>)null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = TaskHelpers.WhenAllAggregate((IEnumerable<Task>)null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = TaskHelpers.WhenAllAggregate((Task<int>[])null!); });
        Assert.Throws<ArgumentNullException>(() => { _ = TaskHelpers.WhenAllAggregate((Task[])null!); });

        Assert.Throws<ArgumentException>(() => { _ = TaskHelpers.WhenAllAggregate(Task.FromResult(1), null!); });
        Assert.Throws<ArgumentException>(() => { _ = TaskHelpers.WhenAllAggregate(Task.CompletedTask, null!); });
    }

    private static async Task<T> FailAsync<T>(string message)
    {
        await Task.Yield();
        throw new InvalidOperationException(message);
    }
}
