using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Blood_Bank.Models
{
    public class CampFormViewModel : IValidatableObject
    {
        public int CampId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [Required]
        [StringLength(150)]
        public string Location { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime? StartDate { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime? EndDate { get; set; }

        [Required]
        [StringLength(100)]
        public string Organizer { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (StartDate.HasValue && EndDate.HasValue && EndDate <= StartDate)
            {
                yield return new ValidationResult(
                    "End date and time must be later than start date and time.",
                    new[] { nameof(EndDate) });
            }
        }
    }
}
