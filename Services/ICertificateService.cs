using ElkortihYassine_MVC.Entities;

namespace ElkortihYassine_MVC.Services;

public interface ICertificateService
{
    Task<Certificate?> IssueAsync(string studentId, int courseId, CancellationToken cancellationToken = default);
    Task<byte[]?> GeneratePdfAsync(int certificateId, string studentId, CancellationToken cancellationToken = default);
}
