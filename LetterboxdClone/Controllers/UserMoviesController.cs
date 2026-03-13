using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LetterboxdClone.Models;
using LetterboxdClone.Data;
using LetterboxdClone.Middleware;
using LetterboxdClone.Services;
using System.Text.Json;

namespace LetterboxdClone.Controllers
{
    [Route("api")]
    [CustomLoginRequired]
    public class UserMoviesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly TmdbService _tmdbService;

        public UserMoviesController(ApplicationDbContext context, TmdbService tmdbService)
        {
            _context = context;
            _tmdbService = tmdbService;
        }

        // Helper to get current user
        private UsersData? GetCurrentUser()
        {
            return UserHelper.GetCurrentUser(HttpContext, _context);
        }

        #region Watched Movies (UserMdata)

        // POST: /api/your-movies/add/
        [HttpPost("your-movies/add")]
        public async Task<IActionResult> AddWatchedMovie()
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return Unauthorized(new { success = false, error = "Authentication required." });
            }

            try
            {
                // Read request body manually to avoid JSON parsing errors
                string requestBody = await new StreamReader(Request.Body).ReadToEndAsync();
                var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(requestBody);

                if (data == null)
                {
                    return Json(new { success = false, error = "Invalid request data." });
                }

                // Safely extract values
                int tmdbId = 0;
                int rating = 0;
                bool force = false;

                if (data.ContainsKey("tmdb_id") && data["tmdb_id"].ValueKind == JsonValueKind.Number)
                    tmdbId = data["tmdb_id"].GetInt32();
                else if (data.ContainsKey("tmdb_id") && data["tmdb_id"].ValueKind == JsonValueKind.String)
                    int.TryParse(data["tmdb_id"].GetString(), out tmdbId);

                if (data.ContainsKey("rating") && data["rating"].ValueKind == JsonValueKind.Number)
                    rating = data["rating"].GetInt32();
                else if (data.ContainsKey("rating") && data["rating"].ValueKind == JsonValueKind.String)
                    int.TryParse(data["rating"].GetString(), out rating);

                if (data.ContainsKey("force"))
                {
                    if (data["force"].ValueKind == JsonValueKind.True || data["force"].ValueKind == JsonValueKind.False)
                        force = data["force"].GetBoolean();
                    else if (data["force"].ValueKind == JsonValueKind.String)
                        bool.TryParse(data["force"].GetString(), out force);
                }

                if (tmdbId == 0)
                {
                    return Json(new { success = false, error = "Movie ID is required." });
                }

                if (rating < 1 || rating > 10)
                {
                    return Json(new { success = false, error = "Rating must be 1-10." });
                }

                // Remove from watchlist if present
                var watchlistItem = await _context.Watchlist
                    .FirstOrDefaultAsync(w => w.UserId == user.Id && w.MovieId == tmdbId);
                if (watchlistItem != null)
                {
                    _context.Watchlist.Remove(watchlistItem);
                }

                // Check if user has already watched this movie
                var existingCount = await _context.WatchedMovies
                    .CountAsync(w => w.UserId == user.Id && w.MovieId == tmdbId);

                if (existingCount > 0 && !force)
                {
                    return Json(new
                    {
                        success = false,
                        already_watched = true,
                        watch_count = existingCount,
                        message = $"You have already logged this movie {existingCount} time(s). Do you want to log it as watched again?"
                    });
                }

                // Create new watched entry
                var watchedMovie = new UserMdata
                {
                    UserId = user.Id,
                    MovieId = tmdbId,
                    Rating = rating,
                    WatchedAt = DateTime.UtcNow
                };

                _context.WatchedMovies.Add(watchedMovie);
                await _context.SaveChangesAsync();

                var newCount = existingCount + 1;
                return Json(new
                {
                    success = true,
                    message = $"Movie logged successfully! (Watch #{newCount})"
                });
            }
            catch (Exception e)
            {
                Console.WriteLine($"[ADD WATCHED ERROR] {e}");
                return Json(new { success = false, error = "Failed to add movie. Please try again." });
            }
        }

        // GET: /api/your-movies/
        [HttpGet("your-movies")]
        public async Task<IActionResult> GetUserWatchedMovies()
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return Unauthorized(new { success = false, error = "Authentication required." });
            }

            try
            {
                Console.WriteLine("DEBUG: api_get_user_watched_movies called");

                var watchedEntries = await _context.WatchedMovies
                    .Where(w => w.UserId == user.Id)
                    .OrderByDescending(w => w.WatchedAt)
                    .ToListAsync();

                Console.WriteLine($"DEBUG: UserMdata entries count: {watchedEntries.Count}");

                var movies = new List<object>();
                foreach (var entry in watchedEntries)
                {
                    try
                    {
                        var movie = await _tmdbService.GetMovieDetailsAsync(entry.MovieId);
                        if (movie != null)
                        {
                            movies.Add(new
                            {
                                id = movie.Id,
                                title = movie.Title,
                                poster = movie.Poster,
                                release_date = movie.ReleaseDate,
                                description = movie.Overview,
                                rating = movie.VoteAverage,
                                user_rating = entry.Rating,
                                watched_at = entry.WatchedAt,
                                entry_id = entry.Id
                            });
                        }
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine($"DEBUG: TMDB fetch error for movie {entry.MovieId}: {e.Message}");
                        // Add placeholder data
                        movies.Add(new
                        {
                            id = entry.MovieId,
                            title = "Movie details unavailable",
                            poster = "",
                            release_date = "",
                            description = "Unable to fetch movie details from TMDB",
                            rating = 0,
                            user_rating = entry.Rating,
                            watched_at = entry.WatchedAt,
                            entry_id = entry.Id
                        });
                    }
                }

                Console.WriteLine($"DEBUG: movies to return: {movies.Count}");
                return Json(new { success = true, movies });
            }
            catch (Exception e)
            {
                Console.WriteLine($"[GET WATCHED ERROR] {e}");
                return Json(new { success = false, error = "Failed to load watched movies." });
            }
        }

        // POST: /api/your-movies/remove/
        [HttpPost("your-movies/remove")]
        public async Task<IActionResult> RemoveWatchedMovie()
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return Unauthorized(new { success = false, error = "Authentication required." });
            }

            try
            {
                string requestBody = await new StreamReader(Request.Body).ReadToEndAsync();
                var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(requestBody);

                if (data == null || !data.ContainsKey("entry_id"))
                {
                    return Json(new { success = false, error = "Entry ID required." });
                }

                int entryId = 0;
                if (data["entry_id"].ValueKind == JsonValueKind.Number)
                    entryId = data["entry_id"].GetInt32();
                else if (data["entry_id"].ValueKind == JsonValueKind.String)
                    int.TryParse(data["entry_id"].GetString(), out entryId);

                if (entryId == 0)
                {
                    return Json(new { success = false, error = "Invalid entry ID." });
                }

                var watchedEntry = await _context.WatchedMovies
                    .FirstOrDefaultAsync(w => w.UserId == user.Id && w.Id == entryId);

                if (watchedEntry == null)
                {
                    return NotFound(new { success = false, error = "Watched entry not found." });
                }

                // Get movie title for response
                string movieTitle = "Unknown Movie";
                try
                {
                    var movie = await _tmdbService.GetMovieDetailsAsync(watchedEntry.MovieId);
                    if (movie != null)
                    {
                        movieTitle = movie.Title;
                    }
                }
                catch { }

                _context.WatchedMovies.Remove(watchedEntry);
                await _context.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = $"\"{movieTitle}\" removed from your watched movies."
                });
            }
            catch (Exception e)
            {
                Console.WriteLine($"DEBUG: api_remove_watched_movie error: {e}");
                return Json(new { success = false, error = "Failed to remove movie." });
            }
        }

        // GET: /api/your-movies/{tmdbId}/overall/
        [HttpGet("your-movies/{tmdbId}/overall")]
        public IActionResult GetMovieOverallRating(int tmdbId)
        {
            try
            {
                var ratings = _context.WatchedMovies.Where(w => w.MovieId == tmdbId);

                if (!ratings.Any())
                {
                    return Json(new { success = true, average = (double?)null, count = 0 });
                }

                var avg = ratings.Average(r => r.Rating);
                var count = ratings.Count();

                return Json(new { success = true, average = Math.Round(avg, 2), count });
            }
            catch (Exception e)
            {
                Console.WriteLine($"[OVERALL RATING ERROR] {e}");
                return Json(new { success = false, error = "Failed to get rating." });
            }
        }

        #endregion

        #region Watchlist (UserWdata)

        // GET: /api/watchlist/
        [HttpGet("watchlist")]
        public async Task<IActionResult> GetWatchlist()
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return Unauthorized(new { success = false, error = "Authentication required." });
            }

            try
            {
                Console.WriteLine("DEBUG: api_get_watchlist called");

                var watchlistItems = await _context.Watchlist
                    .Where(w => w.UserId == user.Id)
                    .ToListAsync();

                Console.WriteLine($"DEBUG: UserWdata items: {watchlistItems.Count}");

                var movies = new List<object>();
                foreach (var item in watchlistItems)
                {
                    try
                    {
                        var movie = await _tmdbService.GetMovieDetailsAsync(item.MovieId);
                        if (movie != null)
                        {
                            movies.Add(new
                            {
                                id = movie.Id,
                                title = movie.Title,
                                poster = movie.Poster,
                                release_date = movie.ReleaseDate,
                                description = movie.Overview,
                                rating = movie.VoteAverage,
                                added_at = item.AddedAt
                            });
                        }
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine($"DEBUG: TMDB fetch error for watchlist item {item.MovieId}: {e.Message}");
                        // Add placeholder data
                        movies.Add(new
                        {
                            id = item.MovieId,
                            title = "Movie details unavailable",
                            poster = "",
                            release_date = "",
                            description = "Unable to fetch movie details from TMDB",
                            rating = 0,
                            added_at = item.AddedAt
                        });
                    }
                }

                Console.WriteLine($"DEBUG: movies to return: {movies.Count}");
                return Json(new { success = true, movies });
            }
            catch (Exception e)
            {
                Console.WriteLine($"[GET WATCHLIST ERROR] {e}");
                return Json(new { success = false, error = "Failed to load watchlist." });
            }
        }

        // POST: /api/watchlist/add/
        [HttpPost("watchlist/add")]
        public async Task<IActionResult> AddToWatchlist()
        {
            Console.WriteLine("DEBUG: api_add_to_watchlist called");

            var user = GetCurrentUser();
            if (user == null)
            {
                return Unauthorized(new { success = false, error = "Authentication required." });
            }

            try
            {
                string requestBody = await new StreamReader(Request.Body).ReadToEndAsync();
                var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(requestBody);

                if (data == null || !data.ContainsKey("tmdb_id"))
                {
                    return Json(new { success = false, error = "Movie ID required." });
                }

                int tmdbId = 0;
                if (data["tmdb_id"].ValueKind == JsonValueKind.Number)
                    tmdbId = data["tmdb_id"].GetInt32();
                else if (data["tmdb_id"].ValueKind == JsonValueKind.String)
                    int.TryParse(data["tmdb_id"].GetString(), out tmdbId);

                if (tmdbId == 0)
                {
                    return Json(new { success = false, error = "Invalid movie ID." });
                }

                if (await _context.Watchlist.AnyAsync(w => w.UserId == user.Id && w.MovieId == tmdbId))
                {
                    return Json(new { success = false, error = "Movie already in watchlist." });
                }

                var watchlistItem = new UserWdata
                {
                    UserId = user.Id,
                    MovieId = tmdbId,
                    AddedAt = DateTime.UtcNow
                };

                _context.Watchlist.Add(watchlistItem);
                await _context.SaveChangesAsync();

                return Json(new { success = true });
            }
            catch (Exception e)
            {
                Console.WriteLine($"DEBUG: api_add_to_watchlist error: {e}");
                return Json(new { success = false, error = "Failed to add to watchlist." });
            }
        }

        // POST: /api/watchlist/remove/
        [HttpPost("watchlist/remove")]
        public async Task<IActionResult> RemoveFromWatchlist()
        {
            Console.WriteLine("DEBUG: api_remove_from_watchlist called");

            var user = GetCurrentUser();
            if (user == null)
            {
                return Unauthorized(new { success = false, error = "Authentication required." });
            }

            try
            {
                string requestBody = await new StreamReader(Request.Body).ReadToEndAsync();
                var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(requestBody);

                if (data == null || !data.ContainsKey("tmdb_id"))
                {
                    return Json(new { success = false, error = "Movie ID required." });
                }

                int tmdbId = 0;
                if (data["tmdb_id"].ValueKind == JsonValueKind.Number)
                    tmdbId = data["tmdb_id"].GetInt32();
                else if (data["tmdb_id"].ValueKind == JsonValueKind.String)
                    int.TryParse(data["tmdb_id"].GetString(), out tmdbId);

                if (tmdbId == 0)
                {
                    return Json(new { success = false, error = "Invalid movie ID." });
                }

                var watchlistItem = await _context.Watchlist
                    .FirstOrDefaultAsync(w => w.UserId == user.Id && w.MovieId == tmdbId);

                if (watchlistItem == null)
                {
                    return Json(new { success = false, error = "Movie not in watchlist." });
                }

                _context.Watchlist.Remove(watchlistItem);
                await _context.SaveChangesAsync();

                return Json(new { success = true });
            }
            catch (Exception e)
            {
                Console.WriteLine($"DEBUG: api_remove_from_watchlist error: {e}");
                return Json(new { success = false, error = "Failed to remove from watchlist." });
            }
        }

        #endregion

        #region Ratings

        // GET: /api/ratings/
        [HttpGet("ratings")]
        public async Task<IActionResult> GetUserRatings()
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return Unauthorized(new { success = false, error = "Authentication required." });
            }

            try
            {
                var ratings = await _context.MovieRatings
                    .Where(r => r.UserId == user.Id)
                    .ToListAsync();

                var movies = new List<object>();
                foreach (var rating in ratings)
                {
                    try
                    {
                        var movie = await _tmdbService.GetMovieDetailsAsync(rating.TmdbId);
                        if (movie != null)
                        {
                            movies.Add(new
                            {
                                id = movie.Id,
                                title = movie.Title,
                                poster = movie.Poster,
                                rating = rating.Rating,
                                rated_at = rating.RatedAt
                            });
                        }
                    }
                    catch { continue; }
                }

                return Json(new { success = true, movies });
            }
            catch (Exception e)
            {
                Console.WriteLine($"[GET RATINGS ERROR] {e}");
                return Json(new { success = false, error = "Failed to load ratings." });
            }
        }

        // POST: /api/ratings/rate/
        [HttpPost("ratings/rate")]
        public async Task<IActionResult> RateMovie()
        {
            var user = GetCurrentUser();
            if (user == null)
            {
                return Unauthorized(new { success = false, error = "Authentication required." });
            }

            try
            {
                string requestBody = await new StreamReader(Request.Body).ReadToEndAsync();
                var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(requestBody);

                if (data == null)
                {
                    return Json(new { success = false, error = "Invalid request data." });
                }

                int tmdbId = 0;
                int rating = 0;
                bool force = false;

                if (data.ContainsKey("tmdb_id") && data["tmdb_id"].ValueKind == JsonValueKind.Number)
                    tmdbId = data["tmdb_id"].GetInt32();
                if (data.ContainsKey("rating") && data["rating"].ValueKind == JsonValueKind.Number)
                    rating = data["rating"].GetInt32();
                if (data.ContainsKey("force"))
                    force = data["force"].ValueKind == JsonValueKind.True;

                if (tmdbId == 0 || rating == 0)
                {
                    return Json(new { success = false, error = "Movie ID and rating required." });
                }

                if (rating < 1 || rating > 10)
                {
                    return Json(new { success = false, error = "Rating must be 1-10." });
                }

                // Check if movie is already rated/watched
                var existingWatchedCount = await _context.WatchedMovies
                    .CountAsync(w => w.UserId == user.Id && w.MovieId == tmdbId);

                var existingRating = await _context.MovieRatings
                    .FirstOrDefaultAsync(r => r.UserId == user.Id && r.TmdbId == tmdbId);

                if ((existingWatchedCount > 0 || existingRating != null) && !force)
                {
                    var existingRatingValue = existingRating?.Rating ?? 0;
                    if (existingRating == null)
                    {
                        var recentEntry = await _context.WatchedMovies
                            .Where(w => w.UserId == user.Id && w.MovieId == tmdbId)
                            .OrderByDescending(w => w.WatchedAt)
                            .FirstOrDefaultAsync();
                        existingRatingValue = recentEntry?.Rating ?? 0;
                    }

                    return Json(new
                    {
                        success = false,
                        already_rated = true,
                        existing_rating = existingRatingValue,
                        watch_count = existingWatchedCount,
                        message = $"You have already rated this movie ({existingRatingValue}/10) and watched it {existingWatchedCount} time(s). Do you want to rate it again?"
                    });
                }

                // Update or create rating
                if (existingRating != null)
                {
                    existingRating.Rating = rating;
                    existingRating.RatedAt = DateTime.UtcNow;
                }
                else
                {
                    _context.MovieRatings.Add(new MovieRating
                    {
                        UserId = user.Id,
                        TmdbId = tmdbId,
                        Rating = rating
                    });
                }

                // Create new watched entry
                _context.WatchedMovies.Add(new UserMdata
                {
                    UserId = user.Id,
                    MovieId = tmdbId,
                    Rating = rating,
                    WatchedAt = DateTime.UtcNow
                });

                // Remove from watchlist if present
                var watchlistItem = await _context.Watchlist
                    .FirstOrDefaultAsync(w => w.UserId == user.Id && w.MovieId == tmdbId);
                if (watchlistItem != null)
                {
                    _context.Watchlist.Remove(watchlistItem);
                }

                await _context.SaveChangesAsync();

                var newWatchCount = await _context.WatchedMovies
                    .CountAsync(w => w.UserId == user.Id && w.MovieId == tmdbId);

                return Json(new
                {
                    success = true,
                    rating_created = existingRating == null,
                    watch_count = newWatchCount,
                    message = $"Movie rated successfully! (Watch #{newWatchCount})"
                });
            }
            catch (Exception e)
            {
                Console.WriteLine($"[RATE MOVIE ERROR] {e}");
                return Json(new { success = false, error = "Failed to rate movie." });
            }
        }

        #endregion
    }
}