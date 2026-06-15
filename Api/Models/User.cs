using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Models
{
    [Table("users")]
    public class User
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("name")]
        public string Name { get; set; } = string.Empty;

        [Column("zitadel_id")]
        public string? ZitadelId { get; set; }

        [Column("email")]
        public string Email { get; set; } = string.Empty;

        [Column("last_updated")]
        public DateTime LastUpdated { get; set; }

        [Column("added_date")]
        public DateOnly? AddedDate { get; set; }

        [Column("is_admin")]
        public bool IsAdmin { get; set; }

        public ICollection<CompanyUser> CompanyUsers { get; set; } = new List<CompanyUser>();
    }
}