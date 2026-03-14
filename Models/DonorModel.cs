using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Blood_Bank.Models
{
    public class DonorModel : IValidatableObject
    {
        public int DonorId { get; set; }

        [Required]
        [StringLength(100)]
        [RegularExpression(@"^[A-Za-z\s]+$", ErrorMessage = "Name should contain only letters and spaces.")]
        public string Name { get; set; }

        [Required]
        [Range(18, 60, ErrorMessage = "Age must be between 18 and 60.")]
        public int Age { get; set; }

        [Required]
        public string Gender { get; set; }

        [Required]
        public string BloodGroup { get; set; }

        [Required]
        [RegularExpression(@"^[6-9]\d{9}$", ErrorMessage = "Enter a valid 10-digit mobile number.")]
        public string MobileNumber { get; set; }

        [Required]
        [StringLength(100)]
        public string City { get; set; }

        [Required(ErrorMessage = "Please select whether you have donated before.")]
        public bool? HasDonatedBefore { get; set; }

        [DataType(DataType.Date)]
        public DateTime? LastDonationDate { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (HasDonatedBefore == true && !LastDonationDate.HasValue)
            {
                yield return new ValidationResult(
                    "Last donation date is required if you have donated before.",
                    new[] { nameof(LastDonationDate) });
            }

            if (LastDonationDate.HasValue && LastDonationDate.Value.Date > DateTime.Today)
            {
                yield return new ValidationResult(
                    "Last donation date cannot be in the future.",
                    new[] { nameof(LastDonationDate) });
            }
        }
    }
}
