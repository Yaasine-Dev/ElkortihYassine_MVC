using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Data;

public sealed class DbSeeder(
    ApplicationDbContext dbContext,
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager,
    IConfiguration configuration)
{
    public async Task SeedAsync(bool seedDevelopmentUsers, CancellationToken cancellationToken = default)
    {
        foreach (var role in new[] { UserRoles.Admin, UserRoles.Instructor, UserRoles.Student })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                EnsureSucceeded(result, $"La création du rôle {role} a échoué.");
            }
        }

        foreach (var categoryName in new[] { "Développement web", "Programmation", "Design", "Marketing", "Bureautique" })
        {
            if (!await dbContext.Categories.AnyAsync(category => category.Name == categoryName, cancellationToken))
            {
                dbContext.Categories.Add(new Category { Name = categoryName });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (!seedDevelopmentUsers)
        {
            return;
        }

        await SeedUserAsync("Admin", UserRoles.Admin, "Administrateur de démonstration", cancellationToken);
        await SeedUserAsync("Instructor", UserRoles.Instructor, "Formateur de démonstration", cancellationToken);
        await SeedUserAsync("Student", UserRoles.Student, "Apprenant de démonstration", cancellationToken);
        await SeedDemoLearningDataAsync(cancellationToken);
    }

    private async Task SeedDemoLearningDataAsync(CancellationToken cancellationToken)
    {
        var instructorEmail = configuration["SeedUsers:Instructor:Email"]!;
        var studentEmail = configuration["SeedUsers:Student:Email"]!;
        var instructor = await userManager.FindByEmailAsync(instructorEmail)
            ?? throw new InvalidOperationException("Le formateur de démonstration n’a pas été créé.");
        var student = await userManager.FindByEmailAsync(studentEmail)
            ?? throw new InvalidOperationException("L’apprenant de démonstration n’a pas été créé.");
        var categories = await dbContext.Categories
            .AsNoTracking()
            .ToDictionaryAsync(category => category.Name, cancellationToken);

        var demoCourses = new[]
        {
            new { Title = "Créer un site web avec HTML et CSS", Category = "Développement web", Level = "Débutant", Description = "Apprenez à structurer et mettre en forme des pages web accessibles et adaptatives." },
            new { Title = "JavaScript moderne, des bases aux interfaces", Category = "Programmation", Level = "Intermédiaire", Description = "Maîtrisez les fonctions, les modules, les promesses et les bases d’une interface interactive." },
            new { Title = "Concevoir une identité visuelle cohérente", Category = "Design", Level = "Débutant", Description = "Découvrez les principes de composition, de couleur et de typographie pour une marque." },
            new { Title = "Lancer une stratégie de contenu numérique", Category = "Marketing", Level = "Intermédiaire", Description = "Planifiez un calendrier éditorial et mesurez les résultats de vos contenus." },
            new { Title = "Excel : organiser et analyser ses données", Category = "Bureautique", Level = "Débutant", Description = "Utilisez les tableaux, les formules et les graphiques pour mieux exploiter vos données." },
            new { Title = "Développer une API avec ASP.NET Core", Category = "Développement web", Level = "Avancé", Description = "Construisez une API structurée avec validation, injection de dépendances et persistance." },
            new { Title = "Python pour automatiser les tâches du quotidien", Category = "Programmation", Level = "Débutant", Description = "Écrivez des scripts fiables pour traiter des fichiers et automatiser des opérations répétitives." },
            new { Title = "Les fondamentaux de l’expérience utilisateur", Category = "Design", Level = "Intermédiaire", Description = "Analysez les besoins, créez des parcours et évaluez la facilité d’utilisation d’un produit." },
            new { Title = "Référencement naturel : méthode et pratique", Category = "Marketing", Level = "Intermédiaire", Description = "Travaillez les intentions de recherche, la structure des pages et le suivi des performances." },
            new { Title = "Présentations professionnelles avec PowerPoint", Category = "Bureautique", Level = "Débutant", Description = "Préparez des présentations lisibles, structurées et adaptées à votre public." }
        };

        var existingTitles = await dbContext.Courses
            .AsNoTracking()
            .Where(course => course.InstructorId == instructor.Id)
            .Select(course => course.Title)
            .ToHashSetAsync(cancellationToken);
        var demoTitles = demoCourses.Select(demo => demo.Title).ToArray();

        for (var index = 0; index < demoCourses.Length; index++)
        {
            var demo = demoCourses[index];
            if (existingTitles.Contains(demo.Title))
            {
                continue;
            }

            var course = new Course
            {
                Title = demo.Title,
                Description = demo.Description,
                Level = demo.Level,
                Language = "Français",
                Price = 0,
                IsPublished = true,
                CreatedAt = DateTime.UtcNow.AddDays(-index * 3),
                CategoryId = categories[demo.Category].Id,
                InstructorId = instructor.Id
            };

            for (var chapterIndex = 1; chapterIndex <= 2; chapterIndex++)
            {
                var chapter = new Chapter
                {
                    Title = chapterIndex == 1 ? "Découvrir les fondamentaux" : "Mettre en pratique",
                    Order = chapterIndex
                };
                chapter.Lessons.Add(new Lesson
                {
                    Title = chapterIndex == 1 ? "Les notions essentielles" : "Construire son premier projet",
                    Type = "Text",
                    Content = $"Dans cette leçon, vous découvrez les notions essentielles de la formation « {demo.Title} ». Prenez le temps de suivre les étapes et de mettre en pratique chaque idée dans un petit exercice.",
                    Duration = 12,
                    Order = 1
                });
                chapter.Lessons.Add(new Lesson
                {
                    Title = chapterIndex == 1 ? "Préparer son environnement" : "Vérifier et améliorer son travail",
                    Type = "Text",
                    Content = "Préparez votre espace de travail, appliquez les concepts vus dans le chapitre et vérifiez le résultat à l’aide d’une courte liste de contrôle.",
                    Duration = 15,
                    Order = 2
                });
                chapter.Quizzes.Add(CreateDemoQuiz(chapterIndex));
                course.Chapters.Add(chapter);
            }

            dbContext.Courses.Add(course);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var studentCourseIds = await dbContext.Enrollments
            .Where(enrollment => enrollment.StudentId == student.Id)
            .Select(enrollment => enrollment.CourseId)
            .ToHashSetAsync(cancellationToken);
        var demoCourseIds = await dbContext.Courses
            .AsNoTracking()
            .Where(course => course.InstructorId == instructor.Id && demoTitles.Contains(course.Title))
            .OrderBy(course => course.Title)
            .Select(course => course.Id)
            .Take(4)
            .ToListAsync(cancellationToken);

        for (var index = 0; index < demoCourseIds.Count; index++)
        {
            var courseId = demoCourseIds[index];
            if (studentCourseIds.Add(courseId))
            {
                dbContext.Enrollments.Add(new Enrollment
                {
                    StudentId = student.Id,
                    CourseId = courseId,
                    EnrolledAt = DateTime.UtcNow.AddDays(-(index + 7)),
                    ProgressPercent = 0
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static Quiz CreateDemoQuiz(int chapterOrder)
    {
        var quiz = new Quiz
        {
            Title = chapterOrder == 1 ? "Vérifier les fondamentaux" : "Valider la mise en pratique",
            PassScore = 60
        };
        quiz.Questions.Add(new Question
        {
            Text = "Quelle est la meilleure façon d’apprendre une nouvelle notion ?",
            Points = 10,
            Answers = new List<Answer>
            {
                new() { Text = "La mettre en pratique avec un exercice", IsCorrect = true },
                new() { Text = "Ignorer les exemples et passer à la suite", IsCorrect = false }
            }
        });
        quiz.Questions.Add(new Question
        {
            Text = "Quelles étapes aident à progresser durablement ?",
            Points = 10,
            AllowMultipleAnswers = true,
            Answers = new List<Answer>
            {
                new() { Text = "Découper le travail en étapes", IsCorrect = true },
                new() { Text = "Vérifier le résultat obtenu", IsCorrect = true },
                new() { Text = "Ne jamais revenir sur ses erreurs", IsCorrect = false }
            }
        });
        return quiz;
    }

    private async Task SeedUserAsync(string key, string role, string fullName, CancellationToken cancellationToken)
    {
        var email = configuration[$"SeedUsers:{key}:Email"];
        var password = configuration[$"SeedUsers:{key}:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                $"La configuration SeedUsers:{key}:Email et SeedUsers:{key}:Password est obligatoire. " +
                "Configurez les mots de passe avec User Secrets ou des variables d’environnement.");
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(user, password);
            EnsureSucceeded(createResult, $"La création du compte de démonstration {key} a échoué.");
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            EnsureSucceeded(roleResult, $"L’attribution du rôle {role} au compte {key} a échoué.");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"{message} {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }
}
