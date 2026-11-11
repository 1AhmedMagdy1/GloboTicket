using GloboTicket.Application.Contracts.Persistence;

namespace GloboTicket.Application.Common;

internal static class UnitOfWorkTransaction
{
    public static async Task<Result<T>> ExecuteAsync<T>(
        IUnitOfWork unitOfWork,
        Func<Task<Result<T>>> operation,
        CancellationToken cancellationToken)
    {
        await unitOfWork.BeginTransactionAsync(cancellationToken);

        Result<T> result;
        try
        {
            result = await operation();
        }
        catch
        {
            await RollbackWithoutMaskingAsync(unitOfWork, cancellationToken);
            throw;
        }

        if (!result.IsSuccess)
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
            return result;
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);
            return result;
        }
        catch
        {
            await RollbackWithoutMaskingAsync(unitOfWork, cancellationToken);
            throw;
        }
    }

    private static async Task RollbackWithoutMaskingAsync(IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        try
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
        }
        catch
        {
            // Preserve the operation or commit exception; database recovery is handled by the caller.
        }
    }
}
