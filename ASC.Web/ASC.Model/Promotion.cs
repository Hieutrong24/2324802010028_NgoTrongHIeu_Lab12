using System.ComponentModel.DataAnnotations;

namespace ASC.Model
{
    public class Promotion : BaseEntity
    {
        [Required]
        [MaxLength(150)]
        [Display(Name = "Promotion Title")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(1000)]
        [Display(Name = "Description")]
        public string Description { get; set; } = string.Empty;

        [MaxLength(50)]
        [Display(Name = "Promotion Code")]
        public string PromotionCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        [Display(Name = "Discount Type")]
        public string DiscountType { get; set; } = "Percent";

        [Range(0, double.MaxValue)]
        [Display(Name = "Discount Value")]
        public decimal DiscountValue { get; set; }

        [Required]
        [Display(Name = "Start Date")]
        public DateTime StartDate { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "End Date")]
        public DateTime EndDate { get; set; } = DateTime.Now.AddDays(30);

        [Display(Name = "Is Active")]
        public bool IsActive { get; set; } = true;
    }
}
