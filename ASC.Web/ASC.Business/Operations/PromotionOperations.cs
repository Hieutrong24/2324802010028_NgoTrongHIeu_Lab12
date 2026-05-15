using ASC.Business.Interfaces;
using ASC.DataAccess.Repository;
using ASC.Model;

namespace ASC.Business.Operations
{
    public class PromotionOperations : IPromotionOperations
    {
        private readonly IUnitOfWork _unitOfWork;

        public PromotionOperations(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public Task<List<Promotion>> GetAllPromotionsAsync()
        {
            var promotions = _unitOfWork.PromotionRepository
                .GetAll()
                .Where(x => !x.IsDeleted)
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            return Task.FromResult(promotions);
        }

        public Task<List<Promotion>> GetActivePromotionsAsync()
        {
            var now = DateTime.Now;

            var promotions = _unitOfWork.PromotionRepository
                .GetAll()
                .Where(x =>
                    !x.IsDeleted &&
                    x.IsActive &&
                    x.StartDate <= now &&
                    x.EndDate >= now)
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            return Task.FromResult(promotions);
        }

        public async Task<Promotion?> GetPromotionByIdAsync(string partitionKey, string rowKey)
        {
            var id = ResolveId(partitionKey, rowKey);

            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            var promotion = await _unitOfWork.PromotionRepository.GetByIdAsync(id);

            return promotion == null || promotion.IsDeleted ? null : promotion;
        }

        public async Task CreatePromotionAsync(Promotion promotion)
        {
            promotion.Id = string.IsNullOrWhiteSpace(promotion.Id)
                ? Guid.NewGuid().ToString()
                : promotion.Id;
            promotion.CreatedDate = DateTime.Now;
            promotion.IsDeleted = false;

            await _unitOfWork.PromotionRepository.AddAsync(promotion);
            await _unitOfWork.SaveAsync();
        }

        public async Task UpdatePromotionAsync(Promotion promotion)
        {
            var existingPromotion = await _unitOfWork.PromotionRepository
                .GetByIdAsync(promotion.Id);

            if (existingPromotion == null || existingPromotion.IsDeleted)
            {
                return;
            }

            existingPromotion.Title = promotion.Title;
            existingPromotion.Description = promotion.Description;
            existingPromotion.PromotionCode = promotion.PromotionCode;
            existingPromotion.DiscountType = promotion.DiscountType;
            existingPromotion.DiscountValue = promotion.DiscountValue;
            existingPromotion.StartDate = promotion.StartDate;
            existingPromotion.EndDate = promotion.EndDate;
            existingPromotion.IsActive = promotion.IsActive;
            existingPromotion.ModifiedDate = DateTime.Now;
            existingPromotion.ModifiedBy = promotion.ModifiedBy;

            _unitOfWork.PromotionRepository.Update(existingPromotion);
            await _unitOfWork.SaveAsync();
        }

        public async Task ActivatePromotionAsync(string partitionKey, string rowKey)
        {
            var promotion = await GetPromotionByIdAsync(partitionKey, rowKey);

            if (promotion == null)
            {
                return;
            }

            promotion.IsActive = true;
            promotion.ModifiedDate = DateTime.Now;
            _unitOfWork.PromotionRepository.Update(promotion);
            await _unitOfWork.SaveAsync();
        }

        public async Task DeactivatePromotionAsync(string partitionKey, string rowKey)
        {
            var promotion = await GetPromotionByIdAsync(partitionKey, rowKey);

            if (promotion == null)
            {
                return;
            }

            promotion.IsActive = false;
            promotion.ModifiedDate = DateTime.Now;
            _unitOfWork.PromotionRepository.Update(promotion);
            await _unitOfWork.SaveAsync();
        }

        public async Task<bool> DeletePromotionAsync(string id)
        {
            var promotion = await _unitOfWork.PromotionRepository.GetByIdAsync(id);

            if (promotion == null)
            {
                return false;
            }

            promotion.IsDeleted = true;
            promotion.ModifiedDate = DateTime.Now;

            _unitOfWork.PromotionRepository.Update(promotion);

            return await _unitOfWork.SaveAsync() > 0;
        }

        private static string ResolveId(string partitionKey, string rowKey)
        {
            return !string.IsNullOrWhiteSpace(rowKey) ? rowKey : partitionKey;
        }
    }
}
