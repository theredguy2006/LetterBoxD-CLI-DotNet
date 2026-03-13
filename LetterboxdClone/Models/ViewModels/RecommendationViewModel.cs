using System;
using System.Collections.Generic;

namespace LetterboxdClone.Models.ViewModels
{
    public class RecommendationViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Poster { get; set; } = string.Empty;
        public string Overview { get; set; } = string.Empty;
        public double Rating { get; set; }
        public double? OverallRating { get; set; }
        public string ReleaseDate { get; set; } = string.Empty;
        public List<string> Genres { get; set; } = new();
        public string Director { get; set; } = "N/A";
        public string Writer { get; set; } = "N/A";
        public string Runtime { get; set; } = "N/A";
    }

    public class RecommendationsPageViewModel
    {
        public bool InsufficientData { get; set; }
        public int WatchedMoviesCount { get; set; }
        public int MoviesNeeded { get; set; }
        public int MinMoviesRequired { get; set; } = 5;
        public string? Error { get; set; }
        public List<RecommendationViewModel> Recommendations { get; set; } = new();
        public bool MlUsed { get; set; }
        public string Explanation { get; set; } = "Based on your movie preferences and popular movies";
    }
}