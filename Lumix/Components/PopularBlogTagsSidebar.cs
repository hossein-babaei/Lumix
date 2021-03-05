using Lumix.Data;
using Lumix.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace Lumix.Components
{
    public class PopularBlogTagsSidebar:ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public PopularBlogTagsSidebar(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            return View("PopularBlogTagsSidebar", await _context.Tags.AsNoTracking().Where(a => a.Type.Equals((byte)TagType.Blog)).OrderByDescending(a => a.Clicks).Select(a => new TagVM
            {
                Id = a.Id,
                Route = a.UniqueName,
                Title = a.Name
            }).ToListAsync());
        }
    }
}
