using Helpers;
using Lumix.Data;
using Lumix.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Lumix.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
        {
            db = context;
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
