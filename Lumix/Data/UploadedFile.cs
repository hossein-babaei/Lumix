using System.ComponentModel.DataAnnotations;

namespace Lumix.Data
{
    public class UploadedFile
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "نام")]
        [StringLength(50)]
        [Required(ErrorMessage = "لطفا {0} را وارد کنید")]
        public string Name { get; set; }

        [Display(Name = "فرمت")]
        [StringLength(10)]
        [Required(ErrorMessage = "لطفا {0} را وارد کنید")]
        public string Extension { get; set; }

        [Display(Name = "نوع فایل")]
        [Required(ErrorMessage = "لطفا {0} را وارد کنید")]
        public byte Type { get; set; }
    }
}
