using Microsoft.AspNetCore.Http;

namespace MarufMallForShop.Dtos.ImageSearch
{
    public class ImageSearchRequestDto
    {
        public IFormFile Image { get; set; } = default!;
        public int Limit { get; set; } = 5;
        public double MinSimilarityPercent { get; set; } = 55;
    }
}
