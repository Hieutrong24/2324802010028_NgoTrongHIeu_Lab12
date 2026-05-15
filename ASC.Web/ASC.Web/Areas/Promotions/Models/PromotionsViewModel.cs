namespace ASC.Web.Areas.Promotions.Models
{
    public class PromotionsViewModel
    {
        public List<PromotionViewModel> Promotions { get; set; } = new();

        public PromotionViewModel Promotion { get; set; } = new();
    }
}
