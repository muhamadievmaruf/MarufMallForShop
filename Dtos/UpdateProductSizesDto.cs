namespace MarufMallForShop.Dtos
{
    public class UpdateProductSizesDto
    {
        public int ProductId { get; set; }

        public List<int> ExistingSizeIds { get; set; }
        public List<string> Sizes { get; set; }
    }
}
