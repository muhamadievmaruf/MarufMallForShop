namespace MarufMallForShop.Dtos
{
    public class UpdateProductPhotosDto
    {
        public int ProductId { get; set; }
        public List<int>? ExistingPhotoIds { get; set; }
        public List<IFormFile>? NewPhotos { get; set; }
    }
}
