using Lumix.Data;
using Lumix.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Lumix.Components
{
    public class Footer : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public Footer(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            return View("Footer", await _context.Config.AsNoTracking().Select(a => new FooterVM
            {
                Address = a.Address,
                Aparat = a.Aparat,
                Email = a.Email,
                Facebook = a.Facebook,
                Google = a.Google,
                Instagram = a.Instagram,
                Mobile = a.Mobile,
                Mobile2 = a.Mobile2,
                PostalCode = a.PostalCode,
                Tel = a.Tel,
                Tel2 = a.Tel2,
                Telegram = a.Telegram,
                Twitter = a.Twitter,
                Whatsapp = a.Whatsapp,
                Youtube = a.Youtube,
                SiteName = a.SiteName
            }).FirstAsync());
        }
    }
}
