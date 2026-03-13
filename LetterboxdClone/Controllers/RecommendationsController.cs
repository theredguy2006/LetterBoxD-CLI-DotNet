using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LetterboxdClone.Models;
using LetterboxdClone.Data;
using LetterboxdClone.Middleware;
using LetterboxdClone.Services;
using LetterboxdClone.Models.ViewModels;


namespace LetterboxdClone.Controllers
{

    public class RecommendationsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly TmdbService _tmdbService;

        public RecommendationsController(ApplicationDbContext context, TmdbService tmdbService)
        {
            _context = context;
            _tmdbService = tmdbService;
        }

        // GET: /recommendations/
        [Route("recommendations")]
        [CustomLoginRequired]
        public async Task<IActionResult> RecommendationsPage()
        {
            Console.WriteLine("[DEBUG] Simple recommendations page accessed");

            var user = UserHelper.GetCurrentUser(HttpContext, _context);
            if (user == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            // Get user's watched movies count
            var watchedMoviesCount = await _context.WatchedMovies
                .CountAsync(w => w.UserId == user.Id);

            Console.WriteLine($"[DEBUG] User has watched {watchedMoviesCount} movies");

            var viewModel = new RecommendationsPageViewModel
            {
                WatchedMoviesCount = watchedMoviesCount,
                MinMoviesRequired = 5
            };

            // Check if user has watched enough movies
            if (watchedMoviesCount < 5)
            {
                viewModel.InsufficientData = true;
                viewModel.MoviesNeeded = 5 - watchedMoviesCount;
                Console.WriteLine($"[DEBUG] Insufficient data, need {viewModel.MoviesNeeded} more movies");
                // ADD THIS DEBUG BLOCK
                Console.WriteLine("===== RECOMMENDATIONS DEBUG =====");
                Console.WriteLine($"ViewModel null? {viewModel == null}");
                Console.WriteLine($"Watched count: {viewModel?.WatchedMoviesCount}");
                Console.WriteLine($"Insufficient data: {viewModel?.InsufficientData}");
                Console.WriteLine($"Recommendations count: {viewModel?.Recommendations?.Count}");
                if (viewModel?.Recommendations?.Any() == true)
                {
                    Console.WriteLine($"First recommendation: {viewModel.Recommendations[0].Title}");
                }
                Console.WriteLine($"=================================");

                // THEN the existing return
                // ADD THIS DEBUG BLOCK
                Console.WriteLine("===== RECOMMENDATIONS DEBUG =====");
                Console.WriteLine($"ViewModel null? {viewModel == null}");
                Console.WriteLine($"Watched count: {viewModel?.WatchedMoviesCount}");
                Console.WriteLine($"Insufficient data: {viewModel?.InsufficientData}");
                Console.WriteLine($"Recommendations count: {viewModel?.Recommendations?.Count}");
                if (viewModel?.Recommendations?.Any() == true)
                {
                    Console.WriteLine($"First recommendation: {viewModel.Recommendations[0].Title}");
                }
                Console.WriteLine($"=================================");

                // THEN the existing return
                return View("~/Views/Home/Recommendations.cshtml", viewModel);
            }

            try
            {
                // Get recommendations
                var recommendations = await GetApiRecommendations(user);
                viewModel.Recommendations = recommendations;
                Console.WriteLine($"[DEBUG] Generated {recommendations.Count} API-based recommendations");
            }
            catch (Exception e)
            {
                Console.WriteLine($"[RECOMMENDATIONS ERROR] {e}");
                viewModel.Error = "Sorry, we couldn't generate recommendations right now. Please try again later.";
            }

            return View("~/Views/Home/Recommendations.cshtml", viewModel);
        }

        // GET: /api/recommendations/get/
        [HttpGet("api/recommendations/get")]
        [CustomLoginRequired]
        public async Task<IActionResult> GetRecommendationsApi()
        {
            var user = UserHelper.GetCurrentUser(HttpContext, _context);
            if (user == null)
            {
                return Unauthorized(new { error = "Authentication required" });
            }

            try
            {
                var watchedMoviesCount = await _context.WatchedMovies
                    .CountAsync(w => w.UserId == user.Id);

                if (watchedMoviesCount < 5)
                {
                    return Json(new
                    {
                        success = false,
                        watched_movies_count = watchedMoviesCount,
                        movies_needed = 5 - watchedMoviesCount,
                        message = $"You need to watch {5 - watchedMoviesCount} more movies to get recommendations."
                    });
                }

                var recommendations = await GetApiRecommendations(user);

                return Json(new
                {
                    success = true,
                    watched_movies_count = watchedMoviesCount,
                    recommendations = recommendations.Select(r => new
                    {
                        id = r.Id,
                        title = r.Title,
                        poster = r.Poster,
                        overview = r.Overview,
                        rating = r.Rating,
                        overall_rating = r.OverallRating,
                        release_date = r.ReleaseDate,
                        genres = r.Genres,
                        director = r.Director,
                        writer = r.Writer,
                        runtime = r.Runtime
                    }),
                    ml_used = false,
                    explanation = "Based on your movie preferences and popular movies",
                    total_recommendations = recommendations.Count
                });
            }
            catch (Exception e)
            {
                Console.WriteLine($"[RECOMMENDATIONS API ERROR] {e}");
                return StatusCode(500, new
                {
                    success = false,
                    error = "Failed to generate recommendations. Please try again later."
                });
            }
        }

        private async Task<List<RecommendationViewModel>> GetApiRecommendations(UsersData user)
        {
            // Get user's watched movies with ratings
            var watchedMovies = await _context.WatchedMovies
                .Where(w => w.UserId == user.Id)
                .Select(w => new { w.MovieId, w.Rating })
                .ToListAsync();

            if (!watchedMovies.Any())
            {
                return new List<RecommendationViewModel>();
            }

            var watchedIds = watchedMovies.Select(w => w.MovieId).ToHashSet();
            var userGenres = new List<int>();

            // Get genres from user's highly rated movies (rating >= 7)
            foreach (var movie in watchedMovies.Where(m => m.Rating >= 7))
            {
                try
                {
                    var details = await _tmdbService.GetMovieDetailsAsync(movie.MovieId);
                    if (details != null)
                    {
                        userGenres.AddRange(details.Genres.Select(g => g.Id));
                    }
                }
                catch { continue; }
            }

            // Get recommendations based on genres
            var recommendations = await _tmdbService.GetRecommendationsByGenreAsync(userGenres, watchedIds.ToList());

            // Convert to ViewModel
            return recommendations.Select(m => new RecommendationViewModel
            {
                Id = m.Id,
                Title = m.Title,
                Genres = m.Genres.Select(g => g.Name).ToList(),
                Rating = m.VoteAverage,
                OverallRating = m.VoteAverage,
                ReleaseDate = m.ReleaseDate,
                Poster = m.Poster,
                Overview = m.Overview,
                Director = m.Director,
                Writer = m.Writer,
                Runtime = m.Runtime
            }).ToList();
        }

        // GET: /api/recommendations/
        [HttpGet("api/recommendations")]
        [CustomLoginRequired]
        public async Task<IActionResult> ApiRecommendations()
        {
            var user = UserHelper.GetCurrentUser(HttpContext, _context);
            if (user == null)
            {
                return Unauthorized(new { success = false, message = "Authentication required." });
            }

            try
            {
                var watchedCount = await _context.WatchedMovies
                    .CountAsync(w => w.UserId == user.Id);

                if (watchedCount < 5)
                {
                    return Json(new
                    {
                        success = false,
                        message = $"Watch at least 5 movies to get recommendations! You have watched {watchedCount} movies."
                    });
                }

                var recommendations = await GetApiRecommendations(user);

                if (!recommendations.Any())
                {
                    return Json(new { success = false, message = "No recommendations found." });
                }

                return Json(new
                {
                    success = true,
                    recommendations = recommendations.Select(r => new
                    {
                        id = r.Id,
                        title = r.Title,
                        poster = r.Poster,
                        overview = r.Overview,
                        rating = r.Rating,
                        overall_rating = r.OverallRating,
                        release_date = r.ReleaseDate,
                        genres = r.Genres,
                        director = r.Director,
                        writer = r.Writer,
                        runtime = r.Runtime
                    }),
                    message = $"Found {recommendations.Count} recommendations based on popular movies!"
                });
            }
            catch (Exception e)
            {
                Console.WriteLine($"[API RECOMMENDATIONS ERROR] {e}");
                return StatusCode(500, new { success = false, message = "Failed to generate recommendations." });
            }
        }
    }
}