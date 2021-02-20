using Lumix.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace Lumix.Components
{
    public class MobileMenu : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public MobileMenu(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            return View("MobileMenu", await _context.MainMenu.AsNoTracking().ToListAsync());
        }
    }
}
