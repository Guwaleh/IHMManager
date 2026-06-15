using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Api.Models
{
    [Table("companies")]
    public class Company : IAuditable
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("name")]
        public string Name { get; set; } = string.Empty;

        public ICollection<Vessel> Vessels { get; set; } = new List<Vessel>();

        public ICollection<CompanyUser> CompanyUsers { get; set; } = new List<CompanyUser>();

        [Column("added_date")]
        public DateOnly? AddedDate { get; set; }

        [Column("last_updated")]
        public DateTime LastUpdated { get; set; }
    }
}