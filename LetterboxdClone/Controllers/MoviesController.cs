using LetterboxdClone.Data;
using LetterboxdClone.Middleware;
using LetterboxdClone.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace LetterboxdClone.Controllers
{
    [Route("api")]
    public class MoviesController : Controller
    {
        private readonly TmdbService _tmdbService;
        private readonly ApplicationDbContext _context;

        public MoviesController(TmdbService tmdbService, ApplicationDbContext context)
        {
            _tmdbService = tmdbService;
            _context = context;
        }

        // GET: /api/movies/
        [HttpGet("movies")]
        public async Task<IActionResult> GetPopularMovies()
        {
            try
            {
                var movies = await _tmdbService.GetPopularMoviesAsync();
                return Json(movies);
            }
            catch (Exception e)
            {
                Console.WriteLine($"/api/movies/ error: {e.Message}");
                return StatusCode(500, new { error = "Something went wrong" });
            }
        }

        // GET: /api/genres/
        [HttpGet("genres")]
        public async Task<IActionResult> GetGenres()
        {
            try
            {
                var genres = await _tmdbService.GetGenresAsync();
                return Json(genres);
            }
            catch (Exception e)
            {
                Console.WriteLine($"/api/genres/ error: {e.Message}");
                return StatusCode(500, new { error = "Something went wrong" });
            }
        }

        // GET: /api/movies/search/?q=query
        [HttpGet("movies/search")]
        public async Task<IActionResult> SearchMovies([FromQuery] string q)
        {
            if (string.IsNullOrWhiteSpace(q))
            {
                return Json(new List<object>());
            }

            try
            {
                var movies = await _tmdbService.SearchMoviesAsync(q);
                return Json(movies);
            }
            catch (Exception e)
            {
                Console.WriteLine($"/api/movies/search/ error: {e.Message}");
                return StatusCode(500, new { error = "Failed to search movies", detail = e.Message });
            }
        }

        // GET: /api/genres/{genreId}/movies/
        [HttpGet("genres/{genreId}/movies")]
        public async Task<IActionResult> GetGenreMovies(int genreId)
        {
            try
            {
                var movies = await _tmdbService.GetMoviesByGenreAsync(genreId);
                return Json(movies);
            }
            catch (Exception e)
            {
                Console.WriteLine($"/api/genres/{genreId}/movies/ error: {e.Message}");
                return StatusCode(500, new { error = "Something went wrong" });
            }
        }

        // GET: /api/movie/{tmdbId}/
        [HttpGet("movie/{tmdbId}")]
        public async Task<IActionResult> GetMovieDetails(int tmdbId)
        {
            try
            {
                var movie = await _tmdbService.GetMovieDetailsAsync(tmdbId);
                if (movie == null)
                {
                    return StatusCode(404, new { error = "Movie not found" });
                }
                return Json(movie);
            }
            catch (Exception e)
            {
                Console.WriteLine($"/api/movie/{tmdbId}/ error: {e.Message}");
                return StatusCode(500, new { error = e.Message });
            }
        }
    }
}