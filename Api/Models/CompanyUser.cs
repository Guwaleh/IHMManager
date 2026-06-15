using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Models
{
    [Table("company_users")]
    public class CompanyUser
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("user_id")]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Column("companyrole")]
        public CompanyRole Role { get; set; }

        [Column("company_id")]
        public int CompanyId { get; set; }

        [ForeignKey("CompanyId")]
        public Company? Company { get; set; }

        public DateTime JoinedAt { get; set; }
    }

    public enum CompanyRole
    {
        Spectator = 0,  // Read-only access — cannot create, edit or delete anything
        Manager = 1,    // Can edit vessels, add components
        Admin = 2       // Can do everything, plus invite/remove other users
    }
}