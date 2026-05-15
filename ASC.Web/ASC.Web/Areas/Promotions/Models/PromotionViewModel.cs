using System.ComponentModel.DataAnnotations;

namespace ASC.Web.Areas.Promotions.Models
{
    public class PromotionViewModel : IValidatableObject
    {
        public string? Id { get; set; }

        [Required(ErrorMessage = "Title is required.")]
        [MaxLength(150, ErrorMessage = "Title cannot exceed 150 characters.")]
        [Display(Name = "Title")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Description is required.")]
        [MaxLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
        [Display(Name = "Description")]
        public string Description { get; set; } = string.Empty;

        [MaxLength(50, ErrorMessage = "Promotion code cannot exceed 50 characters.")]
        [Display(Name = "Promotion Code")]
        public string PromotionCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Discount type is required.")]
        [Display(Name = "Discount Type")]
        public string DiscountType { get; set; } = "Percent";

        [Range(0, double.MaxValue, ErrorMessage = "Discount value must be greater than or equal to 0.")]
        [Display(Name = "Discount Value")]
        public decimal DiscountValue { get; set; }

        [Required(ErrorMessage = "Start date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Start Date")]
        public DateTime StartDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "End date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "End Date")]
        public DateTime EndDate { get; set; } = DateTime.Now.AddDays(30);

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (StartDate > EndDate)
            {
                yield return new ValidationResult(
                    "Start date cannot be greater than end date.",
                    new[] { nameof(StartDate), nameof(EndDate) });
            }

            if (DiscountType == "Percent" && DiscountValue > 100)
            {
                yield return new ValidationResult(
                    "Percent discount value cannot be greater than 100.",
                    new[] { nameof(DiscountValue) });
            }
        }
    }
}
