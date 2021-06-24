using System.ComponentModel.DataAnnotations;

namespace Lumix.Data
{
    public class Config
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "تلفن اصلی")]
        [StringLength(20, MinimumLength = 11, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Tel { get; set; }

        [Display(Name = "تلفن دوم")]
        [StringLength(20, MinimumLength = 11, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Tel2 { get; set; }

        [Display(Name = "تلفن همراه اصلی")]
        [StringLength(20, MinimumLength = 11, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Mobile { get; set; }

        [Display(Name = "تلفن همراه دوم")]
        [StringLength(20, MinimumLength = 11, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Mobile2 { get; set; }

        [Display(Name = "ایمیل")]
        [StringLength(128, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Email { get; set; }

        [Display(Name = "کد پستی")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string PostalCode { get; set; }

        [Display(Name = "آدرس")]
        [StringLength(512, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Address { get; set; }

        [Display(Name = "آپارات")]
        [StringLength(256, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Aparat { get; set; }

        [Display(Name = "اینستاگرام")]
        [StringLength(256, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Instagram { get; set; }

        [Display(Name = "تلگرام")]
        [StringLength(256, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Telegram { get; set; }

        [Display(Name = "فیسبوک")]
        [StringLength(256, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Facebook { get; set; }

        [Display(Name = "توئیتر")]
        [StringLength(256, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Twitter { get; set; }

        [Display(Name = "گوگل")]
        [StringLength(256, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Google { get; set; }

        [Display(Name = "یوتیوب")]
        [StringLength(256, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Youtube { get; set; }

        [Display(Name = "واتساپ")]
        [StringLength(256, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Whatsapp { get; set; }

        //[Display(Name = "مرکز پیام")]
        //[StringLength(50, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        //public string SmsCenter { get; set; }

        //[Display(Name = "نام کاربری پیامک")]
        //[StringLength(50, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        //public string SmsUser { get; set; }

        //[Display(Name = "کلمه عبور پیامک")]
        //[StringLength(50, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        //public string SmsPass { get; set; }

        //[Display(Name = "دامنه SMTP")]
        //[StringLength(50, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        //public string MailSmtpDomain { get; set; }

        //[Display(Name = "نام کاربری ایمیل")]
        //[StringLength(50, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        //public string MailUserName { get; set; }

        //[Display(Name = "کلمه عبور ایمیل")]
        //[StringLength(50, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        //public string MailPassword { get; set; }

        //[Display(Name = "عنوان ایمیل")]
        //[StringLength(50, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        //public string MailDisplayName { get; set; }

        [Display(Name = "دامنه سایت")]
        [StringLength(50, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Domain { get; set; }

        [Display(Name = "نام سایت")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string SiteName { get; set; }

        [Display(Name = "عنوان صفحه خانه")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string HomeTitle { get; set; }

        [Display(Name = "توضیحات متا صفحه خانه")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string HomeMetaDesc { get; set; }

        [Display(Name = "عنوان صفحه تماس با ما")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string ContactTitle { get; set; }

        [Display(Name = "توضیحات متا صفحه تماس با ما")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string ContactMetaDesc { get; set; }

        [Display(Name = "محتوا و توضیحات صفحه تماس با ما")]
        public string ContactContent { get; set; }

        [Display(Name = "عنوان صفحه لیست وبلاگ")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string BlogTitle { get; set; }

        [Display(Name = "توضیحات متا صفحه لیست وبلاگ")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string BlogMetaDesc { get; set; }

        [Display(Name = "عنوان صفحه کاتالوگ محصولات")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string CatalogTitle { get; set; }

        [Display(Name = "توضیحات متا کاتالوگ محصولات")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string CatalogDescription { get; set; }

        [Display(Name = "عنوان صفحه درباره ما")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string AboutUsTitle { get; set; }

        [Display(Name = "توضیحات متا صفحه درباره ما")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string AboutUsMetaDesc { get; set; }

        [Display(Name = "محتوا و توضیحات صفحه درباره ما")]
        public string AboutUsContent { get; set; }

        [Display(Name = "پیوند فریم نقشه های گوگل")]
        public string MapUrl { get; set; }

        [Display(Name = "توضیحات محصولات ویژه صفحه خانه")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string SpecialProductsDescription { get; set; }

        [Display(Name = "توضیحات محصولات پر بازدید صفحه خانه")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string PopularProductsDescription { get; set; }

        [Display(Name = "توضیحات وبلاگ صفحه خانه")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string HomeBlogDescription { get; set; }

        [Display(Name = "توضیحات مشتریان ما صفحه خانه")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string HomeCustomersDescription { get; set; }

        [Display(Name = "لینک مفید اول")]
        public string FooterUrl1 { get; set; }

        [Display(Name = "عنوان لینک مفید اول")]
        public string FooterUrlTitle1 { get; set; }

        [Display(Name = "لینک مفید دوم")]
        public string FooterUrl2 { get; set; }

        [Display(Name = "عنوان لینک مفید دوم")]
        public string FooterUrlTitle2 { get; set; }

        [Display(Name = "لینک مفید سوم")]
        public string FooterUrl3 { get; set; }

        [Display(Name = "عنوان لینک مفید سوم")]
        public string FooterUrlTitle3 { get; set; }

        [Display(Name = "لینک مفید چهارم")]
        public string FooterUrl4 { get; set; }

        [Display(Name = "عنوان لینک مفید چهارم")]
        public string FooterUrlTitle4 { get; set; }
    }
}
