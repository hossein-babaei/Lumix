

using System.ComponentModel.DataAnnotations;

namespace Lumix.Data
{
    public class HomeCategoryBox
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "تصویر بزرگ")]
        [StringLength(50)]
        public string BigPicture { get; set; }

        [Display(Name = "تصویر کوچک")]
        [StringLength(50)]
        public string SmallPicture { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(128, MinimumLength = 2, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "پیوند")]
        public string Href { get; set; } = "#";

        [Display(Name = "ترتیب")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int Sort { get; set; }
    }
}
