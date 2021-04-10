using Helpers;
using Jobs;
using Lumix.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Quartz;
using Quartz.Impl;
using Quartz.Spi;
using reCAPTCHA.AspNetCore;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using WebMarkupMin.AspNetCore5;

namespace Lumix
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            services.Configure<IISServerOptions>(options =>
            {
                options.MaxRequestBodySize = 52428800;
                /*options.AllowSynchronousIO = true;
                options.AuthenticationDisplayName = "Auth_displayeName";
                options.AutomaticAuthentication = false;*/
            });
            services.Configure<FormOptions>(options => { options.MultipartBodyLengthLimit = 52428800; });

            services.AddHttpClient();

            services.AddSingleton<IJobFactory, SingletonJobFactory>();
            services.AddSingleton<ISchedulerFactory, StdSchedulerFactory>();
            services.AddSingleton<KeepAliveJob>();
            services.AddSingleton(new JobSchedule(jobType: typeof(KeepAliveJob), cronExpression: "0 */3 * ? * *"));
            services.AddHostedService<QuartzHostedService>();

            services.Configure<CookieTempDataProviderOptions>(options =>
            {
                options.Cookie.IsEssential = true;
            });

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    Configuration.GetConnectionString("DefaultConnection")));

            services.AddDatabaseDeveloperPageExceptionFilter();

            services.AddIdentity<ApplicationUser, IdentityRole>(options => {
                options.Password.RequiredLength = 6;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = false;
                options.User.AllowedUserNameCharacters = "0123456789";
                options.SignIn.RequireConfirmedAccount = false;
                options.SignIn.RequireConfirmedEmail = false;
                options.SignIn.RequireConfirmedPhoneNumber = true;
                options.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultPhoneProvider;
            }).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();

            services.AddRouting(option =>
            {
                option.ConstraintMap["slugify"] = typeof(SlugifyParameterTransformer);
                option.LowercaseUrls = true;
            });

            services.AddControllersWithViews();
            services.AddRazorPages();

            services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = $"/Account/Login";
                options.LogoutPath = $"/Account/Logout";
                options.AccessDeniedPath = $"/Account/AccessDenied";
            });

            services.AddSession();
            services.AddSingleton(HtmlEncoder.Create(allowedRanges: new[] { UnicodeRanges.BasicLatin, UnicodeRanges.Arabic }));
            services.AddSingleton<ILinkTools, LinkTools>();
            services.AddRecaptcha(Configuration.GetSection("RecaptchaSettings"));
            //services.AddScoped<IEmailSender, EmailSender>();
            //services.AddScoped<SMSSender>();
            services.AddWebMarkupMin().AddHtmlMinification(a => { a.MinificationSettings.RemoveHtmlComments = true; a.MinificationSettings.MinifyEmbeddedJsCode = true; });
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }
            app.UseStatusCodePages();

            app.UseRewriter(new RewriteOptions().Add(new RedirectLowerCaseRule()));
            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseSession();
            //app.Use(async (context, next) =>
            //{
            //    if (context.Session != null)
            //    {
            //        var u = context.User;
            //        if (u.Identity.IsAuthenticated)
            //        {
            //            string userName = context.User.Identity.Name;
            //            if (context.Session.GetString("Name") == null || context.Session.GetString("Avatar") == null)
            //            {
            //                using var db = new ApplicationDbContext();
            //                var user = await db.ApplicationUser.AsNoTracking().SingleOrDefaultAsync(a => a.UserName.Equals(userName));
            //                context.Session.SetString("Name", $"{user.Firstname} {user.Lastname}");
            //                context.Session.SetString("Avatar", string.IsNullOrEmpty(user.Avatar) ? "" : user.Avatar);
            //            }
            //        }
            //        else
            //        {
            //            if (context.Session.Get("Name") != null)
            //                context.Session.Remove("Name");

            //            if (context.Session.Get("Avatar") != null)
            //                context.Session.Remove("Avatar");
            //        }
            //    }
            //    await next.Invoke();
            //});

            app.UseWebMarkupMin();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller:slugify}/{action:slugify}/{id?}",
                    defaults: new { controller = "Home", action = "Index" });
                endpoints.MapRazorPages();
            });
        }
    }
}
