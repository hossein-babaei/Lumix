using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Lumix.Data
{
    [Index(nameof(Code), IsUnique = true)]
    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "کد کالا")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(20, MinimumLength = 1, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Code { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(128, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "توضیح کوتاه")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string Description { get; set; }

        [Display(Name = "معرفی محصول")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string Introduction { get; set; }

        [StringLength(256)]
        public string Picture { get; set; }

        [Display(Name = "آخرین ویرایش")]
        public DateTime LastUpdate { get; set; } = DateTime.Now;

        [Display(Name = "متا تگ توضیحات سئو")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 10, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string MetaTitle { get; set; }

        [Display(Name = "متا تگ توضیحات سئو")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 10, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string MetaDescription { get; set; }

        [Display(Name = "توسط ربات های جستجو دیده شود؟")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool IndexMeta { get; set; }

        [Display(Name = "کلیک ها")]
        public int Clicks { get; set; } = 0;

        [Display(Name = "ویژه باشد؟")]
        public bool IsSpecial { get; set; } = false;

        [Display(Name = "وضعیت موجودی")]
        public bool Stock { get; set; } = true;

        public ICollection<ProductTag> ProductTags { get; set; }
        public ICollection<ProductGallery> ProductGallery { get; set; }
    }
}
