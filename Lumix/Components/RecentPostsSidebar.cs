using Lumix.Data;
using Lumix.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Lumix.Components
{
    public class RecentPostsSidebar : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public RecentPostsSidebar(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            return View("RecentPostsSidebar", await _context.Blog.AsNoTracking().OrderByDescending(a => a.Date).Select(a => new BlogVM
            {
                Id = a.Id,
                Description = a.Description,
                Image = a.Image,
                Title = a.Title
            }).Take(3).ToListAsync());
        }
    }
}
