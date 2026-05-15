using ASC.Model;

namespace ASC.Business.Interfaces
{
    public interface IPromotionOperations
    {
        Task<List<Promotion>> GetAllPromotionsAsync();

        Task<List<Promotion>> GetActivePromotionsAsync();

        Task<Promotion?> GetPromotionByIdAsync(string partitionKey, string rowKey);

        Task CreatePromotionAsync(Promotion promotion);

        Task UpdatePromotionAsync(Promotion promotion);

        Task ActivatePromotionAsync(string partitionKey, string rowKey);

        Task DeactivatePromotionAsync(string partitionKey, string rowKey);

        Task<bool> DeletePromotionAsync(string id);
    }
}
