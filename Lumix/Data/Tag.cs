using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Lumix.Data
{
    [Index(nameof(UniqueName), IsUnique = true)]
    public class Tag
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "نوع")]
        public byte Type { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 2, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Name { get; set; }

        [Display(Name = "عنوان مسیر (انگلیسی)")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 2, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string UniqueName { get; set; }

        [Display(Name = "محتوای صفحه")]
        public string PageContent { get; set; }

        [Display(Name = "عنوان متا")]
        [StringLength(256, MinimumLength = 30, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string MetaTitle { get; set; }

        [Display(Name = "توضیحات متا")]
        [StringLength(256, MinimumLength = 50, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string MetaDesc { get; set; }

        [Display(Name = "توسط ربات های جستجو دیده شود؟")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public bool IndexMeta { get; set; }

        [Display(Name = "کلیک ها")]
        public int Clicks { get; set; } = 0;

        public ICollection<ProductTag> ProductTags { get; set; }
    }
}
