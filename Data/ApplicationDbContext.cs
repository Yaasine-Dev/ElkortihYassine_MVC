using ElkortihYassine_MVC.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ElkortihYassine_MVC.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Chapter> Chapters => Set<Chapter>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<LessonProgress> LessonProgresses => Set<LessonProgress>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Answer> Answers => Set<Answer>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<QuizAttemptAnswer> QuizAttemptAnswers => Set<QuizAttemptAnswer>();
    public DbSet<Certificate> Certificates => Set<Certificate>();
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(user =>
        {
            user.Property(applicationUser => applicationUser.Email).HasMaxLength(320);
            user.Property(applicationUser => applicationUser.NormalizedEmail).HasMaxLength(320);
            user.Property(applicationUser => applicationUser.UserName).HasMaxLength(320);
            user.Property(applicationUser => applicationUser.NormalizedUserName).HasMaxLength(320);
        });

        modelBuilder.Entity<Category>()
            .HasMany(category => category.Courses)
            .WithOne(course => course.Category)
            .HasForeignKey(course => course.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Course>()
            .HasMany(course => course.Chapters)
            .WithOne(chapter => chapter.Course)
            .HasForeignKey(chapter => chapter.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Chapter>()
            .HasMany(chapter => chapter.Lessons)
            .WithOne(lesson => lesson.Chapter)
            .HasForeignKey(lesson => lesson.ChapterId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Chapter>()
            .HasMany(chapter => chapter.Quizzes)
            .WithOne(quiz => quiz.Chapter)
            .HasForeignKey(quiz => quiz.ChapterId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ApplicationUser>()
            .HasMany(user => user.Enrollments)
            .WithOne(enrollment => enrollment.Student)
            .HasForeignKey(enrollment => enrollment.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Course>()
            .HasOne(course => course.Instructor)
            .WithMany(user => user.InstructedCourses)
            .HasForeignKey(course => course.InstructorId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Course>()
            .HasMany(course => course.Enrollments)
            .WithOne(enrollment => enrollment.Course)
            .HasForeignKey(enrollment => enrollment.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Enrollment>()
            .HasIndex(enrollment => new { enrollment.StudentId, enrollment.CourseId })
            .IsUnique();

        modelBuilder.Entity<Enrollment>()
            .HasMany(enrollment => enrollment.LessonProgresses)
            .WithOne(progress => progress.Enrollment)
            .HasForeignKey(progress => progress.EnrollmentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Lesson>()
            .HasMany(lesson => lesson.Progresses)
            .WithOne(progress => progress.Lesson)
            .HasForeignKey(progress => progress.LessonId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<LessonProgress>()
            .HasIndex(progress => new { progress.EnrollmentId, progress.LessonId })
            .IsUnique();

        modelBuilder.Entity<Quiz>()
            .HasIndex(quiz => quiz.ChapterId)
            .IsUnique();

        modelBuilder.Entity<Quiz>()
            .HasMany(quiz => quiz.Questions)
            .WithOne(question => question.Quiz)
            .HasForeignKey(question => question.QuizId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Question>()
            .HasMany(question => question.Answers)
            .WithOne(answer => answer.Question)
            .HasForeignKey(answer => answer.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ApplicationUser>()
            .HasMany(user => user.Reviews)
            .WithOne(review => review.Student)
            .HasForeignKey(review => review.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Course>()
            .HasMany(course => course.Reviews)
            .WithOne(review => review.Course)
            .HasForeignKey(review => review.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Review>()
            .HasIndex(review => new { review.StudentId, review.CourseId })
            .IsUnique();

        modelBuilder.Entity<ApplicationUser>()
            .HasMany(user => user.QuizAttempts)
            .WithOne(attempt => attempt.Student)
            .HasForeignKey(attempt => attempt.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Quiz>()
            .HasMany(quiz => quiz.Attempts)
            .WithOne(attempt => attempt.Quiz)
            .HasForeignKey(attempt => attempt.QuizId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<QuizAttempt>()
            .HasMany(attempt => attempt.Answers)
            .WithOne(answer => answer.Attempt)
            .HasForeignKey(answer => answer.QuizAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Answer>()
            .HasMany(answer => answer.AttemptSelections)
            .WithOne(selection => selection.Answer)
            .HasForeignKey(selection => selection.AnswerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Certificate>()
            .HasIndex(certificate => certificate.CertificateNumber)
            .IsUnique();

        modelBuilder.Entity<Certificate>()
            .HasIndex(certificate => new { certificate.StudentId, certificate.CourseId })
            .IsUnique();

        modelBuilder.Entity<ApplicationUser>()
            .HasMany(user => user.Certificates)
            .WithOne(certificate => certificate.Student)
            .HasForeignKey(certificate => certificate.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Course>()
            .HasMany(course => course.Certificates)
            .WithOne(certificate => certificate.Course)
            .HasForeignKey(certificate => certificate.CourseId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ChatConversation>()
            .HasIndex(conversation => new { conversation.UserId, conversation.CreatedAt });

        modelBuilder.Entity<ChatConversation>()
            .HasMany(conversation => conversation.Messages)
            .WithOne(message => message.Conversation)
            .HasForeignKey(message => message.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ChatMessage>()
            .Property(message => message.Role)
            .HasMaxLength(20);

        modelBuilder.Entity<ChatMessage>()
            .Property(message => message.Content)
            .HasMaxLength(4000);

        modelBuilder.Entity<ApplicationUser>()
            .HasMany<ChatConversation>()
            .WithOne()
            .HasForeignKey(conversation => conversation.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
