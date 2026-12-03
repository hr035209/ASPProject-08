

using ASPProject.Models;
using Microsoft.EntityFrameworkCore;

namespace ASPProject
{
    public class MyDBContest : DbContext
    {
        public MyDBContest(DbContextOptions<MyDBContest> options) : base(options) { }

        public DbSet<Student> Students => Set<Student>();
        public DbSet<Batch> Batches => Set<Batch>();
        public DbSet<AppUser> AppUsers => Set<AppUser>();
        public DbSet<CourseCategory> CourseCategories => Set<CourseCategory>();
        public DbSet<Course> Courses => Set<Course>();
        public DbSet<CourseActivity> CourseActivities => Set<CourseActivity>();
        public DbSet<SavedCourse> SavedCourses => Set<SavedCourse>();
        public DbSet<Teacher> Teachers => Set<Teacher>();
        public DbSet<TeacherCourse> TeacherCourses => Set<TeacherCourse>();
        public DbSet<ClassSlot> ClassSlots => Set<ClassSlot>();
        public DbSet<TeacherLeave> TeacherLeaves => Set<TeacherLeave>();
        public DbSet<TeacherReview> TeacherReviews => Set<TeacherReview>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Same email may be registered multiple times, so no unique constraint
            modelBuilder.Entity<AppUser>()
                .HasIndex(u => u.Email);

            // Students: the table already exists, the new columns are added by a migration
            modelBuilder.Entity<Student>(e =>
            {
                e.Property(s => s.Status).HasDefaultValue(StudentOptions.Active);
                e.Property(s => s.Stage).HasDefaultValue(StudentOptions.Present);
                e.Property(s => s.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
                e.HasIndex(s => s.BatchId);
                e.HasIndex(s => s.Stage);

                // A batch that still has students cannot be deleted
                e.HasOne(s => s.Batch)
                    .WithMany(b => b.Students)
                    .HasForeignKey(s => s.BatchId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Batches: a new table, named differently because an old "Batches" table exists
            modelBuilder.Entity<Batch>(e =>
            {
                e.ToTable("CatalogBatches");
                e.Property(b => b.Shift).HasDefaultValue("Morning");
                e.Property(b => b.Status).HasDefaultValue("Active");
                e.HasIndex(b => b.CourseId);
                e.HasIndex(b => b.Name).IsUnique();
            });

            // Categories: deleted ones are hidden from every normal query
            modelBuilder.Entity<CourseCategory>(e =>
            {
                e.ToTable("CatalogCategories");
                e.HasQueryFilter(c => !c.IsDeleted);

                // Names are unique among categories that are not in the Recycle bin
                e.HasIndex(c => c.Name)
                    .IsUnique()
                    .HasFilter("\"IsDeleted\" = false");
            });

            // Courses: deleted ones are hidden from every normal query
            modelBuilder.Entity<Course>(e =>
            {
                e.ToTable("CatalogCourses");
                e.HasQueryFilter(c => !c.IsDeleted);

                e.Property(c => c.Status).HasDefaultValue(CourseOptions.Active);
                e.Property(c => c.Level).HasDefaultValue("Beginner");
                e.Property(c => c.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

                // The controller moves the courses first, then deletes the category
                e.HasOne(c => c.Category)
                    .WithMany(c => c.Courses)
                    .HasForeignKey(c => c.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<CourseActivity>(e =>
            {
                e.ToTable("CatalogActivities");
                e.HasIndex(a => a.At);
            });

            modelBuilder.Entity<SavedCourse>(e =>
            {
                e.ToTable("CatalogSaved");
                e.HasKey(s => new { s.UserId, s.CourseId });
            });

            modelBuilder.Entity<Teacher>(e =>
            {
                e.ToTable("CatalogTeachers");
                e.Property(t => t.Status).HasDefaultValue(TeacherOptions.Active);
                e.Property(t => t.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
                e.HasIndex(t => t.FullName);
            });

            // Teacher <-> course. CourseId has no foreign key on purpose, because courses
            // use a Recycle bin; the controllers remove these rows when a course is deleted forever.
            modelBuilder.Entity<TeacherCourse>(e =>
            {
                e.ToTable("CatalogTeacherCourses");
                e.HasKey(x => new { x.TeacherId, x.CourseId });
                e.HasIndex(x => x.CourseId);

                e.HasOne(x => x.Teacher)
                    .WithMany(t => t.Assignments)
                    .HasForeignKey(x => x.TeacherId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Weekly classes. Removed with the teacher.
            modelBuilder.Entity<ClassSlot>(e =>
            {
                e.ToTable("CatalogClassSlots");
                e.HasIndex(s => new { s.TeacherId, s.Day });
                e.HasIndex(s => s.CourseId);

                e.HasOne(s => s.Teacher)
                    .WithMany(t => t.Slots)
                    .HasForeignKey(s => s.TeacherId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Leaves. Removed with the teacher; if the substitute is deleted, the substitute is cleared.
            modelBuilder.Entity<TeacherLeave>(e =>
            {
                e.ToTable("CatalogTeacherLeaves");
                e.Property(l => l.Status).HasDefaultValue("Pending");
                e.Property(l => l.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
                e.HasIndex(l => l.TeacherId);

                e.HasOne(l => l.Teacher)
                    .WithMany(t => t.Leaves)
                    .HasForeignKey(l => l.TeacherId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(l => l.Substitute)
                    .WithMany()
                    .HasForeignKey(l => l.SubstituteTeacherId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Reviews. One review per student, teacher and course. Removed with the teacher.
            modelBuilder.Entity<TeacherReview>(e =>
            {
                e.ToTable("CatalogTeacherReviews");
                e.Property(r => r.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
                e.HasIndex(r => r.TeacherId);
                e.HasIndex(r => new { r.UserId, r.TeacherId, r.CourseId }).IsUnique();

                e.HasOne(r => r.Teacher)
                    .WithMany(t => t.Reviews)
                    .HasForeignKey(r => r.TeacherId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}