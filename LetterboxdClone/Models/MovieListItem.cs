using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LetterboxdClone.Models
{
    public class MovieListItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MovieListId { get; set; }

        [ForeignKey("MovieListId")]
        public MovieList MovieList { get; set; } = null!;

        [Required]
        public int TmdbId { get; set; }

        public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    }
}