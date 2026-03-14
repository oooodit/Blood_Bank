using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Blood_Bank.Models
{
    public class SeekerRequestViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Please select request type.")]
        public string RequestType { get; set; }

        [Required(ErrorMessage = "Patient name is required.")]
        [StringLength(100)]
        [RegularExpression(@"^[A-Za-z\s]+$", ErrorMessage = "Patient name should contain only letters and spaces.")]
        public string PatientName { get; set; }

        [StringLength(150)]
        public string HospitalName { get; set; }

        [Required(ErrorMessage = "Please select blood group.")]
        public string BloodGroup { get; set; }

        [Required(ErrorMessage = "Please enter required units.")]
        [Range(1, 10, ErrorMessage = "Required units must be between 1 and 10.")]
        public int UnitsRequired { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (RequestType == "Hospital" && string.IsNullOrWhiteSpace(HospitalName))
            {
                yield return new ValidationResult(
                    "Hospital name is required for hospital requests.",
                    new[] { nameof(HospitalName) });
            }
        }
    }
}
