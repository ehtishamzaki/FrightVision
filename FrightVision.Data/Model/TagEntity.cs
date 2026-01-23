using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FrightVision.Data.Model
{
    [Table("Tag")]
    [Index(nameof(EPC), IsUnique = true)]
    public class TagEntity
    {
        [Key]
        public int Id { get; set; }

        public string EPC { get; set; }

        public string Label { get; set; }

        public ICollection<EventEntity> Events { get; set; }

        public virtual ICollection<SessionEntity> Sessions { get; set; }

    }
}
