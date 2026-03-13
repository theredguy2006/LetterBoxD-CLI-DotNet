using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace LetterboxdClone.Models
{
    [Index(nameof(UserId), nameof(TmdbId), IsUnique = true)]
    public class MovieRating
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public UsersData User { get; set; } = null!;

        [Required]
        public int TmdbId { get; set; }

        [Required]
        [Range(1, 10)]
        public int Rating { get; set; }

        public DateTime RatedAt { get; set; } = DateTime.UtcNow;
    }
}