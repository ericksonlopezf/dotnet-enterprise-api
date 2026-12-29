// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using EricksonLopez.Transaction;

namespace EricksonLopez.EnterpriseApi.Showcase;

/// <summary>
/// Provides a zero-dependency in-memory transaction coordinator for showcase execution.
/// </summary>
public sealed class InMemoryTransactionManager : ITransactionManager
{
    private readonly AsyncLocal<ITransactionContext?> _currentContext = new();

    /// <inheritdoc/>
    public ITransactionContext? CurrentContext => _currentContext.Value;

    /// <inheritdoc/>
    public Task<ITransaction> BeginAsync(
        TransactionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var context = new InMemoryTransactionContext(Guid.NewGuid());
        _currentContext.Value = context;
        var tx = new InMemoryTransaction(context, () => _currentContext.Value = null);
        return Task.FromResult<ITransaction>(tx);
    }

    /// <inheritdoc/>
    public async Task ExecuteAsync(
        Func<ITransactionContext, Task> operation,
        TransactionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        await using var tx = await BeginAsync(options, cancellationToken);
        await operation(tx.Context);
        await tx.CommitAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task ExecuteAsync(
        Func<Task> operation,
        TransactionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        await using var tx = await BeginAsync(options, cancellationToken);
        await operation();
        await tx.CommitAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<TResult> ExecuteAsync<TResult>(
        Func<ITransactionContext, Task<TResult>> operation,
        TransactionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        await using var tx = await BeginAsync(options, cancellationToken);
        var result = await operation(tx.Context);
        await tx.CommitAsync(cancellationToken);
        return result;
    }

    /// <inheritdoc/>
    public async Task<TResult> ExecuteAsync<TResult>(
        Func<Task<TResult>> operation,
        TransactionOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        await using var tx = await BeginAsync(options, cancellationToken);
        var result = await operation();
        await tx.CommitAsync(cancellationToken);
        return result;
    }

    private sealed class InMemoryTransaction(InMemoryTransactionContext context, Action onDispose) : ITransaction
    {
        public Guid TransactionId { get; } = context.TransactionId;
        public ITransactionContext Context { get; } = context;
        public TransactionState State { get; private set; } = TransactionState.Active;

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            State = TransactionState.Committed;
            return Task.CompletedTask;
        }

        public Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            State = TransactionState.RolledBack;
            return Task.CompletedTask;
        }

        public Task<ISavepoint> CreateSavepointAsync(string name, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<ISavepoint>(new InMemorySavepoint(name));
        }

        public ValueTask DisposeAsync()
        {
            if (State == TransactionState.Active)
            {
                State = TransactionState.RolledBack;
            }
            onDispose();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class InMemoryTransactionContext(Guid txId) : ITransactionContext
    {
        private readonly List<ITransactionEnlistment> _enlistments = new();

        public Guid TransactionId { get; } = txId;
        public DbConnection Connection => throw new NotSupportedException("In-memory transaction has no raw DbConnection.");
        public DbTransaction Transaction => throw new NotSupportedException("In-memory transaction has no raw DbTransaction.");
        public TransactionState State { get; private set; } = TransactionState.Active;
        public TransactionIsolationLevel IsolationLevel => TransactionIsolationLevel.ReadCommitted;
        public CancellationToken CancellationToken => CancellationToken.None;
        public IReadOnlyList<ITransactionEnlistment> Enlistments => _enlistments;
        public bool IsRollbackOnly { get; private set; }

        public Task<ISavepoint> CreateSavepointAsync(string name, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<ISavepoint>(new InMemorySavepoint(name));
        }

        public void Enlist(ITransactionEnlistment enlistment)
        {
            ArgumentNullException.ThrowIfNull(enlistment);
            _enlistments.Add(enlistment);
        }

        public void SetRollbackOnly(string reason)
        {
            IsRollbackOnly = true;
        }

        public ValueTask DisposeAsync()
        {
            State = TransactionState.Disposed;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class InMemorySavepoint(string name) : ISavepoint
    {
        public string Name { get; } = name;
        public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task ReleaseAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
