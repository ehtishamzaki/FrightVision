using System.ComponentModel.DataAnnotations;

namespace FrightVision.Data.Model
{
    public class SessionEntity
    {
        [Key]
        public Guid Id { get; set; }

        public string SessionCode { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? TelephoneNumber { get; set; }

        [DataType(DataType.Date)]
        public DateTime? Created { get; set; }

        [DataType(DataType.Date)]
        public DateTime? Start { get; set; }

        [DataType(DataType.Date)]
        public DateTime? End { get; set; }

        [DataType(DataType.Date)]
        public DateTime? PaymentAt { get; set; }

        #region Navigation

        public virtual ICollection<ClipEntity> Clips { get; set; }

        public virtual ICollection<TagEntity> Tags { get; set; }

        #endregion
    }
}
