namespace AccountService.DTOs
{
    public class UserHealthInfo
    {
        public Guid UserId { get; set; }
        public int Weight { get; set; }
        public int Height { get; set; }
        public int HeartRateMax { get; set; }
    }
}
