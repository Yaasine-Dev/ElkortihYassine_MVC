namespace ElkortihYassine_MVC.Services;

public interface IProgressService
{
    Task<decimal> RecalculateAsync(int enrollmentId, CancellationToken cancellationToken = default);
}
