namespace AccountService.DataModels
{
    public class UserHealthInfoModel
    {
        public Guid Id { get; set; } // EF Core finds this automatically
        public Guid UserID { get; set; }
        public int Weight { get; set; }
        public int Height { get; set; }
        public int HeartRateMax { get; set; }
    }
}
