using ElkortihYassine_MVC.Data;
using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models.Courses;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Services;

public sealed class CourseService(ApplicationDbContext dbContext) : ICourseService
{
    private const int DefaultPageSize = 9;
    private const int MaximumPageSize = 24;

    public async Task<CourseCatalogViewModel> SearchAsync(
        CourseCatalogQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var requestedPageSize = query.PageSize <= 0 ? DefaultPageSize : query.PageSize;
        var pageSize = Math.Clamp(requestedPageSize, 1, MaximumPageSize);
        var sortBy = string.Equals(query.SortBy, "rating", StringComparison.OrdinalIgnoreCase) ? "rating" : "date";
        var keyword = query.Keyword?.Trim();
        var level = query.Level?.Trim();
        var language = query.Language?.Trim();

        IQueryable<Course> courses = dbContext.Courses
            .AsNoTracking()
            .Where(course => course.IsPublished && !course.IsDeleted);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            courses = courses.Where(course => course.Title.Contains(keyword) ||
                (course.Description != null && course.Description.Contains(keyword)));
        }

        if (query.CategoryId.HasValue)
        {
            courses = courses.Where(course => course.CategoryId == query.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(level))
        {
            courses = courses.Where(course => course.Level == level);
        }

        if (!string.IsNullOrWhiteSpace(language))
        {
            courses = courses.Where(course => course.Language == language);
        }

        var totalItems = await courses.CountAsync(cancellationToken);
        var projected = courses.Select(course => new CourseListItemViewModel
        {
            Id = course.Id,
            Title = course.Title,
            Description = course.Description,
            ImageUrl = course.ImageUrl,
            Level = course.Level,
            Language = course.Language,
            Price = course.Price,
            CreatedAt = course.CreatedAt,
            CategoryName = course.Category.Name,
            InstructorName = course.Instructor == null ? null : course.Instructor.FullName,
            AverageRating = course.Reviews.Average(review => (double?)review.Rating) ?? 0,
            ReviewCount = course.Reviews.Count
        });

        projected = sortBy == "rating"
            ? projected.OrderByDescending(course => course.AverageRating).ThenByDescending(course => course.CreatedAt)
            : projected.OrderByDescending(course => course.CreatedAt);

        var pageCount = (int)Math.Ceiling(totalItems / (double)pageSize);
        var coursesOnPage = await projected
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var categories = await dbContext.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);
        var levels = await dbContext.Courses
            .AsNoTracking()
            .Where(course => course.IsPublished && !course.IsDeleted)
            .Select(course => course.Level)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync(cancellationToken);
        var languages = await dbContext.Courses
            .AsNoTracking()
            .Where(course => course.IsPublished && !course.IsDeleted)
            .Select(course => course.Language)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync(cancellationToken);

        return new CourseCatalogViewModel
        {
            Courses = coursesOnPage,
            Categories = categories,
            Levels = levels,
            Languages = languages,
            Query = new CourseCatalogQuery
            {
                Keyword = keyword,
                CategoryId = query.CategoryId,
                Level = level,
                Language = language,
                SortBy = sortBy,
                Page = page,
                PageSize = pageSize
            },
            TotalItems = totalItems,
            TotalPages = pageCount
        };
    }

    public async Task<CourseDetailsViewModel?> GetPublishedDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses
            .AsNoTracking()
            .AsSplitQuery()
            .Where(item => item.Id == id && item.IsPublished && !item.IsDeleted)
            .Include(item => item.Category)
            .Include(item => item.Instructor)
            .Include(item => item.Chapters.OrderBy(chapter => chapter.Order))
                .ThenInclude(chapter => chapter.Lessons.OrderBy(lesson => lesson.Order))
            .Include(item => item.Reviews.OrderByDescending(review => review.CreatedAt))
                .ThenInclude(review => review.Student)
            .FirstOrDefaultAsync(cancellationToken);

        if (course is null)
        {
            return null;
        }

        var ratings = course.Reviews.Select(review => review.Rating).ToArray();
        return new CourseDetailsViewModel
        {
            Course = course,
            AverageRating = ratings.Length == 0 ? 0 : ratings.Average(),
            ReviewCount = ratings.Length
        };
    }
}
