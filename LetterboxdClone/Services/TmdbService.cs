using Newtonsoft.Json.Linq;
using System.Net.Http.Headers;

namespace LetterboxdClone.Services
{
    public class TmdbService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;

        public TmdbService(IHttpClientFactory httpClientFactory, string apiKey)
        {
            _httpClient = httpClientFactory.CreateClient("TMDB");
            _apiKey = apiKey;
        }

        // Fetch popular movies (like api_movies in Django)
        public async Task<List<MovieDto>> GetPopularMoviesAsync(int page = 1)
        {
            try
            {
                var response = await _httpClient.GetAsync($"movie/popular?api_key={_apiKey}&language=en-US&page={page}");
                if (!response.IsSuccessStatusCode)
                    return new List<MovieDto>();

                var content = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(content);
                var results = json["results"] as JArray;

                var movies = new List<MovieDto>();
                if (results != null)
                {
                    foreach (var m in results)
                    {
                        movies.Add(new MovieDto
                        {
                            Id = m["id"]?.Value<int>() ?? 0,
                            Title = m["title"]?.Value<string>() ?? "",
                            Description = m["overview"]?.Value<string>() ?? "",
                            Poster = m["poster_path"]?.Value<string>() != null
                                ? $"https://image.tmdb.org/t/p/w500{m["poster_path"]?.Value<string>()}"
                                : "",
                            Rating = m["vote_average"]?.Value<double>() ?? 0,
                            ReleaseDate = m["release_date"]?.Value<string>() ?? ""
                        });
                    }
                }
                return movies;
            }
            catch
            {
                return new List<MovieDto>();
            }
        }

        // Fetch movie genres (like api_genres in Django)
        public async Task<List<GenreDto>> GetGenresAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"genre/movie/list?api_key={_apiKey}&language=en-US");
                if (!response.IsSuccessStatusCode)
                    return new List<GenreDto>();

                var content = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(content);
                var results = json["genres"] as JArray;

                var genres = new List<GenreDto>();
                if (results != null)
                {
                    foreach (var g in results)
                    {
                        genres.Add(new GenreDto
                        {
                            Id = g["id"]?.Value<int>() ?? 0,
                            Name = g["name"]?.Value<string>() ?? ""
                        });
                    }
                }
                return genres;
            }
            catch
            {
                return new List<GenreDto>();
            }
        }

        // Search movies (like api_movies_search in Django)
        public async Task<List<MovieDto>> SearchMoviesAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return new List<MovieDto>();

            try
            {
                var response = await _httpClient.GetAsync($"search/movie?api_key={_apiKey}&language=en-US&query={Uri.EscapeDataString(query)}");
                if (!response.IsSuccessStatusCode)
                    return new List<MovieDto>();

                var content = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(content);
                var results = json["results"] as JArray;

                var movies = new List<MovieDto>();
                if (results != null)
                {
                    foreach (var m in results)
                    {
                        movies.Add(new MovieDto
                        {
                            Id = m["id"]?.Value<int>() ?? 0,
                            Title = m["title"]?.Value<string>() ?? "",
                            Description = m["overview"]?.Value<string>() ?? "",
                            Poster = m["poster_path"]?.Value<string>() != null
                                ? $"https://image.tmdb.org/t/p/w500{m["poster_path"]?.Value<string>()}"
                                : "",
                            Rating = m["vote_average"]?.Value<double>() ?? 0,
                            ReleaseDate = m["release_date"]?.Value<string>() ?? ""
                        });
                    }
                }
                return movies;
            }
            catch
            {
                return new List<MovieDto>();
            }
        }

        // Get movies by genre (like api_genre_movies in Django)
        public async Task<List<MovieDto>> GetMoviesByGenreAsync(int genreId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"discover/movie?api_key={_apiKey}&with_genres={genreId}&sort_by=popularity.desc");
                if (!response.IsSuccessStatusCode)
                    return new List<MovieDto>();

                var content = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(content);
                var results = json["results"] as JArray;

                var movies = new List<MovieDto>();
                if (results != null)
                {
                    foreach (var m in results)
                    {
                        movies.Add(new MovieDto
                        {
                            Id = m["id"]?.Value<int>() ?? 0,
                            Title = m["title"]?.Value<string>() ?? "",
                            Description = m["overview"]?.Value<string>() ?? "",
                            Poster = m["poster_path"]?.Value<string>() != null
                                ? $"https://image.tmdb.org/t/p/w500{m["poster_path"]?.Value<string>()}"
                                : "",
                            Rating = m["vote_average"]?.Value<double>() ?? 0,
                            ReleaseDate = m["release_date"]?.Value<string>() ?? ""
                        });
                    }
                }
                return movies;
            }
            catch
            {
                return new List<MovieDto>();
            }
        }

        // Get movie details (like api_movie_detail in Django)
        public async Task<MovieDetailDto?> GetMovieDetailsAsync(int tmdbId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"movie/{tmdbId}?api_key={_apiKey}&language=en-US");
                if (!response.IsSuccessStatusCode)
                    return null;

                var content = await response.Content.ReadAsStringAsync();
                var m = JObject.Parse(content);

                var genres = new List<GenreDto>();
                var genreArray = m["genres"] as JArray;
                if (genreArray != null)
                {
                    foreach (var g in genreArray)
                    {
                        genres.Add(new GenreDto
                        {
                            Id = g["id"]?.Value<int>() ?? 0,
                            Name = g["name"]?.Value<string>() ?? ""
                        });
                    }
                }

                return new MovieDetailDto
                {
                    Id = m["id"]?.Value<int>() ?? 0,
                    Title = m["title"]?.Value<string>() ?? "",
                    PosterPath = m["poster_path"]?.Value<string>(),
                    ReleaseDate = m["release_date"]?.Value<string>() ?? "",
                    Overview = m["overview"]?.Value<string>() ?? "",
                    VoteAverage = m["vote_average"]?.Value<double>() ?? 0,
                    Genres = genres
                };
            }
            catch
            {
                return null;
            }
        }

        // Get movie recommendations based on user's watched movies (like in Django)
        public async Task<List<MovieDetailDto>> GetRecommendationsByGenreAsync(List<int> genreIds, List<int> watchedIds, int limit = 12)
        {
            var recommendations = new List<MovieDetailDto>();
            var recommendedIds = new HashSet<int>();

            if (genreIds.Count == 0)
            {
                genreIds = new List<int> { 18, 28, 35, 80, 53 }; // Drama, Action, Comedy, Crime, Thriller
            }

            foreach (var genreId in genreIds.Take(3))
            {
                for (int page = 1; page <= 3; page++)
                {
                    try
                    {
                        var response = await _httpClient.GetAsync(
                            $"discover/movie?api_key={_apiKey}&with_genres={genreId}&sort_by=vote_average.desc&vote_count.gte=500&page={page}");

                        if (!response.IsSuccessStatusCode)
                            continue;

                        var content = await response.Content.ReadAsStringAsync();
                        var json = JObject.Parse(content);
                        var results = json["results"] as JArray;

                        if (results != null)
                        {
                            foreach (var m in results)
                            {
                                var id = m["id"]?.Value<int>() ?? 0;
                                if (!watchedIds.Contains(id) && !recommendedIds.Contains(id) && recommendations.Count < limit)
                                {
                                    var details = await GetMovieDetailsAsync(id);
                                    if (details != null)
                                    {
                                        // Add director and writer info
                                        var credits = await GetMovieCreditsAsync(id);
                                        details.Director = credits.Director;
                                        details.Writer = credits.Writer;
                                        recommendations.Add(details);
                                        recommendedIds.Add(id);
                                    }
                                }
                                if (recommendations.Count >= limit) break;
                            }
                        }
                        if (recommendations.Count >= limit) break;
                    }
                    catch { continue; }
                }
                if (recommendations.Count >= limit) break;
            }

            // If still need more, get popular movies
            if (recommendations.Count < limit)
            {
                var popular = await GetPopularMoviesAsync();
                foreach (var movie in popular)
                {
                    if (!watchedIds.Contains(movie.Id) && !recommendedIds.Contains(movie.Id) && recommendations.Count < limit)
                    {
                        var details = await GetMovieDetailsAsync(movie.Id);
                        if (details != null)
                        {
                            var credits = await GetMovieCreditsAsync(movie.Id);
                            details.Director = credits.Director;
                            details.Writer = credits.Writer;
                            recommendations.Add(details);
                            recommendedIds.Add(movie.Id);
                        }
                    }
                }
            }

            return recommendations;
        }

        // Get movie credits (for director/writer info) - FIXED VERSION
        public async Task<(string Director, string Writer)> GetMovieCreditsAsync(int tmdbId)
        {
            string director = "N/A";
            string writer = "N/A";

            try
            {
                var response = await _httpClient.GetAsync($"movie/{tmdbId}/credits?api_key={_apiKey}");
                if (!response.IsSuccessStatusCode)
                    return (director, writer);  // Always return the tuple, not null

                var content = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(content);
                var crew = json["crew"] as JArray;

                if (crew != null)
                {
                    foreach (var person in crew)
                    {
                        var job = person["job"]?.Value<string>() ?? "";
                        var name = person["name"]?.Value<string>() ?? "";

                        if (job == "Director")
                            director = name;
                        else if (job == "Screenplay" || job == "Writer" || job == "Story")
                            writer = name;
                    }
                }
            }
            catch
            {
                // Return default values on error
            }

            return (director, writer);  // Always return the tuple, never null
        }
    }

    // DTO Classes
    public class MovieDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Poster { get; set; } = "";
        public double Rating { get; set; }
        public string ReleaseDate { get; set; } = "";
    }

    public class GenreDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    public class MovieDetailDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string? PosterPath { get; set; }
        public string Poster => PosterPath != null ? $"https://image.tmdb.org/t/p/w500{PosterPath}" : "";
        public string ReleaseDate { get; set; } = "";
        public string Overview { get; set; } = "";
        public double VoteAverage { get; set; }
        public List<GenreDto> Genres { get; set; } = new();
        public string Director { get; set; } = "N/A";
        public string Writer { get; set; } = "N/A";
        public string Runtime { get; set; } = "N/A";
    }
}