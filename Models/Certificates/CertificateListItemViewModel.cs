namespace ElkortihYassine_MVC.Models.Certificates;

public sealed class CertificateListItemViewModel
{
    public int CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public decimal ProgressPercent { get; init; }
    public bool CanRequestCertificate { get; init; }
    public bool HasCertificate { get; init; }
    public int? CertificateId { get; init; }
    public string? CertificateNumber { get; init; }
    public DateTime? IssuedAt { get; init; }
}
