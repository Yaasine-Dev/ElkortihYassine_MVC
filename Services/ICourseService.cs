using ElkortihYassine_MVC.Models.Courses;

namespace ElkortihYassine_MVC.Services;

public interface ICourseService
{
    Task<CourseCatalogViewModel> SearchAsync(CourseCatalogQuery query, CancellationToken cancellationToken = default);
    Task<CourseDetailsViewModel?> GetPublishedDetailsAsync(int id, CancellationToken cancellationToken = default);
}
