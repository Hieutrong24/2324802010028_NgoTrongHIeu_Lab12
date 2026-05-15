using ASC.Model;
using AutoMapper;

namespace ASC.Web.Areas.Promotions.Models
{
    public class PromotionMappingProfile : Profile
    {
        public PromotionMappingProfile()
        {
            CreateMap<Promotion, PromotionViewModel>().ReverseMap();
        }
    }
}
