using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LetterboxdClone.Models;
using LetterboxdClone.Data;
using LetterboxdClone.Middleware;
using LetterboxdClone.Services;

namespace LetterboxdClone.Controllers
{
    [Route("api/lists")]
    [CustomLoginRequired]
    public class ListsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly TmdbService _tmdbService;

        public ListsController(ApplicationDbContext context, TmdbService tmdbService)
        {
            _context = context;
            _tmdbService = tmdbService;
        }

        // GET: /api/lists/
        [HttpGet("")]
        public async Task<IActionResult> GetUserLists()
        {
            var user = UserHelper.GetCurrentUser(HttpContext, _context);
            if (user == null)
            {
                return NotFound(new { error = "User not found" });
            }

            var lists = await _context.MovieLists
                .Where(l => l.UserId == user.Id)
                .Select(l => new { l.Id, l.Name, l.CreatedAt })
                .ToListAsync();

            return Json(new { lists });
        }

        // POST: /api/lists/create/
        [HttpPost("create")]
        public async Task<IActionResult> CreateList([FromForm] string name)
        {
            var user = UserHelper.GetCurrentUser(HttpContext, _context);
            if (user == null)
            {
                return NotFound(new { success = false, error = "User not found" });
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                return Json(new { success = false, error = "List name required." });
            }

            var list = new MovieList
            {
                Name = name,
                UserId = user.Id
            };

            _context.MovieLists.Add(list);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                list = new { list.Id, list.Name, list.CreatedAt }
            });
        }

        // GET: /api/lists/{listId}/
        [HttpGet("{listId}")]
        public async Task<IActionResult> GetListItems(int listId)
        {
            var user = UserHelper.GetCurrentUser(HttpContext, _context);
            if (user == null)
            {
                return NotFound(new { success = false, error = "User not found" });
            }

            var list = await _context.MovieLists
                .Include(l => l.Items)
                .FirstOrDefaultAsync(l => l.Id == listId && l.UserId == user.Id);

            if (list == null)
            {
                return Json(new { success = false, error = "List not found." });
            }

            var movies = new List<object>();
            foreach (var item in list.Items)
            {
                var movie = await _tmdbService.GetMovieDetailsAsync(item.TmdbId);
                if (movie != null)
                {
                    movies.Add(movie);
                }
            }

            return Json(new { success = true, movies });
        }

        // POST: /api/lists/{listId}/add/
        [HttpPost("{listId}/add")]
        public async Task<IActionResult> AddToList(int listId, [FromForm] int tmdb_id)
        {
            var user = UserHelper.GetCurrentUser(HttpContext, _context);
            if (user == null)
            {
                return NotFound(new { success = false, error = "User not found" });
            }

            var list = await _context.MovieLists
                .Include(l => l.Items)
                .FirstOrDefaultAsync(l => l.Id == listId && l.UserId == user.Id);

            if (list == null)
            {
                return Json(new { success = false, error = "List not found." });
            }

            if (list.Items.Any(i => i.TmdbId == tmdb_id))
            {
                return Json(new { success = false, error = "Movie already in list." });
            }

            list.Items.Add(new MovieListItem { TmdbId = tmdb_id });
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        // POST: /api/lists/{listId}/remove/
        [HttpPost("{listId}/remove")]
        public async Task<IActionResult> RemoveFromList(int listId, [FromForm] int tmdb_id)
        {
            var user = UserHelper.GetCurrentUser(HttpContext, _context);
            if (user == null)
            {
                return NotFound(new { success = false, error = "User not found" });
            }

            var list = await _context.MovieLists
                .Include(l => l.Items)
                .FirstOrDefaultAsync(l => l.Id == listId && l.UserId == user.Id);

            if (list == null)
            {
                return Json(new { success = false, error = "List not found." });
            }

            var item = list.Items.FirstOrDefault(i => i.TmdbId == tmdb_id);
            if (item != null)
            {
                _context.MovieListItems.Remove(item);
                await _context.SaveChangesAsync();
            }

            return Json(new { success = true });
        }
    }
}