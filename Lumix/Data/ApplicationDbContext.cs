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
        public DbSet<Banner> Banner { get; set; }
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

            modelBuilder.Entity<HomeCategoryBox>().HasData(new HomeCategoryBox[]
            {
                new HomeCategoryBox { Id = 1, Href = "#", Sort = 1, Title = "دسته اول", BigPicture = "1.jpg", SmallPicture = "1-xs.jpg" },
                new HomeCategoryBox { Id = 2, Href = "#", Sort = 2, Title = "دسته دوم", BigPicture = "2.jpg", SmallPicture = "2-xs.jpg" },
                new HomeCategoryBox { Id = 3, Href = "#", Sort = 3, Title = "دسته سوم", BigPicture = "3.jpg", SmallPicture = "3-xs.jpg" },
                new HomeCategoryBox { Id = 4, Href = "#", Sort = 4, Title = "دسته چهارم", BigPicture = "4.jpg", SmallPicture = "4-xs.jpg" },
                new HomeCategoryBox { Id = 5, Href = "#", Sort = 5, Title = "دسته پنجم", BigPicture = "5.jpg", SmallPicture = "5-xs.jpg" }
            });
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
