using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Lumix.Data
{
    public class ApplicationUser : IdentityUser
    {
        [PersonalData]
        [StringLength(128, MinimumLength = 2)]
        public string Firstname { get; set; }

        [PersonalData]
        [StringLength(128, MinimumLength = 2)]
        public string Lastname { get; set; }

        public DateTime? Birth { get; set; }

        public DateTime RegisterDate { get; set; } = DateTime.Now;

        [StringLength(256)]
        public string LockoutReason { get; set; }

        public ICollection<Blog> Posts { get; set; }
    }
}
