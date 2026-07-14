namespace MarufMallForShop.Models.ModelsForClients
{
    public class BookmarksModel
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int ProductId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
