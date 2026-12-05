using Microsoft.EntityFrameworkCore;
using System.Runtime.CompilerServices;
using VoidCore.Model.Data;
using VoidCore.Model.Functional;
using VoidCore.Model.Responses.Collections;
using VoidCore.Model.Text;

namespace VoidCore.EntityFramework;

/// <summary>
/// A generic read-only repository. Optimized for Entity Framework Contexts.
/// Adapted from https://github.com/dotnet-architecture/eShopOnWeb
/// Queries track the entities they return, as DbContext queries do by default, so the entities can be changed and passed to an
/// update. To skip change tracking for a read-only query, override <see cref="GetBaseQuery"/> to return <c>Context.Set&lt;T&gt;().AsNoTracking()</c>,
/// or use a separate repository for reads.
/// </summary>
/// <typeparam name="T">The type of entity stored in the repository</typeparam>
public class EfReadOnlyRepository<T> : IReadOnlyRepository<T> where T : class
{
    private readonly string _repoTypeName;

    /// <summary>
    /// The inner DbContext
    /// </summary>
    protected DbContext Context { get; }

    /// <summary>
    /// Construct a new repository.
    /// </summary>
    /// <param name="context">The DbContext</param>
    public EfReadOnlyRepository(DbContext context)
    {
        Context = context;
        _repoTypeName = GetType().GetFriendlyTypeName();
    }

    /// <inheritdoc/>
    public virtual Task<int> Count(IQuerySpecification<T> specification, CancellationToken cancellationToken)
    {
        return GetBaseQuery()
            .TagWith(GetTag(specification))
            .ApplyEfSpecification(specification, countAll: true)
            .CountAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public virtual async Task<Maybe<T>> Get(IQuerySpecification<T> specification, CancellationToken cancellationToken)
    {
        return await GetBaseQuery()
            .TagWith(GetTag(specification))
            .ApplyEfSpecification(specification)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public virtual async Task<IReadOnlyList<T>> List(IQuerySpecification<T> specification, CancellationToken cancellationToken)
    {
        return await GetBaseQuery()
            .TagWith(GetTag(specification))
            .ApplyEfSpecification(specification)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public virtual async Task<IItemSet<T>> ListPage(IQuerySpecification<T> specification, CancellationToken cancellationToken)
    {
        var items = await GetBaseQuery()
            .TagWith(GetTag(specification))
            .ApplyEfSpecification(specification)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        // Without paging the items are the whole set, so there's no need to ask the database for a count.
        if (!specification.PaginationOptions.IsPagingEnabled)
        {
            return items.ToItemSet(specification.PaginationOptions, items.Count);
        }

        var totalCount = await GetBaseQuery()
            .TagWith(GetTag(specification))
            .ApplyEfSpecification(specification, countAll: true)
            .CountAsync(cancellationToken)
            .ConfigureAwait(false);

        return items.ToItemSet(specification.PaginationOptions, totalCount);
    }

    /// <inheritdoc/>
    public virtual async Task<IReadOnlyList<T>> ListAll(CancellationToken cancellationToken)
    {
        return await GetBaseQuery()
            .TagWith(GetTag())
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Get the base queryable set.
    /// </summary>
    protected virtual IQueryable<T> GetBaseQuery() => Context.Set<T>();

    private string GetTag(IQuerySpecification<T>? specification = null, [CallerMemberName] string methodName = "unknown")
    {
        var specName = specification != null ?
            $"({specification.GetType().GetFriendlyTypeName()})" :
            string.Empty;

        return $"EF query called from: {_repoTypeName}.{methodName}{specName}";
    }
}
