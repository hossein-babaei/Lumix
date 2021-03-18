using Lumix.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace Lumix.Data
{
    public class Banner
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "پیوند")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string Url { get; set; } = "#";

        [StringLength(50)]
        public string Image { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(64, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "توضیحات")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(128, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Description { get; set; }

        [Display(Name = "عنوان دکمه")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(64, MinimumLength = 3, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string ButtonText { get; set; }

        [Display(Name = "نوع")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public byte Type { get; set; } = (byte)BannerType.HomePageMiddle;

        [Display(Name = "ترتیب")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public byte Sort { get; set; }
    }
}
