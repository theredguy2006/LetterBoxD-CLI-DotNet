using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace LetterboxdClone.Models
{
    [Index(nameof(UserId), nameof(MovieId), IsUnique = true)]
    public class UserWdata
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public UsersData User { get; set; } = null!;

        [Required]
        public int MovieId { get; set; }  // TMDB movie id

        public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    }
}