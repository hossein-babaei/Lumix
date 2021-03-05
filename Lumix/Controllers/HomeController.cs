using Helpers;
using Lumix.Data;
using Lumix.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using reCAPTCHA.AspNetCore;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using X.PagedList;

namespace Lumix.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly IRecaptchaService _recaptcha;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, IRecaptchaService recaptcha, ILogger<HomeController> logger)
        {
            db = context;
            _recaptcha = recaptcha;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var config = await db.Config.AsNoTracking().Select(a => new { a.HomeTitle, a.HomeMetaDesc, a.Domain }).FirstAsync();

            return View(new HomeVM
            {
                Domain = string.IsNullOrWhiteSpace(config.Domain) ? ConfigurationManager.AppSetting["Config:Domain"] : config.Domain,
                Title = config.HomeTitle,
                Description = config.HomeMetaDesc,
                Posts = await db.Blog.AsNoTracking().OrderByDescending(a => a.Date).Take(6).ToListAsync(),
                Feedbacks = await db.UsersFeedback.AsNoTracking().OrderBy(a => a.Sort).ToListAsync(),
                Slides = await db.MainSlider.AsNoTracking().Where(a => a.Date.AddDays(a.Expire.Value) > DateTime.Now).OrderBy(a => a.Sort).ToListAsync(),
                HomeCategoryBoxes = await db.HomeCategoryBoxes.AsNoTracking().OrderBy(a => a.Sort).ToListAsync(),
                HomeFeatureBoxes = await db.HomeFeatureBoxes.AsNoTracking().OrderBy(a => a.Sort).ToListAsync(),
                PopularProducts = await db.Product.AsNoTracking().OrderByDescending(a => a.Clicks).Select(a => new ProductShowcaseVM
                {
                    Code = a.Code,
                    Id = a.Id,
                    Picture = a.Picture,
                    Stock = a.Stock,
                    Title = a.Title
                }).Where(a => a.Stock).Take(8).ToListAsync(),
                SpecialProducts = await db.Product.AsNoTracking().Where(a => a.Stock && a.IsSpecial).OrderByDescending(a => a.Title).Select(a => new ProductShowcaseVM
                {
                    Code = a.Code,
                    Id = a.Id,
                    Picture = a.Picture,
                    Stock = a.Stock,
                    Title = a.Title
                }).Take(8).ToListAsync()
            });
        }

        [HttpGet("/contact")]
        public async Task<IActionResult> ContactUs()
        {
            ViewData["Config"] = await db.Config.AsNoTracking().Select(a => new ContactUsVM
            {
                Description = a.ContactMetaDesc,
                Domain = string.IsNullOrWhiteSpace(a.Domain) ? ConfigurationManager.AppSetting["Config:Domain"] : a.Domain,
                MapUrl = string.IsNullOrWhiteSpace(a.MapUrl) ? ConfigurationManager.AppSetting["Config:MapUrl"] : a.MapUrl,
                PageContent = a.ContactContent,
                Title = string.IsNullOrWhiteSpace(a.ContactTitle) ? "تماس با ما" : a.ContactTitle
            }).FirstAsync();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken()]
        public async Task<IActionResult> SaveContactMessage(ContactUs c)
        {
            var recaptcha = await _recaptcha.Validate(Request);
            if (recaptcha.success)
            {
                if (ModelState.IsValid)
                {
                    db.Add(c);
                    try
                    {
                        await db.SaveChangesAsync();
                        TempData["msg"] = "پیغام شما برای کارشناسان ما ارسال شد. پس از بررسی در صورت لزوم با شما تماس گرفته می شود. |danger";
                    }
                    catch (Exception)
                    {
                        TempData["msg"] = "عملیات با خطا مواجه شد. خطا در برقراری ارتباط با سرور. |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "درخواست شما غیر مجاز است. لطفا فرم را بررسی نمائید. |danger";
                }
            }

            return RedirectToAction(nameof(ContactUs));
        }

        [HttpGet("/blog/{p?}")]
        public async Task<IActionResult> Blog(int? p)
        {
            var config = await db.Config.AsNoTracking().Select(a => new { a.BlogTitle, a.BlogMetaDesc, a.Domain }).SingleAsync();

            var model = new BlogListVM
            {
                Description = config.BlogMetaDesc,
                Domain = string.IsNullOrWhiteSpace(config.Domain) ? ConfigurationManager.AppSetting["Config:Domain"] : config.Domain,
                Title = string.IsNullOrWhiteSpace(config.BlogTitle) ? "وبلاگ لومیکس" : config.BlogTitle
            };

            var pageNum = p ?? 1;

            model.Posts = await db.Blog.AsNoTracking().Select(a => new BlogVM 
            {
                Id = a.Id,
                Description = a.Description,
                Image = a.Image,
                Title = a.Title
            }).ToPagedListAsync(pageNum, 8);

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
