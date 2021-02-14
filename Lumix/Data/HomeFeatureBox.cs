using Lumix.Models;
using System.ComponentModel.DataAnnotations;

namespace Lumix.Data
{
    public class HomeFeatureBox
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "لوگو (svg)")]
        [StringLength(50)]
        public string Logo { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(128, MinimumLength = 2, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "نوع تگ هدینگ")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public byte TagType { get; set; } = (byte)HeadingTagType.h4;

        [Display(Name = "ترتیب")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int Sort { get; set; }
    }
}
