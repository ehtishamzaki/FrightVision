using System.ComponentModel.DataAnnotations;

namespace FrightVision.Licensing
{
    public interface ILicensingProvider
    {
        DateTime? ExpiryDate { get; }

        string? Message { get; }

        void Activate();

        bool IsActive { get; }

        [StringLength(7)]
        string? DongleIdentifier { get; }
    }
}
