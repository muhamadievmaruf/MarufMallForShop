namespace MarufMallForShop.Models.ModelsForClients
{
    public class SearchHistoryModel
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Query { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
