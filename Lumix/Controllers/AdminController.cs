using Helpers;
using Lumix.Data;
using Lumix.Models;
using MD.PersianDateTime.Standard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResizeImageASPNETCore;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using X.PagedList;

namespace Lumix.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext db;
        private readonly ILinkTools _linkTools;
        private readonly IWebHostEnvironment _environment;
        private readonly IHttpContextAccessor _httpContext;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(
            ApplicationDbContext context,
            ILinkTools linkTools,
            IWebHostEnvironment environment,
            IHttpContextAccessor httpContext,
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager)
        {
            db = context;
            _linkTools = linkTools;
            _environment = environment;
            _httpContext = httpContext;
            _roleManager = roleManager;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var tags = db.Tags.AsNoTracking().AsQueryable();
            var blog = db.Blog.AsNoTracking().AsQueryable();
            var products = db.Product.AsNoTracking().AsQueryable();
            var contact = db.ContactUs.AsNoTracking().AsQueryable();

            var model = new AdminDashboardVM
            {
                Ip = _httpContext.HttpContext?.Connection?.RemoteIpAddress?.ToString(),
                Users = await _userManager.Users.AsNoTracking().CountAsync(),
                TotalContact = await contact.CountAsync(),
                UnreadContact = await contact.CountAsync(a => !a.IsRead),
                BlogPosts = await blog.CountAsync(),
                BlogPostsTotalView = await blog.SumAsync(a => a.Clicks),
                UploadedFiles = await db.UploadedFiles.AsNoTracking().CountAsync(),
                BlogTags = await tags.CountAsync(a => a.Type.Equals((byte)TagType.Blog)),
                ProductTags = await tags.CountAsync(a => a.Type.Equals((byte)TagType.Product)),
                TotalTags = await tags.CountAsync(),
                Products = await products.CountAsync(),
                SpecialProducts = await products.CountAsync(a => a.IsSpecial),
                ProductsStockNeeded = await products.CountAsync(a => !a.Stock)
            };
            return View(model);
        }

        [Route("{controller:slugify}/{action:slugify}/{color}")]
        public async Task<IActionResult> ChangeTheme(string color)
        {
            string userId = _userManager.GetUserId(User);
            var theme = await db.AdminTheme.SingleOrDefaultAsync(a => a.UserId.Equals(userId));
            if (theme != null)
            {
                theme.Theme = color;
                db.Update(theme);
                await db.SaveChangesAsync();
            }
            else
            {
                await db.AddAsync(new AdminTheme
                {
                    Theme = color,
                    UserId = userId
                });
            }

            HttpContext.Request.Cookies.TryGetValue("parsmvcTheme", out string cookie);
            if (!string.IsNullOrWhiteSpace(cookie))
            {
                if (HttpContext.Request.Cookies.ContainsKey("parsmvcTheme"))
                {
                    HttpContext.Response.Cookies.Delete("parsmvcTheme");
                }
            }
            HttpContext.Response.Cookies.Append("parsmvcTheme", color, new CookieOptions
            {
                IsEssential = true,
                Expires = DateTimeOffset.Now.AddYears(1),
                HttpOnly = true,
                Path = HttpContext.Request.PathBase.HasValue ? HttpContext.Request.PathBase.ToString() : "/",
                Secure = HttpContext.Request.IsHttps
            });
            await db.SaveChangesAsync();
            return Redirect(Request.Headers["Referer"].ToString());
        }

        #region UploadedFiles
        [HttpPost]
        public ActionResult CkEditor(IFormFile upload, string CKEditorFuncNum, string CKEditor, string langCode)
        {
            if (upload.Length <= 0) return null;

            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\upload")))
            {
                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\upload"));
            }

            string name = Path.GetRandomFileName();
            string ext = Path.GetExtension(upload.FileName).ToLower();

            var fileName = name + ext;
            var path = Path.Combine(_environment.WebRootPath, "img\\upload", fileName);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                upload.CopyTo(stream);
            }
            //-saving to database
            var uf = new UploadedFile
            {
                Name = name,
                Extension = ext,
                Type = (byte)UploadedFileType.Picture
            };
            db.UploadedFiles.Add(uf);
            try
            {
                db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                System.IO.File.Delete(path);
                return StatusCode(404);
            }
            //-
            var url = $"{"/img/upload/"}{fileName}";

            return Json(new { uploaded = true, url });
        }

        [HttpGet]
        public async Task<IActionResult> Gallery(int? pageNumber)
        {
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await db.UploadedFiles.Where(a => a.Type.Equals((byte)UploadedFileType.Picture)).AsNoTracking().OrderByDescending(a => a.Id).ToPagedListAsync(pageNum, 24);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpPost]
        public async Task<JsonResult> Gallery(List<IFormFile> images)
        {
            if (images == null)
            {
                return Json(false);
            }
            var validTypes = new string[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
            foreach (var img in images)
            {
                if (validTypes.Contains(img.ContentType))
                {
                    if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\upload")))
                    {
                        Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\upload"));
                    }

                    string name = Path.GetRandomFileName();
                    string ext = Path.GetExtension(img.FileName).ToLower();
                    var fileName = name + ext;
                    var path = Path.Combine(_environment.WebRootPath, "img\\upload", fileName);
                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await img.CopyToAsync(stream);
                    }
                    var up = new UploadedFile
                    {
                        Name = name,
                        Extension = ext,
                        Type = (byte)UploadedFileType.Picture
                    };
                    await db.UploadedFiles.AddAsync(up);
                }
                else
                {
                    TempData["msg"] = $"فرمت فایل {img.FileName} مجاز نیست. |danger";
                }
            }
            try
            {
                await db.SaveChangesAsync();
            }
            catch (Exception e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                return Json(false);
            }
            return Json(true);
        }

        [HttpPost]
        public JsonResult DeleteUploadedFile(int id)
        {
            var up = db.UploadedFiles.Find(id);
            string msg;
            string status;
            if (up != null)
            {
                string path = Path.Combine(_environment.WebRootPath, "img\\upload", up.Name + "" + up.Extension);
                if (up.Type.Equals((byte)UploadedFileType.Video))
                    path = Path.Combine(_environment.WebRootPath, "video\\upload", up.Name + "" + up.Extension);

                if (System.IO.File.Exists(path))
                {
                    try
                    {
                        System.IO.File.Delete(path);
                    }
                    catch (Exception e)
                    {
                        msg = e.Message;
                        status = "danger";
                        return Json(new { msg, status });
                    }
                }
                db.UploadedFiles.Remove(up);
                try
                {
                    db.SaveChanges();
                    msg = "فایل با موفقیت حذف شد.";
                    status = "success";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    status = "danger";
                }
            }
            else
            {
                msg = "تصویر پیدا نشد!";
                status = "danger";
            }
            return Json(new { msg, status });
        }

        [HttpGet]
        public async Task<IActionResult> VideoGallery(int? pageNumber)
        {
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await db.UploadedFiles.Where(a => a.Type.Equals((byte)UploadedFileType.Video)).AsNoTracking().OrderByDescending(a => a.Id).ToPagedListAsync(pageNum, 24);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpPost]
        public async Task<JsonResult> UploadVideo(IFormFile video)
        {
            if (video == null)
            {
                return Json(false);
            }
            var validTypes = new string[] { "video/mp4" };

            if (validTypes.Contains(video.ContentType))
            {
                if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "video\\upload")))
                {
                    Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "video\\upload"));
                }

                string name = Path.GetRandomFileName();
                string ext = Path.GetExtension(video.FileName).ToLower();
                var fileName = name + ext;
                var path = Path.Combine(_environment.WebRootPath, "video\\upload", fileName);
                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await video.CopyToAsync(stream);
                }
                var up = new UploadedFile
                {
                    Name = name,
                    Extension = ext,
                    Type = (byte)UploadedFileType.Video
                };
                await db.UploadedFiles.AddAsync(up);
            }
            else
            {
                TempData["msg"] = $"فرمت فایل {video.FileName} مجاز نیست. |danger";
            }

            try
            {
                await db.SaveChangesAsync();
            }
            catch (Exception e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                return Json(false);
            }
            return Json(true);
        }
        #endregion

        #region Config
        [HttpGet]
        public async Task<IActionResult> Config()
        {
            return View(await db.Config.AsNoTracking().FirstAsync());
        }

        [HttpPost]
        public async Task<JsonResult> Config(Config c)
        {
            string status;
            string msg;
            if (ModelState.IsValid)
            {
                db.Update(c);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "عملیات موفقیت آمیز بود.";
                    status = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "عملیات با خطا مواجه شد. جزئیات: " + e.Message;
                    status = "danger";
                }
            }
            else
            {
                msg = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید.";
                status = "danger";
            }
            return Json(new { msg, status });
        }

        [HttpPost]
        public async Task<IActionResult> UploadMultimedia(string type, IFormFile file)
        {
            string path = type switch
            {
                "logo" => Path.Combine(_environment.WebRootPath, "img\\logo.png"),
                "about" => Path.Combine(_environment.WebRootPath, "img\\about.jpg"),
                "contact" => Path.Combine(_environment.WebRootPath, "img\\contact-us.jpg"),
                "blog" => Path.Combine(_environment.WebRootPath, "img\\blog.jpg"),
                "catalog" => Path.Combine(_environment.WebRootPath, "img\\catalog.jpg"),
                _ => ""
            };
            try
            {
                await using (var stream = new FileStream(path, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            catch (Exception)
            {
                return StatusCode(500);
            }
        }
        #endregion

        #region Tag
        [HttpGet]
        public async Task<IActionResult> Tag(int? pageNumber)
        {
            var pageNum = pageNumber ?? 1;
            ViewBag.data = await db.Tags.AsNoTracking().OrderByDescending(a => a.Id).ToPagedListAsync(pageNum, 10);
            return View();
        }

        [HttpGet]
        public IActionResult CreateTag()
        {
            return View("~/Views/Admin/Create/Tag.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> CreateTag(Tag t)
        {
            if (ModelState.IsValid)
            {
                t.UniqueName = t.UniqueName.ToLower().Replace('|', '-').Replace(' ', '-').Replace('@', '-').Replace('?', '-').Replace('=', '-').Replace('&', '-');
                if (await db.Tags.AnyAsync(a => a.UniqueName.Equals(t.UniqueName)))
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: مسیر {t.UniqueName} قبلا ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                await db.AddAsync(t);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                    return RedirectToAction(nameof(Tag));
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<JsonResult> TagDuplicate(string value)
        {
            string msg = "";
            string status = "";
            if (string.IsNullOrWhiteSpace(value))
            {
                msg = "لطفا عنوان مسیر را تایپ نمائید.";
                status = "danger";
            }
            else
            {
                if (await db.Tags.AsNoTracking().AnyAsync(a => a.UniqueName.Equals(value)))
                {
                    msg = "این عنوان مسیر از قبل ثبت شده است.";
                    status = "danger";
                }
                else
                {
                    msg = "این عنوان مسیر از قبل ثبت نشده است و می توانید آن را ثبت نمائید.";
                    status = "success";
                }
            }
            return Json(new { msg, status });
        }

        [HttpGet]
        public async Task<IActionResult> EditTag(int? id)
        {
            if (!id.HasValue) return BadRequest();

            var item = await db.Tags.FindAsync(id.Value);

            if (item == null) return NotFound();

            return View("~/Views/Admin/Edit/Tag.cshtml", item);
        }

        [HttpPost]
        public async Task<IActionResult> EditTag(Tag t)
        {
            if (ModelState.IsValid)
            {
                t.UniqueName = t.UniqueName.ToLower().Replace('|', '-').Replace(' ', '-').Replace('@', '-').Replace('?', '-').Replace('=', '-').Replace('&', '-');
                if (await db.Tags.AnyAsync(a => a.UniqueName.Equals(t.UniqueName) && !a.Id.Equals(t.Id)))
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: مسیر {t.UniqueName} قبلا ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                var tag = await db.Tags.FindAsync(t.Id);
                tag.Name = t.Name;
                tag.UniqueName = t.UniqueName;
                tag.Type = t.Type;
                tag.IndexMeta = t.IndexMeta;
                tag.MetaDesc = t.MetaDesc;
                tag.MetaTitle = t.MetaTitle;
                tag.PageContent = t.PageContent;

                db.Update(tag);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<IActionResult> DeleteTag(int id)
        {
            var t = await db.Tags.FindAsync(id);
            db.Remove(t);
            try
            {
                db.SaveChanges();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (DbUpdateException e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return RedirectToAction(nameof(Tag));
        }

        public async Task<IActionResult> TagSearch(string title, int? pageNumber)
        {
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await db.Tags.Where(a => a.Name.Contains(title) || a.UniqueName.Contains(title)).ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
            return PartialView("_TagSearch");
        }
        #endregion

        #region Blog
        [HttpGet]
        public async Task<IActionResult> Blog(int? pageNumber)
        {
            var pageNum = pageNumber ?? 1;
            var onePageOfData = await db.Blog.Include(a => a.ApplicationUser).Include(a => a.BlogTags).ThenInclude(a => a.Tag).OrderByDescending(a => a.Date).ToPagedListAsync(pageNum, 15);
            ViewBag.data = onePageOfData;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> CreateBlog()
        {
            ViewData["tags"] = await db.Tags.Where(a => a.Type.Equals((byte)TagType.Blog)).AsNoTracking().ToListAsync();
            return View("~/Views/Admin/Create/Blog.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> CreateBlog(AdminBlogVM vm, string rawDate, int[] tags, IFormFile picture)
        {
            if (ModelState.IsValid)
            {
                if (picture != null)
                {
                    if (picture.Length <= 512000)
                    {
                        if (picture.ContentType == "image/jpeg" || picture.ContentType == "image/png")
                        {
                            var fileName = Path.GetRandomFileName() + Path.GetExtension(picture.FileName).ToLower();

                            var path = Path.Combine(_environment.WebRootPath, "img\\blog");
                            if (!Directory.Exists(path))
                            {
                                Directory.CreateDirectory(path);
                            }

                            using (var stream = new FileStream(Path.Combine(path, fileName), FileMode.Create))
                            {
                                await picture.CopyToAsync(stream);
                            }

                            using (Image img = Image.FromStream(picture.OpenReadStream()))
                            {
                                var x = img.Resize(60, 60, true);
                                var pathSm = Path.Combine(_environment.WebRootPath, "img\\blog", "sm-" + fileName);
                                x.Save(pathSm);
                            }

                            var dateTime = rawDate.Split(' ');
                            var date = dateTime[0];
                            var time = dateTime[1];
                            var Date = date.PersianToEnglish().Split('/');
                            var Time = time.PersianToEnglish().Split(':');

                            var b = new Blog
                            {
                                Description = vm.Description,
                                MetaDescription = vm.MetaDesc,
                                MetaTitle = vm.MetaTitle,
                                IndexMeta = vm.IndexMeta,
                                Text = vm.Text,
                                Title = vm.Title,
                                Image = fileName,
                                Clicks = 0,
                                ApplicationUserId = _userManager.GetUserId(User),
                                Date = new PersianDateTime(Convert.ToInt32(Date[0]), Convert.ToInt32(Date[1]), Convert.ToInt32(Date[2]), Convert.ToInt32(Time[0]), Convert.ToInt32(Time[1]), Convert.ToInt32(Time[2])).ToDateTime()
                            };

                            db.Add(b);
                            try
                            {
                                await db.SaveChangesAsync();

                                string shortLink = _linkTools.GenerateShortLink(5, ShortLinkType.Blog);
                                db.ShortLink.Add(new ShortLink
                                {
                                    ItemId = b.Id,
                                    ShortKey = shortLink,
                                    Type = (byte)ShortLinkType.Blog
                                });

                                if (tags.Length > 0)
                                {
                                    foreach (var item in tags)
                                    {
                                        db.Add(new BlogTag
                                        {
                                            BlogId = b.Id,
                                            TagId = item
                                        });
                                    }
                                }

                                await db.SaveChangesAsync();

                                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                            }
                            catch (Exception e)
                            {
                                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                            }
                        }
                        else
                        {
                            TempData["msg"] = "لطفا از فرمت jpg  یا png استفاده کنید |danger";
                        }
                    }
                    else
                    {
                        TempData["msg"] = "حجم تصویر بیشتر از 512 کیلوبایت است |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "لطفا یک تصویر انتخاب کنید. |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("Blog");
        }

        [HttpGet]
        public async Task<IActionResult> EditBlog(int? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }
            var item = await db.Blog.FindAsync(id.Value);
            var currentTags = await db.BlogTag.AsNoTracking().Where(a => a.BlogId.Equals(id.Value)).Select(a => a.TagId).ToListAsync();
            ViewData["currentTags"] = await db.Tags.AsNoTracking().Where(a => currentTags.Contains(a.Id)).Select(a => a.Id).ToListAsync();
            ViewData["tags"] = await db.Tags.Where(a => a.Type.Equals((byte)TagType.Blog)).AsNoTracking().ToListAsync();
            return View("~/Views/Admin/Edit/Blog.cshtml", item);
        }

        [HttpPost]
        public async Task<IActionResult> EditBlog(Blog b, string rawDate, int[] tags, IFormFile picture)
        {
            if (ModelState.IsValid)
            {
                if (!string.IsNullOrWhiteSpace(rawDate))
                {
                    var dateTime = rawDate.Split(' ');
                    var date = dateTime[0];
                    var time = dateTime[1];
                    var Date = date.PersianToEnglish().Split('/');
                    var Time = time.PersianToEnglish().Split(':');
                    b.Date = new PersianDateTime(Convert.ToInt32(Date[0]), Convert.ToInt32(Date[1]), Convert.ToInt32(Date[2]), Convert.ToInt32(Time[0]), Convert.ToInt32(Time[1]), Convert.ToInt32(Time[2])).ToDateTime();
                }

                var currentTags = await db.BlogTag.Where(a => a.BlogId.Equals(b.Id)).ToListAsync();
                if (currentTags.Count > 0)
                {
                    db.BlogTag.RemoveRange(currentTags.AsEnumerable());
                }
                if (tags.Length > 0)
                {
                    foreach (var item in tags)
                    {
                        db.Add(new BlogTag
                        {
                            BlogId = b.Id,
                            TagId = item
                        });
                    }
                }
                if (picture != null)
                {
                    if (picture.Length <= 512000)
                    {
                        if (picture.ContentType == "image/jpeg" || picture.ContentType == "image/png")
                        {
                            var oldPic = Path.Combine(_environment.WebRootPath, "img\\blog", b.Image);
                            var oldPicSm = Path.Combine(_environment.WebRootPath, "img\\blog", "sm-" + b.Image);

                            string name = Path.GetRandomFileName();
                            string ext = Path.GetExtension(picture.FileName).ToLower();
                            var fileName = name + ext;
                            var path = Path.Combine(_environment.WebRootPath, "img\\blog", fileName);
                            using (var stream = new FileStream(path, FileMode.Create))
                            {
                                await picture.CopyToAsync(stream);
                            }

                            using (Image img = Image.FromStream(picture.OpenReadStream()))
                            {
                                var x = img.Resize(60, 60, true);
                                var pathSm = Path.Combine(_environment.WebRootPath, "img\\Blog", "sm-" + fileName);
                                x.Save(pathSm);
                            }

                            b.Image = fileName;
                            db.Update(b);
                            try
                            {
                                await db.SaveChangesAsync();
                                if (System.IO.File.Exists(oldPic))
                                {
                                    try
                                    {
                                        System.IO.File.Delete(oldPic);
                                        System.IO.File.Delete(oldPicSm);
                                    }
                                    catch (Exception e)
                                    {
                                        TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                                        return RedirectToAction("Blog");
                                    }
                                }
                                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                            }
                            catch (Exception e)
                            {
                                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                            }
                        }
                        else
                        {
                            TempData["msg"] = "لطفا از فرمت jpg  یا png استفاده کنید |danger";
                        }
                    }
                    else
                    {
                        TempData["msg"] = "حجم تصویر بیشتر از 512 کیلوبایت است |danger";
                    }
                }
                else
                {
                    db.Update(b);
                    try
                    {
                        await db.SaveChangesAsync();
                        TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                    }
                    catch (Exception e)
                    {
                        TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                    }
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("Blog");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteBlog(int id)
        {
            var i = await db.Blog.FindAsync(id);
            if (i != null)
            {
                var path = Path.Combine(_environment.WebRootPath, "img\\blog", i.Image);
                var pathSm = Path.Combine(_environment.WebRootPath, "img\\blog", "sm-" + i.Image);

                db.Blog.Remove(i);

                var shortLink = await db.ShortLink.SingleOrDefaultAsync(a => a.ItemId.Equals(i.Id) && a.Type.Equals((byte)ShortLinkType.Blog));
                if (shortLink != null)
                {
                    db.Remove(shortLink);
                }

                try
                {
                    System.IO.File.Delete(path);
                    System.IO.File.Delete(pathSm);

                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }
        #endregion

        #region Contact
        [HttpGet]
        public async Task<IActionResult> Contact(int? pageNumber)
        {
            var pageNum = pageNumber ?? 1;
            ViewBag.data = await db.ContactUs.AsNoTracking().OrderByDescending(a => a.CreateDate).ToPagedListAsync(pageNum, 15);
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ContactDetail(int id)
        {
            var item = await db.ContactUs.FindAsync(id);
            if (!item.IsRead)
            {
                item.IsRead = true;
                db.Update(item);
                await db.SaveChangesAsync();
            }
            return PartialView("_ContactDetail", item);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteContactMessage(int id)
        {
            var i = await db.ContactUs.FindAsync(id);
            if (i != null)
            {
                db.ContactUs.Remove(i);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }
        #endregion

        #region User
        [HttpPost]
        public async Task<ActionResult> UserLock(string id, string note)
        {
            if (!string.IsNullOrEmpty(id))
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user != null)
                {
                    if (!string.IsNullOrWhiteSpace(note))
                    {
                        user.LockoutReason = note;
                        var updateResult = await _userManager.UpdateAsync(user);
                        if (!updateResult.Succeeded)
                        {
                            TempData["msg"] = "عملیات با خطا مواجه شد. (update note) |danger";
                            return Redirect(Request.Headers["Referer"].ToString());
                        }
                    }
                    await _userManager.SetLockoutEnabledAsync(user, true);
                    var result = await _userManager.SetLockoutEndDateAsync(user, DateTime.Now.AddYears(10));
                    if (result.Succeeded)
                    {
                        TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                    }
                    else
                    {
                        TempData["msg"] = "عملیات با خطا مواجه شد. |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "کاربر پیدا نشد. |danger";
                }
            }
            else
            {
                TempData["msg"] = "درخواست غیر مجاز. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<ActionResult> UserUnlock(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user != null)
                {
                    user.LockoutReason = "";
                    var updateResult = await _userManager.UpdateAsync(user);
                    if (!updateResult.Succeeded)
                    {
                        TempData["msg"] = "عملیات با خطا مواجه شد. (update note) |danger";
                        return Redirect(Request.Headers["Referer"].ToString());
                    }
                    var result = await _userManager.SetLockoutEndDateAsync(user, null);
                    if (result.Succeeded)
                    {
                        TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                    }
                    else
                    {
                        TempData["msg"] = "عملیات با خطا مواجه شد. |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "کاربر پیدا نشد. |danger";
                }
            }
            else
            {
                TempData["msg"] = "درخواست غیر مجاز. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<JsonResult> EditUserRole(string userId, string roleName, bool Value)
        {
            var appUser = await _userManager.FindByIdAsync(userId);
            if (Value)
            {
                var result = await _userManager.AddToRoleAsync(appUser, roleName);
                if (result.Succeeded)
                    return Json(true);
                else
                    return Json(false);

            }
            else
            {
                var result = await _userManager.RemoveFromRoleAsync(appUser, roleName);
                if (result.Succeeded)
                    return Json(true);
                else
                    return Json(false);
            }
        }

        public async Task<IActionResult> Users(int? p)
        {
            var pageNumber = p ?? 1;
            ViewBag.data = await _userManager.Users.OrderByDescending(a => a.RegisterDate).ToPagedListAsync(pageNumber, 10);
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser(CreateAdminVM Input)
        {
            if (ModelState.IsValid)
            {
                Input.PhoneNumber = Input.PhoneNumber.PersianToEnglish();
                var user = new ApplicationUser
                {
                    UserName = Input.PhoneNumber,
                    Firstname = Input.Firstname,
                    Lastname = Input.Lastname,
                    PhoneNumber = Input.PhoneNumber,
                    PhoneNumberConfirmed = true,
                    RegisterDate = DateTime.Now,
                    Email = Input.Email,
                    EmailConfirmed = true
                };

                Input.Password = Input.Password.PersianToEnglish();
                Input.ConfirmPassword = Input.ConfirmPassword.PersianToEnglish();
                var result = await _userManager.CreateAsync(user, Input.Password);
                if (result.Succeeded)
                {
                   var roleResult = await _userManager.AddToRoleAsync(user, "Admin");
                    if (roleResult.Succeeded)
                    {
                        TempData["msg"] = "عملیات موفقیت آمیز بود |success";
                    }
                    else
                    {
                        foreach (var error in roleResult.Errors)
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                        }
                    }
                }
                foreach (var error in result.Errors)
                {
                    if (error.Code.Equals("PasswordRequiresLower"))
                    {
                        error.Description = "کلمه عبور باید حاوی یک حرف انگلیسی کوچک باشد ('a'-'z')";
                    }
                    if (error.Code.Equals("PasswordRequiresDigit"))
                    {
                        error.Description = "کلمه عبور باید حاوی یک عدد باشد ('0'-'9')";
                    }
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<IActionResult> EditUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            ViewData["userRoles"] = await _userManager.GetRolesAsync(user);
            ViewData["roles"] = await _roleManager.Roles.OrderBy(a => a.Name).ToListAsync();

            return View("~/Views/Admin/Edit/User.cshtml", new EditUserVM
            {
                Birth = user.Birth,
                Email = user.Email,
                EmailConfirmed = user.EmailConfirmed,
                Firstname = user.Firstname,
                Id = user.Id,
                Lastname = user.Lastname,
                LockoutEnabled = user.LockoutEnabled,
                LockoutEnd = user.LockoutEnd,
                PhoneNumber = user.PhoneNumber,
                PhoneNumberConfirmed = user.PhoneNumberConfirmed
            });
        }

        [HttpPost]
        public async Task<IActionResult> EditUser(EditUserVM u)
        {
            if (ModelState.IsValid)
            {

                u.PhoneNumber = u.PhoneNumber.PersianToEnglish();
                if (!u.PhoneNumber.isNumber())
                {
                    TempData["msg"] = "شماره تلفن همراه وارد شده باید یک عدد باشد |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }
                if (await _userManager.Users.AnyAsync(a => a.PhoneNumber.Equals(u.PhoneNumber) && !a.Id.Equals(u.Id)))
                {
                    TempData["msg"] = "شماره تلفن همراه وارد شده در سیستم ثبت شده است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                var user = await _userManager.FindByIdAsync(u.Id);

                string[] b = u.BirthString.PersianToEnglish().Split('/');
                user.Birth = new PersianDateTime(Convert.ToInt32(b[0]), Convert.ToInt32(b[1]), Convert.ToInt32(b[2])).ToDateTime();
                user.Firstname = u.Firstname;
                user.Lastname = u.Lastname;
                user.Email = u.Email;
                user.EmailConfirmed = u.EmailConfirmed;
                user.PhoneNumber = u.PhoneNumber;
                user.PhoneNumberConfirmed = u.PhoneNumberConfirmed;

                var update = await _userManager.UpdateAsync(user);
                if (update.Succeeded)
                {
                    TempData["msg"] = "عملیات موفقیت آمیز بود |success";
                    return RedirectToAction("Users");
                }
                else
                {
                    string error = "";
                    foreach (var item in update.Errors)
                    {
                        if (item.Equals(update.Errors.Last()))
                        {
                            error = error + item.Code + " " + item.Description;
                        }
                        else
                        {
                            error = error + item.Code + " " + item.Description + " | ";
                        }
                    }
                    TempData["msg"] = $"خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: {error} |danger";
                }
            }
            else
            {
                TempData["msg"] = "خطای اعتبار سنجی رخ داده است. لطفا فرم را بررسی کنید |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }
        #endregion

        #region MainSlider
        [HttpGet]
        public async Task<IActionResult> Slider()
        {
            var data = await db.MainSlider.AsNoTracking().OrderBy(a => a.Sort).ToListAsync();

            if (data.Any())
                ViewData["Sort"] = data.Max(a => a.Sort) + 1;
            else
                ViewData["Sort"] = 1;

            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Slider(MainSlider m, IFormFile picture, IFormFile pictureSm)
        {
            if (await db.MainSlider.AnyAsync(a => a.Sort.Equals(m.Sort)))
            {
                TempData["msg"] = $"ترتیب با عدد {m.Sort} تکراری است. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            if (!ModelState.IsValid)
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (picture == null)
            {
                TempData["msg"] = "لطفا یک تصویر انتخاب کنید |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (pictureSm == null)
            {
                TempData["msg"] = "لطفا یک تصویر موبایل انتخاب کنید |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            if (picture.Length > 512000)
            {
                TempData["msg"] = "آخرین حجم مجاز برای این تصویر 512 کیلوبایت است |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (pictureSm.Length > 512000)
            {
                TempData["msg"] = "آخرین حجم مجاز برای این تصویر موبایل 512 کیلوبایت است |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };

            if (!validTypes.Contains(picture.ContentType))
            {
                TempData["msg"] = "فرمت قایل ارسالی مجاز نیست. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (!validTypes.Contains(pictureSm.ContentType))
            {
                TempData["msg"] = "فرمت فایل ارسالی برای موبایل مجاز نیست. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }


            var fileName = Path.GetRandomFileName() + Path.GetExtension(picture.FileName).ToLower();
            var path = Path.Combine(_environment.WebRootPath, "img\\slider", fileName);

            var fileNameSm = Path.GetRandomFileName() + Path.GetExtension(pictureSm.FileName).ToLower();
            var pathSm = Path.Combine(_environment.WebRootPath, "img\\slider", fileNameSm);

            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\slider")))
            {
                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\slider"));
            }

            using (var stream = new FileStream(path, FileMode.Create))
            {
                await picture.CopyToAsync(stream);
            }
            using (var stream = new FileStream(pathSm, FileMode.Create))
            {
                await pictureSm.CopyToAsync(stream);
            }

            try
            {
                m.Image = fileName;
                m.ImageSm = fileNameSm;
                m.Date = DateTime.Now;
                if (!m.Expire.HasValue)
                {
                    m.Expire = 9999;
                }
                db.MainSlider.Add(m);
                await db.SaveChangesAsync();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (Exception e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return RedirectToAction("Slider");
        }

        [HttpPost]
        public async Task<JsonResult> EditSlider(MainSlider m, int? newExpire)
        {
            string msg;
            string stat;
            string newpd = "";
            if (ModelState.IsValid)
            {
                if (await db.MainSlider.AnyAsync(a => !a.Id.Equals(m.Id) && a.Sort.Equals(m.Sort)))
                {
                    msg = $"ترتیب با عدد {m.Sort} تکراری است.";
                    stat = "danger";
                    return Json(new { message = msg, status = stat });
                }

                if (newExpire.HasValue)
                {
                    m.Expire = newExpire.Value;
                    m.Date = DateTime.Now;
                    newpd = new PersianDateTime(m.Date.AddDays(newExpire.Value)).ToString("yyyy/MM/dd");
                }
                db.Update(m);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "تغییرات با موفقیت ذخیره شد";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "خطا در اعتبار سنجی فرم وجود دارد. لطفا فرم را بررسی و سپس تلاش کنید.";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat, newpd });
        }

        public async Task<JsonResult> RemoveSlide(int id)
        {
            string msg;
            string stat;
            var i = await db.MainSlider.FindAsync(id);
            if (i != null)
            {
                db.Remove(i);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "عملیات حذف موفقیت آمیز بود.";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
                //deleting from disk
                var path = Path.Combine(_environment.WebRootPath, "img\\slider", i.Image);
                var pathSm = Path.Combine(_environment.WebRootPath, "img\\slider", i.ImageSm);
                FileInfo fi = new FileInfo(path);
                FileInfo fiSm = new FileInfo(pathSm);
                try
                {
                    fi.Delete();
                    fiSm.Delete();
                }
                catch (IOException e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "مورد درخواستی یافت نشد";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat });
        }

        [HttpPost]
        public async Task<JsonResult> EditSliderImage(IFormFile image, int id)
        {
            string stat;
            string msg;
            if (image != null)
            {
                if (image.Length <= 512000)
                {
                    if (image.ContentType == "image/jpeg" || image.ContentType == "image/png" || image.ContentType == "image/webp")
                    {
                        var i = await db.MainSlider.FindAsync(id);

                        var path = Path.Combine(_environment.WebRootPath, "img\\slider", i.Image);
                        if (System.IO.File.Exists(path))
                        {
                            try
                            {
                                System.IO.File.Delete(path);
                            }
                            catch (IOException e)
                            {
                                msg = "خطا! فایل تصویری در حال استفاده در یک پردازش دیگر است. لطفا دوباره امتحان کنید. جزئیات: " + e.Message;
                                stat = "uk-alert-danger";
                                return Json(new { message = msg, status = stat });
                            }
                        }

                        var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
                        var P = Path.Combine(_environment.WebRootPath, "img\\slider", fileName);
                        using (var stream = new FileStream(P, FileMode.Create))
                        {
                            image.CopyTo(stream);
                        }
                        try
                        {
                            i.Image = fileName;
                            db.Update(i);
                            await db.SaveChangesAsync();
                            msg = "تصویر با موفقیت آپلود و جایگزین شد";
                            stat = "success";
                        }
                        catch (NotImplementedException notImp)
                        {
                            msg = notImp.Message;
                            stat = "danger";
                        }
                    }
                    else
                    {
                        msg = "لطفا از فرمت jpg  یا png استفاده کنید";
                        stat = "danger";
                    }
                }
                else
                {
                    msg = "حجم تصویر بیشتر از 512 کیلوبایت است";
                    stat = "danger";
                }
            }
            else
            {
                msg = "لطفا یک تصویر انتخاب کنید.";
                stat = "danger";
            }
            return Json(new
            {
                message = msg,
                status = stat
            });
        }

        [HttpPost]
        public async Task<JsonResult> EditSliderImageSm(IFormFile image, int id)
        {
            string stat;
            string msg;
            if (image != null)
            {
                if (image.Length <= 512000)
                {
                    if (image.ContentType == "image/jpeg" || image.ContentType == "image/png" || image.ContentType == "image/webp")
                    {
                        var i = await db.MainSlider.FindAsync(id);

                        var path = Path.Combine(_environment.WebRootPath, "img\\slider", i.ImageSm);
                        if (System.IO.File.Exists(path))
                        {
                            try
                            {
                                System.IO.File.Delete(path);
                            }
                            catch (IOException e)
                            {
                                msg = "خطا! فایل تصویری در حال استفاده در یک پردازش دیگر است. لطفا دوباره امتحان کنید. جزئیات: " + e.Message;
                                stat = "uk-alert-danger";
                                return Json(new { message = msg, status = stat });
                            }
                        }

                        var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
                        var P = Path.Combine(_environment.WebRootPath, "img\\slider", fileName);
                        using (var stream = new FileStream(P, FileMode.Create))
                        {
                            image.CopyTo(stream);
                        }
                        try
                        {
                            i.ImageSm = fileName;
                            db.Update(i);
                            await db.SaveChangesAsync();
                            msg = "تصویر با موفقیت آپلود و جایگزین شد";
                            stat = "success";
                        }
                        catch (NotImplementedException notImp)
                        {
                            msg = notImp.Message;
                            stat = "danger";
                        }
                    }
                    else
                    {
                        msg = "لطفا از فرمت jpg  یا png استفاده کنید";
                        stat = "danger";
                    }
                }
                else
                {
                    msg = "حجم تصویر بیشتر از 512 کیلوبایت است";
                    stat = "danger";
                }
            }
            else
            {
                msg = "لطفا یک تصویر انتخاب کنید.";
                stat = "danger";
            }
            return Json(new
            {
                message = msg,
                status = stat
            });
        }
        #endregion

        #region FeedbackSlider
        [HttpGet]
        public async Task<IActionResult> FeedbackSlider()
        {
            var data = await db.UsersFeedback.AsNoTracking().OrderBy(a => a.Sort).ToListAsync();

            if (data.Any())
                ViewData["Sort"] = data.Max(a => a.Sort) + 1;
            else
                ViewData["Sort"] = 1;
            return View(data );
        }

        [HttpPost]
        public async Task<IActionResult> FeedbackSlider(UsersFeedback m, IFormFile image)
        {
            if (ModelState.IsValid)
            {
                if (image != null)
                {
                    if (image.Length <= 512000)
                    {
                        if (image.ContentType == "image/jpeg" || image.ContentType == "image/png" || image.ContentType == "image/webp")
                        {
                            var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
                            var path = Path.Combine(_environment.WebRootPath, "img\\slider", fileName);

                            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\slider")))
                            {
                                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\slider"));
                            }

                            using (var stream = new FileStream(path, FileMode.Create))
                            {
                                await image.CopyToAsync(stream);
                            }
                            try
                            {
                                m.Picture = fileName;
                                db.Add(m);
                                await db.SaveChangesAsync();
                                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                            }
                            catch (Exception e)
                            {
                                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                            }
                        }
                        else
                        {
                            TempData["msg"] = "لطفا یک فایل با پسوند jpg یا png انتخاب کنید |danger";
                        }
                    }
                    else
                    {
                        TempData["msg"] = "آخرین حجم مجاز برای این تصویر 512 کیلوبایت است |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "لطفا یک تصویر انتخاب کنید |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction("FeedbackSlider");
        }

        [HttpPost]
        public async Task<JsonResult> EditFeedbackSlide(UsersFeedback m)
        {
            string msg;
            string stat;
            if (ModelState.IsValid)
            {
                db.Update(m);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "تغییرات با موفقیت ذخیره شد";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "خطا در اعتبار سنجی فرم وجود دارد. لطفا فرم را بررسی و سپس تلاش کنید.";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat });
        }

        public async Task<JsonResult> RemoveFeedbackSlide(int id)
        {
            string msg;
            string stat;
            var i = await db.UsersFeedback.FindAsync(id);
            if (i != null)
            {
                db.Remove(i);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "عملیات حذف موفقیت آمیز بود.";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
                //deleting from disk
                var path = Path.Combine(_environment.WebRootPath, "img\\slider", i.Picture);
                FileInfo fi = new FileInfo(path);
                try
                {
                    fi.Delete();
                }
                catch (IOException e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "مورد درخواستی یافت نشد";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat });
        }

        [HttpPost]
        public async Task<JsonResult> EditFeedbackSlideImage(IFormFile image, int id)
        {
            string stat;
            string msg;
            if (image != null)
            {
                if (image.Length <= 512000)
                {
                    if (image.ContentType == "image/jpeg" || image.ContentType == "image/png" || image.ContentType == "image/webp")
                    {
                        var path = Path.Combine(_environment.WebRootPath, "img\\slider");
                        var i = await db.UsersFeedback.FindAsync(id);
                        if (System.IO.File.Exists(path + i.Picture))
                        {
                            try
                            {
                                System.IO.File.Delete(path + i.Picture);
                            }
                            catch (IOException e)
                            {
                                msg = "خطا! فایل تصویری در حال استفاده در یک پردازش دیگر است. لطفا دوباره امتحان کنید. جزئیات: " + e.Message;
                                stat = "uk-alert-danger";
                                return Json(new { message = msg, status = stat });
                            }
                        }

                        var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
                        var P = Path.Combine(_environment.WebRootPath, "img\\slider", fileName);
                        using (var stream = new FileStream(P, FileMode.Create))
                        {
                            image.CopyTo(stream);
                        }
                        try
                        {
                            i.Picture = fileName;
                            db.Update(i);
                            await db.SaveChangesAsync();
                            msg = "تصویر با موفقیت آپلود و جایگزین شد";
                            stat = "success";
                        }
                        catch (NotImplementedException notImp)
                        {
                            msg = notImp.Message;
                            stat = "danger";
                        }
                    }
                    else
                    {
                        msg = "لطفا از فرمت jpg  یا png استفاده کنید";
                        stat = "danger";
                    }
                }
                else
                {
                    msg = "حجم تصویر بیشتر از 512 کیلوبایت است";
                    stat = "danger";
                }
            }
            else
            {
                msg = "لطفا یک تصویر انتخاب کنید.";
                stat = "danger";
            }
            return Json(new
            {
                message = msg,
                status = stat
            });
        }
        #endregion

        #region HomeFeatureBox
        [HttpGet]
        public async Task<IActionResult> HomeFeatureBox()
        {
            var data = await db.HomeFeatureBoxes.AsNoTracking().OrderBy(a => a.Sort).ToListAsync();

            if (data.Any())
                ViewData["Sort"] = data.Max(a => a.Sort) + 1;
            else
                ViewData["Sort"] = 1;
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> HomeFeatureBox(HomeFeatureBox m, IFormFile image)
        {
            if (ModelState.IsValid)
            {
                if (await db.HomeFeatureBoxes.AnyAsync(a => a.Sort.Equals(m.Sort)))
                {
                    TempData["msg"] = $"ترتیب با عدد {m.Sort} تکراری است. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                if (image != null)
                {
                    if (image.Length <= 512000)
                    {
                        if (image.ContentType == "image/svg+xml")
                        {
                            var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
                            var path = Path.Combine(_environment.WebRootPath, "img", fileName);

                            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img")))
                            {
                                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img"));
                            }

                            using (var stream = new FileStream(path, FileMode.Create))
                            {
                                await image.CopyToAsync(stream);
                            }
                            try
                            {
                                m.Logo = fileName;
                                db.Add(m);
                                await db.SaveChangesAsync();
                                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                            }
                            catch (Exception e)
                            {
                                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                            }
                        }
                        else
                        {
                            TempData["msg"] = "لطفا یک فایل با پسوند svg انتخاب کنید |danger";
                        }
                    }
                    else
                    {
                        TempData["msg"] = "آخرین حجم مجاز برای این تصویر 512 کیلوبایت است |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "لطفا یک آیکون انتخاب کنید |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction(nameof(HomeFeatureBox));
        }

        [HttpPost]
        public async Task<JsonResult> EditHomeFeatureBox(HomeFeatureBox m)
        {
            string msg;
            string stat;
            if (ModelState.IsValid)
            {
                if (await db.HomeFeatureBoxes.AnyAsync(a => !a.Id.Equals(m.Id) && a.Sort.Equals(m.Sort)))
                {
                    msg = $"ترتیب با عدد {m.Sort} تکراری است.";
                    stat = "danger";
                    return Json(new { message = msg, status = stat });
                }

                db.Update(m);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "تغییرات با موفقیت ذخیره شد";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "خطا در اعتبار سنجی فرم وجود دارد. لطفا فرم را بررسی و سپس تلاش کنید.";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat });
        }

        public async Task<JsonResult> RemoveHomeFeatureBox(int id)
        {
            string msg;
            string stat;
            var i = await db.HomeFeatureBoxes.FindAsync(id);
            if (i != null)
            {
                db.Remove(i);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "عملیات حذف موفقیت آمیز بود.";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
                //deleting from disk
                var path = Path.Combine(_environment.WebRootPath, "img", i.Logo);
                FileInfo fi = new FileInfo(path);
                try
                {
                    fi.Delete();
                }
                catch (IOException e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "مورد درخواستی یافت نشد";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat });
        }

        [HttpPost]
        public async Task<JsonResult> EditHomeFeatureBox(IFormFile image, int id)
        {
            string stat;
            string msg;
            if (image != null)
            {
                if (image.Length <= 512000)
                {
                    if (image.ContentType == "image/svg+xml")
                    {
                        var path = Path.Combine(_environment.WebRootPath, "img");
                        var i = await db.HomeFeatureBoxes.FindAsync(id);
                        if (System.IO.File.Exists(path + i.Logo))
                        {
                            try
                            {
                                System.IO.File.Delete(path + i.Logo);
                            }
                            catch (IOException e)
                            {
                                msg = "خطا! فایل تصویری در حال استفاده در یک پردازش دیگر است. لطفا دوباره امتحان کنید. جزئیات: " + e.Message;
                                stat = "uk-alert-danger";
                                return Json(new { message = msg, status = stat });
                            }
                        }

                        var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
                        var P = Path.Combine(_environment.WebRootPath, "img", fileName);
                        using (var stream = new FileStream(P, FileMode.Create))
                        {
                            image.CopyTo(stream);
                        }
                        try
                        {
                            i.Logo = fileName;
                            db.Update(i);
                            await db.SaveChangesAsync();
                            msg = "تصویر با موفقیت آپلود و جایگزین شد";
                            stat = "success";
                        }
                        catch (NotImplementedException notImp)
                        {
                            msg = notImp.Message;
                            stat = "danger";
                        }
                    }
                    else
                    {
                        msg = "لطفا از فرمت jpg  یا png استفاده کنید";
                        stat = "danger";
                    }
                }
                else
                {
                    msg = "حجم تصویر بیشتر از 512 کیلوبایت است";
                    stat = "danger";
                }
            }
            else
            {
                msg = "لطفا یک تصویر انتخاب کنید.";
                stat = "danger";
            }
            return Json(new
            {
                message = msg,
                status = stat
            });
        }
        #endregion

        #region HomeCategoryBox
        [HttpGet]
        public async Task<IActionResult> HomeCategoryBox()
        {
            var data = await db.HomeCategoryBoxes.AsNoTracking().OrderBy(a => a.Sort).ToListAsync();

            if (data.Any())
                ViewData["Sort"] = data.Max(a => a.Sort) + 1;
            else
                ViewData["Sort"] = 1;
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> HomeCategoryBox(HomeCategoryBox m, IFormFile picture, IFormFile pictureSm)
        {
            if (await db.HomeCategoryBoxes.AnyAsync(a => a.Sort.Equals(m.Sort)))
            {
                TempData["msg"] = $"ترتیب با عدد {m.Sort} تکراری است. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            if (!ModelState.IsValid)
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (picture == null)
            {
                TempData["msg"] = "لطفا یک تصویر انتخاب کنید |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (pictureSm == null)
            {
                TempData["msg"] = "لطفا یک تصویر موبایل انتخاب کنید |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            if (picture.Length > 512000)
            {
                TempData["msg"] = "آخرین حجم مجاز برای این تصویر 512 کیلوبایت است |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (pictureSm.Length > 512000)
            {
                TempData["msg"] = "آخرین حجم مجاز برای این تصویر موبایل 512 کیلوبایت است |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            var validTypes = new string[] { "image/jpeg", "image/png", "image/webp" };

            if (!validTypes.Contains(picture.ContentType))
            {
                TempData["msg"] = "فرمت قایل ارسالی مجاز نیست. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            if (!validTypes.Contains(pictureSm.ContentType))
            {
                TempData["msg"] = "فرمت فایل ارسالی برای موبایل مجاز نیست. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }


            var fileName = Path.GetRandomFileName() + Path.GetExtension(picture.FileName).ToLower();
            var path = Path.Combine(_environment.WebRootPath, "img\\home-category", fileName);

            var fileNameSm = Path.GetRandomFileName() + Path.GetExtension(pictureSm.FileName).ToLower();
            var pathSm = Path.Combine(_environment.WebRootPath, "img\\home-category", fileNameSm);

            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\home-category")))
            {
                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\home-category"));
            }

            using (var stream = new FileStream(path, FileMode.Create))
            {
                await picture.CopyToAsync(stream);
            }
            using (var stream = new FileStream(pathSm, FileMode.Create))
            {
                await pictureSm.CopyToAsync(stream);
            }

            try
            {
                m.BigPicture = fileName;
                m.SmallPicture = fileNameSm;
                db.Add(m);
                await db.SaveChangesAsync();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (Exception e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return RedirectToAction(nameof(HomeCategoryBox));
        }

        [HttpPost]
        public async Task<JsonResult> EditHomeCategoryBox(HomeCategoryBox m)
        {
            string msg;
            string stat;
            if (ModelState.IsValid)
            {
                if (await db.HomeCategoryBoxes.AnyAsync(a => !a.Id.Equals(m.Id) && a.Sort.Equals(m.Sort)))
                {
                    msg = $"ترتیب با عدد {m.Sort} تکراری است.";
                    stat = "danger";
                    return Json(new { message = msg, status = stat });
                }

                db.Update(m);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "تغییرات با موفقیت ذخیره شد";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "خطا در اعتبار سنجی فرم وجود دارد. لطفا فرم را بررسی و سپس تلاش کنید.";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat });
        }

        public async Task<JsonResult> RemoveHomeCategoryBox(int id)
        {
            string msg;
            string stat;
            var i = await db.HomeCategoryBoxes.FindAsync(id);
            if (i != null)
            {
                db.Remove(i);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "عملیات حذف موفقیت آمیز بود.";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
                //deleting from disk
                var path = Path.Combine(_environment.WebRootPath, "img\\home-category", i.BigPicture);
                var pathSm = Path.Combine(_environment.WebRootPath, "img\\home-category", i.SmallPicture);
                FileInfo fi = new FileInfo(path);
                FileInfo fiSm = new FileInfo(pathSm);
                try
                {
                    fi.Delete();
                    fiSm.Delete();
                }
                catch (IOException e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "مورد درخواستی یافت نشد";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat });
        }

        [HttpPost]
        public async Task<JsonResult> EditHomeCategoryBoxImage(IFormFile image, int id)
        {
            string stat;
            string msg;
            if (image != null)
            {
                if (image.Length <= 512000)
                {
                    if (image.ContentType == "image/jpeg" || image.ContentType == "image/png" || image.ContentType == "image/webp")
                    {
                        var i = await db.HomeCategoryBoxes.FindAsync(id);

                        var path = Path.Combine(_environment.WebRootPath, "img\\home-category", i.BigPicture);
                        if (System.IO.File.Exists(path))
                        {
                            try
                            {
                                System.IO.File.Delete(path);
                            }
                            catch (IOException e)
                            {
                                msg = "خطا! فایل تصویری در حال استفاده در یک پردازش دیگر است. لطفا دوباره امتحان کنید. جزئیات: " + e.Message;
                                stat = "uk-alert-danger";
                                return Json(new { message = msg, status = stat });
                            }
                        }

                        var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
                        var P = Path.Combine(_environment.WebRootPath, "img\\home-category", fileName);
                        using (var stream = new FileStream(P, FileMode.Create))
                        {
                            image.CopyTo(stream);
                        }
                        try
                        {
                            i.BigPicture = fileName;
                            db.Update(i);
                            await db.SaveChangesAsync();
                            msg = "تصویر با موفقیت آپلود و جایگزین شد";
                            stat = "success";
                        }
                        catch (NotImplementedException notImp)
                        {
                            msg = notImp.Message;
                            stat = "danger";
                        }
                    }
                    else
                    {
                        msg = "لطفا از فرمت jpg  یا png استفاده کنید";
                        stat = "danger";
                    }
                }
                else
                {
                    msg = "حجم تصویر بیشتر از 512 کیلوبایت است";
                    stat = "danger";
                }
            }
            else
            {
                msg = "لطفا یک تصویر انتخاب کنید.";
                stat = "danger";
            }
            return Json(new
            {
                message = msg,
                status = stat
            });
        }

        [HttpPost]
        public async Task<JsonResult> EditHomeCategoryBoxImageSm(IFormFile image, int id)
        {
            string stat;
            string msg;
            if (image != null)
            {
                if (image.Length <= 512000)
                {
                    if (image.ContentType == "image/jpeg" || image.ContentType == "image/png" || image.ContentType == "image/webp")
                    {
                        var i = await db.HomeCategoryBoxes.FindAsync(id);

                        var path = Path.Combine(_environment.WebRootPath, "img\\home-category", i.SmallPicture);
                        if (System.IO.File.Exists(path))
                        {
                            try
                            {
                                System.IO.File.Delete(path);
                            }
                            catch (IOException e)
                            {
                                msg = "خطا! فایل تصویری در حال استفاده در یک پردازش دیگر است. لطفا دوباره امتحان کنید. جزئیات: " + e.Message;
                                stat = "uk-alert-danger";
                                return Json(new { message = msg, status = stat });
                            }
                        }

                        var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
                        var P = Path.Combine(_environment.WebRootPath, "img\\home-category", fileName);
                        using (var stream = new FileStream(P, FileMode.Create))
                        {
                            image.CopyTo(stream);
                        }
                        try
                        {
                            i.SmallPicture = fileName;
                            db.Update(i);
                            await db.SaveChangesAsync();
                            msg = "تصویر با موفقیت آپلود و جایگزین شد";
                            stat = "success";
                        }
                        catch (NotImplementedException notImp)
                        {
                            msg = notImp.Message;
                            stat = "danger";
                        }
                    }
                    else
                    {
                        msg = "لطفا از فرمت jpg  یا png استفاده کنید";
                        stat = "danger";
                    }
                }
                else
                {
                    msg = "حجم تصویر بیشتر از 512 کیلوبایت است";
                    stat = "danger";
                }
            }
            else
            {
                msg = "لطفا یک تصویر انتخاب کنید.";
                stat = "danger";
            }
            return Json(new
            {
                message = msg,
                status = stat
            });
        }
        #endregion

        #region Product
        [HttpGet]
        public async Task<IActionResult> Product(int? p)
        {
            var pageNum = p ?? 1;

            return View(await db.Product.OrderByDescending(a => a.LastUpdate).ToPagedListAsync(pageNum, 15));
        }

        [HttpPost]
        public async Task<JsonResult> GetAllTags()
        {
            return Json(await db.Tags.Where(a => a.Type.Equals((byte)TagType.Product)).Select(a => new { a.Id, a.Name }).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Product(string filterBy, string param, int? pageNumber)
        {
            var data = db.Product.AsQueryable();
            switch (filterBy)
            {
                case "name":
                    data = data.Where(a => a.Title.Contains(param));
                    break;
                case "code":
                    param = param.PersianToEnglish();
                    data = data.Where(a => a.Code.Equals(param));
                    break;
                case "tag":
                    var tagDetail = await db.Tags.AsNoTracking().SingleAsync(a => a.Id.Equals(Convert.ToInt32(param)));
                    var productIds = await db.ProductTag.Where(a => a.TagId.Equals(tagDetail.Id)).Select(a => a.ProductId).ToListAsync();
                    data = data.Where(a => productIds.Contains(a.Id)).OrderByDescending(a => a.Id);
                    break;
                case "special":
                    data.Where(a => a.IsSpecial);
                    break;
                default:
                    break;
            }
            ViewBag.filterBy = filterBy;
            ViewBag.param = param;

            var pageNum = pageNumber ?? 1;

            return PartialView("_Product", await data.OrderByDescending(a => a.Id).ToPagedListAsync(pageNum, 15));
        }

        [HttpGet]
        public IActionResult CreateProduct()
        {
            return View("~/Views/Admin/Create/Product.cshtml");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProduct(Product p)
        {
            if (ModelState.IsValid)
            {
                p.Code = p.Code.ToLower().Trim().Replace(' ', '-');

                if (await db.Product.AsNoTracking().AnyAsync(a => a.Title.Equals(p.Title) || a.Code.Equals(p.Code)))
                {
                    TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: عنوان یا کد این محصول تکراری است. |danger";
                    return RedirectToAction("Product");
                }

                p.LastUpdate = DateTime.Now;
                db.Add(p);
                try
                {
                    await db.SaveChangesAsync();

                    string shortLink = _linkTools.GenerateShortLink(5, ShortLinkType.Product);
                    db.Add(new ShortLink
                    {
                        ItemId = p.Id,
                        ShortKey = shortLink,
                        Type = (byte)ShortLinkType.Product
                    });

                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                    return RedirectToAction("Product");
                }
                catch (Exception e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<IActionResult> EditProduct(int? id)
        {
            if (!id.HasValue) return NotFound();

            var product = await db.Product.Where(a => a.Id.Equals(id)).AsNoTracking().SingleOrDefaultAsync();

            if (product == null) return NotFound();

            return View("~/Views/Admin/Edit/Product.cshtml", product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(Product p)
        {
            p.Code = p.Code.ToLower().Trim().Replace(' ', '-');

            if (await db.Product.AsNoTracking().AnyAsync(a => (a.Title.Equals(p.Title) || a.Code.Equals(p.Code)) && !a.Id.Equals(p.Id)))
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: عنوان یا کد این محصول تکراری است. |danger";
                return RedirectToAction("Product");
            }

            if (ModelState.IsValid)
            {
                var prd = await db.Product.FindAsync(p.Id);

                if (!string.IsNullOrEmpty(prd.Picture))
                {
                    if (prd.Title != p.Title)
                    {
                        var path = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, prd.Picture);

                        string name = p.Title.ToLower().Replace(' ', '-').Replace('|', '-').Replace('@', '-').Replace('#', '-').Replace('!', '-').Replace('%', '-') + "-" + Path.GetRandomFileName().Substring(0, 3);
                        string ext = Path.GetExtension(path).ToLower();
                        var fileName = name + ext;
                        var newPath = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, fileName);

                        var pathLg = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "lg-" + prd.Picture);
                        var newPathLg = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "lg-" + fileName);

                        var pathMd = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "md-" + prd.Picture);
                        var newPathMd = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "md-" + fileName);

                        var pathSm = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "sm-" + prd.Picture);
                        var newPathSm = Path.Combine(_environment.WebRootPath, "img\\product\\" + p.Id, "sm-" + fileName);

                        try
                        {
                            System.IO.File.Move(path, newPath);
                            System.IO.File.Move(pathLg, newPathLg);
                            System.IO.File.Move(pathMd, newPathMd);
                            System.IO.File.Move(pathSm, newPathSm);

                            prd.Picture = fileName;
                            prd.Title = p.Title;
                            db.Update(prd);
                            await db.SaveChangesAsync();
                        }
                        catch (Exception e)
                        {
                            TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message}. Details: {e.InnerException.Message} |danger";
                            return RedirectToAction("Product");
                        }

                    }
                }
                else
                {
                    prd.Title = p.Title;
                }

                prd.Code = p.Code;
                prd.IsSpecial = p.IsSpecial;
                prd.MetaDescription = p.MetaDescription;
                prd.MetaTitle = p.MetaTitle;
                prd.Stock = p.Stock;
                prd.LastUpdate = DateTime.Now;
                prd.Introduction = p.Introduction;
                prd.IndexMeta = p.IndexMeta;
                prd.Description = p.Description;

                db.Update(prd);

                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                }
                catch (DbUpdateException e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید. |danger";
            }
            return RedirectToAction("Product");
        }

        [HttpPost]
        public async Task<JsonResult> GetProductTags(int id)
        {
            var currentTags = await db.ProductTag.Where(a => a.ProductId.Equals(id)).Select(a => new GetProductTagsVM { ProductTagId = a.Id, TagId = a.Tag.Id, TagName = a.Tag.Name }).ToListAsync();

            var allTags = await db.Tags.Where(a => a.Type.Equals((byte)TagType.Product) && !currentTags.Select(a => a.TagId).Contains(a.Id)).OrderByDescending(a => a.Id).ToListAsync();

            return Json(new { allTags, currentTags });
        }

        [HttpPost]
        public async Task<JsonResult> RemoveProductTag(int id)
        {
            db.Remove(await db.ProductTag.FindAsync(id));
            try
            {
                await db.SaveChangesAsync();
                return Json(true);
            }
            catch (Exception)
            {
                return Json(false);
            }
        }

        [HttpPost]
        public async Task<JsonResult> AddProductTag(int tagId, int productId)
        {
            int p = await db.ProductTag.CountAsync(a => a.ProductId.Equals(productId) && a.TagId.Equals(tagId));
            if (p == 0)
            {
                var pt = new ProductTag
                {
                    ProductId = productId,
                    TagId = tagId
                };
                db.Add(pt);
                try
                {
                    await db.SaveChangesAsync();
                    return Json(pt.Id);
                }
                catch (Exception)
                {
                    return Json(0);
                }
            }
            else
                return Json(-1);
        }
        #endregion

        #region ProductGallery
        public async Task<IActionResult> ProductGallery(int? id)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }
            var p = await db.Product.FindAsync(id);
            if (p == null)
            {
                return NotFound();
            }
            ViewData["prd"] = p;
            ViewData["url"] = await db.Config.Select(a => a.Domain).FirstAsync();
            return View(await db.ProductGallery.Where(a => a.ProductId.Equals(id)).AsNoTracking().ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> UploadPrdImg(IFormFile prdImg, int prdId)
        {
            var validTypes = new string[] { "image/jpeg", "image/png" };
            if (!validTypes.Contains(prdImg.ContentType))
            {
                TempData["msg"] = "فرمت فایل ارسالی مجاز نیست. |danger";
                return Redirect(Request.Headers["Referer"].ToString());
            }

            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId)))
                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId));

            var prd = await db.Product.FindAsync(prdId);

            string name = prd.Title.ToLower().Replace(' ', '-').Replace('|', '-').Replace('@', '-').Replace('#', '-').Replace('!', '-').Replace('%', '-') + "-" + Path.GetRandomFileName().Substring(0, 3);
            string ext = Path.GetExtension(prdImg.FileName).ToLower();
            var fileName = name + ext;
            var path = Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId, fileName);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                await prdImg.CopyToAsync(stream);
            }

            using (Image img = Image.FromStream(prdImg.OpenReadStream()))
            {
                var x = img.Resize(130, 130, false);
                var pathSm = Path.Combine(_environment.WebRootPath, "img\\product\\" + prdId, "sm-" + fileName);
                x.Save(pathSm);
            }

            prd.Picture = fileName;
            db.Update(prd);
            try
            {
                await db.SaveChangesAsync();
                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
            }
            catch (DbUpdateException e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<JsonResult> UploadProductGallery(List<IFormFile> images, int prdId)
        {
            if (images != null)
            {
                if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\gallery\\" + prdId)))
                    Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\gallery\\" + prdId));

                foreach (var image in images)
                {
                    var fileName = Path.GetRandomFileName() + Path.GetExtension(image.FileName).ToLower();
                    var path = Path.Combine(_environment.WebRootPath, "img\\gallery\\" + prdId, fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await image.CopyToAsync(stream);
                    }

                    using (Image img = Image.FromStream(image.OpenReadStream()))
                    {
                        var x = img.Resize(130, 130, false);
                        var pathSm = Path.Combine(_environment.WebRootPath, "img\\gallery\\" + prdId, "sm-" + fileName);
                        x.Save(pathSm);
                    }

                    db.Add(new ProductGallery { ImageName = fileName, ProductId = prdId });
                    try
                    {
                        await db.SaveChangesAsync();
                    }
                    catch (DbUpdateException)
                    {
                        return Json(false);
                    }
                }
                return Json(true);
            }
            else
            {
                return Json(false);
            }
        }

        [HttpPost]
        public JsonResult RemoveProductPicture(int type, int productId, int picId)
        {
            string msg;
            string status;
            if (type == 0)
            {
                if (Directory.Exists(Path.Combine(_environment.WebRootPath, "img", "product", productId.ToString())))
                {
                    try
                    {
                        Directory.Delete(Path.Combine(_environment.WebRootPath, "img", "product", productId.ToString()), true);
                        var p = db.Product.Find(productId);
                        p.Picture = "";
                        db.Update(p);
                        try
                        {
                            db.SaveChanges();
                            msg = "تصویر با موفقیت حذف شد.";
                            status = "success";
                        }
                        catch (DbUpdateException e)
                        {
                            msg = "خطای سرور: " + e.Message;
                            status = "danger";
                        }
                    }
                    catch (Exception e)
                    {
                        msg = "خطای سرور: " + e.Message;
                        status = "danger";
                    }
                }
                else
                {
                    msg = "تصویر پیدا نشد!";
                    status = "danger";
                }
            }
            else
            {
                var item = db.ProductGallery.Find(picId);
                var path = Path.Combine(_environment.WebRootPath, "img\\gallery\\" + productId, item.ImageName);
                if (System.IO.File.Exists(path))
                {
                    try
                    {
                        System.IO.File.Delete(path);
                        if (System.IO.File.Exists(Path.Combine(_environment.WebRootPath, "img\\gallery\\" + productId, "sm-" + item.ImageName)))
                            System.IO.File.Delete(Path.Combine(_environment.WebRootPath, "img\\gallery\\" + productId, "sm-" + item.ImageName));

                        db.Remove(item);
                        try
                        {
                            db.SaveChanges();
                            msg = "تصویر با موفقیت حذف شد.";
                            status = "success";
                        }
                        catch (DbUpdateException e)
                        {
                            msg = "خطای سرور: " + e.Message;
                            status = "danger";
                        }
                    }
                    catch (Exception e)
                    {
                        msg = "خطای سرور: " + e.Message;
                        status = "danger";
                    }
                }
                else
                {
                    msg = "تصویر پیدا نشد!";
                    status = "danger";
                }
            }
            return Json(new { msg, status });
        }
        #endregion

        #region MainMenu
        [HttpGet]
        [Route("{controller:slugify}/{action:slugify}/{parent?}")]
        public async Task<IActionResult> MainMenu(int? parent)
        {
            if (parent.HasValue && parent.Value > 0)
            {
                var parentDetail = await db.MainMenu.AsNoTracking().Where(a => a.Id.Equals(parent.Value)).Select(a => new { a.ParentId, a.Title }).SingleAsync();
                ViewData["parentOfParent"] = parentDetail.ParentId;
                ViewData["parentTitle"] = parentDetail.Title;
                ViewData["parent"] = parent.Value;
                return View(await db.MainMenu.Where(a => a.ParentId.Equals(parent.Value)).AsNoTracking().OrderBy(a => a.Sort).ToListAsync());
            }
            else
            {
                ViewData["parent"] = 0;
                return View(await db.MainMenu.Where(a => a.ParentId.Equals(0)).AsNoTracking().OrderBy(a => a.Sort).ToListAsync());
            }
        }

        [HttpGet]
        [Route("{controller:slugify}/{action:slugify}/{parent?}")]
        public IActionResult CreateMainMenu(int? parent)
        {
            if (!parent.HasValue)
                return BadRequest("missing parameter");

            ViewData["parent"] = parent.Value;

            return View("~/Views/Admin/Create/MainMenu.cshtml");
        }

        [HttpPost]
        public async Task<IActionResult> CreateMainMenu(MainMenu m)
        {
            if (ModelState.IsValid)
            {
                if (await db.MainMenu.AnyAsync(a => a.ParentId.Equals(m.ParentId) && a.Sort.Equals(m.Sort)))
                {
                    TempData["msg"] = $"در سطح فعلی دسته، تریب با شماره {m.Sort} تکراری می باشد. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                db.Add(m);
                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = $"عملیات موفقیت آمیز بود. |success";
                }
                catch (DbUpdateException e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpGet]
        public async Task<IActionResult> EditMainMenu(int id)
        {
            return PartialView("~/Views/Admin/Edit/MainMenu.cshtml", await db.MainMenu.FindAsync(id));
        }

        [HttpPost]
        public async Task<IActionResult> EditMainMenu(MainMenu m)
        {
            if (ModelState.IsValid)
            {
                if (await db.MainMenu.AnyAsync(a => a.ParentId.Equals(m.ParentId) && a.Sort.Equals(m.Sort) && !a.Id.Equals(m.Id)))
                {
                    TempData["msg"] = $"در سطح فعلی دسته، تریب با شماره {m.Sort} تکراری می باشد. |danger";
                    return Redirect(Request.Headers["Referer"].ToString());
                }

                var item = await db.MainMenu.FindAsync(m.Id);

                item.Link = m.Link;
                item.ParentId = m.ParentId;
                item.Sort = m.Sort;
                item.Title = m.Title;

                db.Update(item);

                try
                {
                    await db.SaveChangesAsync();
                    TempData["msg"] = $"عملیات موفقیت آمیز بود. |success";
                }
                catch (DbUpdateException e)
                {
                    TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. جزئیات: خطای اعتبار سنجی فرم رخ داده است؛ لطفا فرم را بررسی کنید. |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public async Task<IActionResult> DeleteMainMenu(int id)
        {
            var item = await db.MainMenu.FindAsync(id);
            if (item == null) return NotFound();
            db.Remove(item);

            var childs = await db.MainMenu.Where(a => a.ParentId.Equals(item.Id)).ToListAsync();
            int count = childs.Count();
            while (count > 0)
            {
                foreach (var child in await childs.ToListAsync())
                {
                    db.Remove(child);
                    childs.Remove(child);
                    count--;
                    var itemChilds = await db.MainMenu.Where(a => a.ParentId.Equals(child.Id)).ToListAsync();
                    if (itemChilds != null)
                    {
                        childs.AddRange(itemChilds);
                        count += itemChilds.Count;
                    }
                }
            }

            try
            {
                await db.SaveChangesAsync();
                TempData["msg"] = $"عملیات موفقیت آمیز بود. |success";
            }
            catch (DbUpdateException e)
            {
                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
            }
            return Redirect(Request.Headers["Referer"].ToString());
        }
        #endregion

        #region Banners
        [HttpGet]
        public async Task<IActionResult> Banners()
        {
            var data = await db.Banner.AsNoTracking().OrderBy(a => a.Sort).ToListAsync();

            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Banners(Banner m, IFormFile pic)
        {
            if (ModelState.IsValid)
            {
                if (pic != null)
                {
                    if (pic.Length <= 512000)
                    {
                        if (pic.ContentType == "image/jpeg" || pic.ContentType == "image/png" || pic.ContentType == "image/webp")
                        {

                            if (await db.Banner.AnyAsync(a => a.Sort.Equals(m.Sort) && a.Type.Equals(m.Type)))
                            {
                                TempData["msg"] = "ترتیب وارد شده توسط شما تکراری است. |danger";
                                return RedirectToAction(nameof(Banners));
                            }

                            var fileName = Path.GetRandomFileName() + Path.GetExtension(pic.FileName).ToLower();
                            var path = Path.Combine(_environment.WebRootPath, "img\\banner", fileName);

                            if (!Directory.Exists(Path.Combine(_environment.WebRootPath, "img\\banner")))
                            {
                                Directory.CreateDirectory(Path.Combine(_environment.WebRootPath, "img\\banner"));
                            }

                            using (var stream = new FileStream(path, FileMode.Create))
                            {
                                await pic.CopyToAsync(stream);
                            }
                            try
                            {
                                m.Image = fileName;
                                db.Add(m);
                                await db.SaveChangesAsync();
                                TempData["msg"] = "عملیات موفقیت آمیز بود. |success";
                            }
                            catch (Exception e)
                            {
                                TempData["msg"] = $"عملیات با خطا مواجه شد. جزئیات: {e.Message} |danger";
                            }
                        }
                        else
                        {
                            TempData["msg"] = "لطفا یک فایل با پسوند jpg یا png انتخاب کنید |danger";
                        }
                    }
                    else
                    {
                        TempData["msg"] = "آخرین حجم مجاز برای این تصویر 512 کیلوبایت است |danger";
                    }
                }
                else
                {
                    TempData["msg"] = "لطفا یک تصویر انتخاب کنید |danger";
                }
            }
            else
            {
                TempData["msg"] = "عملیات با خطا مواجه شد. لطفا مقادیر فرم را بررسی و دوباره ارسال کنید. |danger";
            }
            return RedirectToAction(nameof(Banners));
        }

        [HttpPost]
        public async Task<JsonResult> EditBanner(Banner m)
        {
            string msg;
            string stat;
            if (ModelState.IsValid)
            {
                if (await db.Banner.AnyAsync(a => !a.Id.Equals(m.Id) && a.Sort.Equals(m.Sort) && a.Type.Equals(m.Type)))
                {
                    msg = "ترتیب وارد شده توسط شما تکراری است.";
                    stat = "danger";
                    return Json(new { message = msg, status = stat });
                }

                db.Update(m);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "تغییرات با موفقیت ذخیره شد";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "خطا در اعتبار سنجی فرم وجود دارد. لطفا فرم را بررسی و سپس تلاش کنید.";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat });
        }

        public async Task<JsonResult> RemoveBanner(int id)
        {
            string msg;
            string stat;
            var i = await db.Banner.FindAsync(id);
            if (i != null)
            {
                db.Remove(i);
                try
                {
                    await db.SaveChangesAsync();
                    msg = "عملیات حذف موفقیت آمیز بود.";
                    stat = "success";
                }
                catch (DbUpdateException e)
                {
                    msg = "خطا در ذخیره اطلاعات و برقراری ارتباط با پایگاه داده رخ داده است. لطفا مجدد تلاش کنید. جزئیات: " + e.Message;
                    stat = "danger";
                }
                catch (Exception e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
                //deleting from disk
                var path = Path.Combine(_environment.WebRootPath, "img\\banner", i.Image);
                FileInfo fi = new FileInfo(path);
                try
                {
                    fi.Delete();
                }
                catch (IOException e)
                {
                    msg = e.Message;
                    stat = "danger";
                }
            }
            else
            {
                msg = "مورد درخواستی یافت نشد";
                stat = "danger";
            }
            return Json(new { message = msg, status = stat });
        }

        [HttpPost]
        public async Task<JsonResult> EditBannerImage(IFormFile pic, int id)
        {
            string stat;
            string msg;
            if (pic != null)
            {
                if (pic.Length <= 512000)
                {
                    if (pic.ContentType == "image/jpeg" || pic.ContentType == "image/png" || pic.ContentType == "image/webp")
                    {
                        var path = Path.Combine(_environment.WebRootPath, "img\\banner");
                        var i = await db.Banner.FindAsync(id);
                        if (System.IO.File.Exists(path + i.Image))
                        {
                            try
                            {
                                System.IO.File.Delete(path + i.Image);
                            }
                            catch (IOException e)
                            {
                                msg = "خطا! فایل تصویری در حال استفاده در یک پردازش دیگر است. لطفا دوباره امتحان کنید. جزئیات: " + e.Message;
                                stat = "uk-alert-danger";
                                return Json(new { message = msg, status = stat });
                            }
                        }

                        var fileName = Path.GetRandomFileName() + Path.GetExtension(pic.FileName).ToLower();
                        var P = Path.Combine(_environment.WebRootPath, "img\\banner", fileName);
                        using (var stream = new FileStream(P, FileMode.Create))
                        {
                            pic.CopyTo(stream);
                        }
                        try
                        {
                            i.Image = fileName;
                            db.Update(i);
                            await db.SaveChangesAsync();
                            msg = "تصویر با موفقیت آپلود و جایگزین شد";
                            stat = "success";
                        }
                        catch (NotImplementedException notImp)
                        {
                            msg = notImp.Message;
                            stat = "danger";
                        }
                    }
                    else
                    {
                        msg = "لطفا از فرمت jpg  یا png استفاده کنید";
                        stat = "danger";
                    }
                }
                else
                {
                    msg = "حجم تصویر بیشتر از 512 کیلوبایت است";
                    stat = "danger";
                }
            }
            else
            {
                msg = "لطفا یک تصویر انتخاب کنید.";
                stat = "danger";
            }
            return Json(new
            {
                message = msg,
                status = stat
            });
        }
        #endregion
    }
}
