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
        private readonly ILinkTools _linkTools;
        private readonly ApplicationDbContext db;
        private readonly IRecaptchaService _recaptcha;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILinkTools linkTools, ApplicationDbContext context, IRecaptchaService recaptcha, ILogger<HomeController> logger)
        {
            _linkTools = linkTools;
            db = context;
            _recaptcha = recaptcha;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var config = await db.Config.AsNoTracking().OrderBy(a => a.Id).Select(a => new
            {
                a.HomeTitle,
                a.HomeMetaDesc,
                a.Domain,
                a.SpecialProductsDescription,
                a.PopularProductsDescription,
                a.HomeCustomersDescription,
                a.HomeBlogDescription
            }).FirstAsync();

            return View(new HomeVM
            {
                HomeBlogDescription = config.HomeBlogDescription,
                HomeCustomersDescription = config.HomeCustomersDescription,
                PopularProductsDescription = config.PopularProductsDescription,
                SpecialProductsDescription = config.SpecialProductsDescription,
                Domain = string.IsNullOrWhiteSpace(config.Domain) ? ConfigurationManager.AppSetting["Config:Domain"] : config.Domain,
                Title = config.HomeTitle,
                Description = config.HomeMetaDesc,
                Feedbacks = await db.UsersFeedback.AsNoTracking().OrderBy(a => a.Sort).ToListAsync(),
                Posts = await db.Blog.AsNoTracking().OrderByDescending(a => a.Date).Take(6).ToListAsync(),
                Banners = await db.Banner.AsNoTracking().Where(a => a.Type.Equals((byte)BannerType.HomePageMiddle)).OrderBy(a => a.Sort).Take(2).ToListAsync(),
                Slides = await db.MainSlider.AsNoTracking().Where(a => a.Date.AddDays(a.Expire.Value) > DateTime.Now).OrderBy(a => a.Sort).ToListAsync(),
                HomeCategoryBoxes = await db.HomeCategoryBoxes.AsNoTracking().OrderBy(a => a.Sort).ToListAsync(),
                HomeFeatureBoxes = await db.HomeFeatureBoxes.AsNoTracking().OrderBy(a => a.Sort).ToListAsync(),
                PopularProducts = await db.Product.AsNoTracking().Where(a => !string.IsNullOrEmpty(a.Picture) && a.ProductGallery.Any()).OrderByDescending(a => a.Clicks).Select(a => new ProductShowcaseVM
                {
                    Code = a.Code,
                    Id = a.Id,
                    Picture = a.Picture,
                    Stock = a.Stock,
                    Title = a.Title
                }).Where(a => a.Stock).Take(8).ToListAsync(),
                SpecialProducts = await db.Product.AsNoTracking().Where(a => a.Stock && a.IsSpecial && !string.IsNullOrEmpty(a.Picture) && a.ProductGallery.Any()).OrderByDescending(a => a.Title).Select(a => new ProductShowcaseVM
                {
                    Code = a.Code,
                    Id = a.Id,
                    Picture = a.Picture,
                    Stock = a.Stock,
                    Title = a.Title
                }).Take(8).ToListAsync()
            });
        }

        [HttpGet("/search")]
        public async Task<IActionResult> Search(string q, int? p, int? size, int? style, string sort = "")
        {
            if (string.IsNullOrWhiteSpace(q))
            {
                TempData["msg"] = "درخواست شما غیر مجاز است. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            var pageNum = p ?? 1;
            var pageSize = size ?? 12;

            var query = db.Product.AsNoTracking().Where(a => !string.IsNullOrEmpty(a.Picture) && a.ProductGallery.Any() && a.Title.Contains(q) && a.Description.Contains(q)).Select(a => new CatalogVM
            {
                Clicks = a.Clicks,
                Code = a.Code,
                Description = a.Description,
                Id = a.Id,
                IsSpecial = a.IsSpecial,
                LastUpdate = a.LastUpdate,
                Picture = a.Picture,
                Stock = a.Stock,
                Title = a.Title
            });

            query = sort switch
            {
                "newest" => query.OrderByDescending(a => a.Stock).ThenByDescending(a => a.LastUpdate),
                "oldest" => query.OrderByDescending(a => a.Stock).ThenBy(a => a.LastUpdate),
                "popular" => query.OrderByDescending(a => a.Stock).ThenByDescending(a => a.Clicks),
                "special" => query.OrderByDescending(a => a.Stock).ThenByDescending(a => a.IsSpecial),
                _ => query.OrderByDescending(a => a.Stock).ThenByDescending(a => a.LastUpdate),
            };

            if (style.HasValue)
            {
                ViewBag.style = style.Value;
            }
            ViewData["Sort"] = sort;
            ViewBag.q = q;

            return View(await query.ToPagedListAsync(pageNum, pageSize));
        }

        [HttpPost("/ajax-search")]
        public async Task<IActionResult> AjaxSearch(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return BadRequest("کلمه کلیدی خالی است.");

            var products = await db.Product.AsNoTracking().Where(a => !string.IsNullOrEmpty(a.Picture) && a.ProductGallery.Any() && a.Title.Contains(keyword) && a.Description.Contains(keyword))
                .Select(a => new { a.Id, a.Code, a.Title, a.Picture, a.Description }).OrderByDescending(a => a.Id).Take(10).ToListAsync();

            return Json(new { productCount = products.Count, products = products });
        }

        #region Contact us
        [HttpGet("/contact")]
        public async Task<IActionResult> ContactUs()
        {
            ViewData["Config"] = await db.Config.AsNoTracking().OrderBy(a => a.Id).Select(a => new ContactUsVM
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
        #endregion

        #region Blog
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

        [HttpGet("/blog/search")]
        public async Task<IActionResult> BlogSearch(string q, int? p)
        {
            if (string.IsNullOrWhiteSpace(q)) return BadRequest("Parameter is null");

            ViewBag.q = q;

            var pageNum = p ?? 1;

            return View(await db.Blog.AsNoTracking().Where(a => a.Title.Contains(q) || a.Description.Contains(q)).Select(a => new BlogVM
            {
                Description = a.Description,
                Id = a.Id,
                Title = a.Title,
                Image = a.Image
            }).ToPagedListAsync(pageNum, 8));
        }

        [HttpGet("/blog/tag/{route}")]
        public async Task<IActionResult> BlogTag(string route, int? p)
        {
            if (string.IsNullOrWhiteSpace(route)) return BadRequest("Route is null");

            var tagInfo = await db.Tags.SingleOrDefaultAsync(a => a.UniqueName.Equals(route) && a.Type.Equals((byte)TagType.Blog));

            if (tagInfo == null) return NotFound();

            var data = from a in db.BlogTag
                       join b in db.Blog on a.BlogId equals b.Id
                       where a.TagId.Equals(tagInfo.Id)
                       select new BlogVM
                       {
                           Id = b.Id,
                           Description = b.Description,
                           Image = b.Image,
                           Title = b.Title
                       };

            var pageNum = p ?? 1;

            ViewData["TagInfo"] = tagInfo;

            string domain = await db.Config.AsNoTracking().OrderBy(a => a.Id).Select(a => a.Domain).FirstAsync();
            ViewBag.domain = string.IsNullOrWhiteSpace(domain) ? ConfigurationManager.AppSetting["Config:Domain"] : domain;

            tagInfo.Clicks += 1;
            db.Update(tagInfo);
            await db.SaveChangesAsync();

            return View(await data.AsNoTracking().ToPagedListAsync(pageNum, 8));
        }

        [HttpGet("/blog/post/{id}/{title}")]
        public async Task<IActionResult> BlogDetail(int? id, string title)
        {
            if (!id.HasValue) return BadRequest();

            var item = await db.Blog
            .Include(a => a.ApplicationUser)
            .Include(a => a.BlogTags).ThenInclude(a => a.Tag)
            .SingleOrDefaultAsync(a => a.Id.Equals(id.Value));

            if (string.IsNullOrWhiteSpace(title))
            {
                return RedirectToActionPermanent("BlogDetail", new { id = item.Id, title = _linkTools.EncodePersianLink(item.Title.ToLowerInvariant()) });
            }
            else
            {
                var decodedTitle = _linkTools.DecodePersianLink(title).Trim();
                if (decodedTitle != item.Title.ToLower().Trim())
                {
                    return RedirectToActionPermanent("BlogDetail", new { id = item.Id, title = _linkTools.EncodePersianLink(item.Title.ToLowerInvariant()) });
                }
            }

            item.Clicks += 1;
            db.Update(item);
            await db.SaveChangesAsync();

            string domain = await db.Config.AsNoTracking().OrderBy(a => a.Id).Select(a => a.Domain).FirstAsync();
            ViewBag.domain = string.IsNullOrWhiteSpace(domain) ? ConfigurationManager.AppSetting["Config:Domain"] : domain;

            return View(item);
        }
        #endregion

        #region Product
        [HttpGet("/catalog/{route?}/{p?}")]
        public async Task<IActionResult> Catalog(string route, int? p, int? size, int? style, string sort = "")
        {
            var pageNum = p ?? 1;
            var pageSize = size ?? 12;
            IQueryable<CatalogVM> query;

            var config = await db.Config.AsNoTracking().OrderBy(a => a.Id).Select(a => new { a.Domain, a.CatalogDescription, a.CatalogTitle }).FirstAsync();
            var tagInfo = new Tag()
            {
                MetaDesc = config.CatalogDescription,
                MetaTitle = config.CatalogTitle,
                IndexMeta = true,
                Name = "",
                PageContent = "",
                Type = (byte)TagType.Product,
                UniqueName = "all"
            };

            if (string.IsNullOrWhiteSpace(route) || route == "all")
            {
                query = db.Product.Where(a => !string.IsNullOrEmpty(a.Picture) && a.ProductGallery.Any()).Select(a => new CatalogVM
                {
                    Clicks = a.Clicks,
                    Code = a.Code,
                    Description = a.Description,
                    Id = a.Id,
                    IsSpecial = a.IsSpecial,
                    LastUpdate = a.LastUpdate,
                    Picture = a.Picture,
                    Stock = a.Stock,
                    Title = a.Title
                });
            }
            else
            {
                var tag = await db.Tags.SingleOrDefaultAsync(a => a.UniqueName.Equals(route));
                if (tag == null) return NotFound();

                tagInfo = tag;

                query = db.ProductTag.Where(a => a.TagId.Equals(tagInfo.Id)).Join(
                    db.Product.Where(a => !string.IsNullOrEmpty(a.Picture) && a.ProductGallery.Any()),
                    productTag => productTag.ProductId,
                    product => product.Id,
                    (productTag, product) => new CatalogVM
                    {
                        Clicks = product.Clicks,
                        Code = product.Code,
                        Description = product.Description,
                        Id = product.Id,
                        IsSpecial = product.IsSpecial,
                        LastUpdate = product.LastUpdate,
                        Picture = product.Picture,
                        Stock = product.Stock,
                        Title = product.Title
                    });

                tag.Clicks += 1;
                await db.SaveChangesAsync();
            }

            query = sort switch
            {
                "newest" => query.OrderByDescending(a => a.Stock).ThenByDescending(a => a.LastUpdate),
                "oldest" => query.OrderByDescending(a => a.Stock).ThenBy(a => a.LastUpdate),
                "popular" => query.OrderByDescending(a => a.Stock).ThenByDescending(a => a.Clicks),
                "special" => query.OrderByDescending(a => a.Stock).ThenByDescending(a => a.IsSpecial),
                _ => query.OrderByDescending(a => a.Stock).ThenByDescending(a => a.LastUpdate),
            };
            var data = await query.AsNoTracking().ToPagedListAsync(pageNum, pageSize);

            if (style.HasValue)
            {
                ViewBag.style = style.Value;
            }
            ViewData["Sort"] = sort;
            ViewData["TagInfo"] = tagInfo;
            ViewData["Domain"] = string.IsNullOrWhiteSpace(config.Domain) ? ConfigurationManager.AppSetting["Config:Domain"] : config.Domain;

            return View(data);
        }

        [HttpGet("/product/{code}/{title?}")]
        public async Task<IActionResult> Product(string code, string title)
        {
            if (string.IsNullOrWhiteSpace(code))
                return NotFound();

            var product = await db.Product.Include(a => a.ProductGallery).Include(a => a.ProductTags).ThenInclude(a => a.Tag).SingleOrDefaultAsync(a => a.Code.Equals(code));

            if (product == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(title))
                return RedirectToActionPermanent(nameof(Product), new { code = product.Code, title = _linkTools.EncodePersianLink(product.Title.ToLower().Trim()) });
            else
            {
                var decodedTitle = _linkTools.DecodePersianLink(title).Trim();
                if (decodedTitle != product.Title.ToLower().Trim())
                    return RedirectToActionPermanent(nameof(Product), new { code = product.Code, title = _linkTools.EncodePersianLink(product.Title.ToLower().Trim()) });
            }

            product.Clicks += 1;
            db.Update(product);
            await db.SaveChangesAsync();

            string domain = await db.Config.AsNoTracking().OrderBy(a => a.Id).Select(a => a.Domain).FirstAsync();
            ViewBag.domain = string.IsNullOrWhiteSpace(domain) ? ConfigurationManager.AppSetting["Config:Domain"] : domain;

            return View(product);
        }
        #endregion

        [Route("job")]
        public IActionResult Job()
        {
            return Json("This website developed by Hossein Babaei (+989108897900).");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
