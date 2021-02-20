using Lumix.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace Lumix.Components
{
    public class DesktopMenu : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public DesktopMenu(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            return View("DesktopMenu", await _context.MainMenu.AsNoTracking().ToListAsync());
        }
    }
}
