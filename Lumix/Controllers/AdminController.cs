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
using System;
using System.Collections.Generic;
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
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(
            ApplicationDbContext context,
            ILinkTools linkTools,
            IWebHostEnvironment environment,
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager)
        {
            db = context;
            _linkTools = linkTools;
            _environment = environment;
            _roleManager = roleManager;
            _userManager = userManager;
        }

        public IActionResult Index()
        {
            return View();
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
                _ => ""
            };
            try
            {
                await using (var stream = new FileStream(path, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }
                return Ok();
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
            var onePageOfData = await db.Tags.AsNoTracking().OrderByDescending(a => a.Id).ToPagedListAsync(pageNum, 10);
            ViewBag.data = onePageOfData;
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
            var onePageOfData = await db.Blog.Include(a => a.BlogTags).ThenInclude(a => a.Tag).OrderByDescending(a => a.Date).ToPagedListAsync(pageNum, 15);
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

                            string name = Path.GetRandomFileName();
                            string ext = Path.GetExtension(picture.FileName).ToLower();
                            var fileName = name + ext;
                            var path = Path.Combine(_environment.WebRootPath, "img\\blog", fileName);
                            using (var stream = new FileStream(path, FileMode.Create))
                            {
                                await picture.CopyToAsync(stream);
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

                db.Blog.Remove(i);

                var shortLink = await db.ShortLink.SingleOrDefaultAsync(a => a.ItemId.Equals(i.Id) && a.Type.Equals((byte)ShortLinkType.Blog));
                if (shortLink != null)
                {
                    db.Remove(shortLink);
                }

                try
                {
                    System.IO.File.Delete(path);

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
            return View(await db.MainSlider.AsNoTracking().OrderBy(a => a.Sort).ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Slider(MainSlider m, IFormFile picture, IFormFile pictureSm)
        {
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
            return View(await db.UsersFeedback.AsNoTracking().OrderBy(a => a.Sort).ToListAsync());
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
    }
}
