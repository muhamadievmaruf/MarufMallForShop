namespace MarufMallForClients.Models
{
    public class CategoryModel
    {
        public int Id { get; set; }
        public string Name { get; set; }    
        public int ParentId { get; set; }
        public string ImageUrl { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
