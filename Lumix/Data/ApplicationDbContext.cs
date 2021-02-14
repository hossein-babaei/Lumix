using Helpers;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Lumix.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext()
        {
        }

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<AdminTheme> AdminTheme { get; set; }
        public DbSet<ApplicationUser> ApplicationUser { get; set; }
        public DbSet<Blog> Blog { get; set; }
        public DbSet<BlogTag> BlogTag { get; set; }
        public DbSet<Config> Config { get; set; }
        public DbSet<ContactUs> ContactUs { get; set; }
        public DbSet<HomeCategoryBox> HomeCategoryBoxes { get; set; }
        public DbSet<HomeFeatureBox> HomeFeatureBoxes { get; set; }
        public DbSet<MainMenu> MainMenu { get; set; }
        public DbSet<MainSlider> MainSlider { get; set; }
        public DbSet<Product> Product { get; set; }
        public DbSet<ProductGallery> ProductGallery { get; set; }
        public DbSet<ProductTag> ProductTag { get; set; }
        public DbSet<ShortLink> ShortLink { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<UploadedFile> UploadedFiles { get; set; }
        public DbSet<UsersFeedback> UsersFeedback { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.HasDefaultSchema("dbo");

            modelBuilder.Entity<Config>().HasData(new Config { Id = 1, SiteName = "گروه تولیدی لومیکس", Domain = "/" });
        }

        protected override void OnConfiguring(DbContextOptionsBuilder builder)
        {
            if (!builder.IsConfigured)
            {
                builder.UseSqlServer(ConfigurationManager.AppSetting["ConnectionStrings:DefaultConnection"]);
            }

            base.OnConfiguring(builder);
        }
    }
}
