using System.ComponentModel.DataAnnotations;

namespace Lumix.Data
{
    public class MainMenu
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "عنوان")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        [StringLength(256, MinimumLength = 2, ErrorMessage = "{0} باید بین {2} تا {1} کاراکتر باشد.")]
        public string Title { get; set; }

        [Display(Name = "پیوند")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public string Link { get; set; } = "#";

        [Display(Name = "والد")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int ParentId { get; set; } = 0;

        [Display(Name = "ترتیب")]
        [Required(ErrorMessage = "پر کردن {0} الزامی است.")]
        public int Sort { get; set; }
    }
}
