namespace TraGo.Models
{
    public enum TrainClass
    {
        Ekonomi,
        Bisnis,
        Eksekutif
    }

    public class Station
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
    }

    public class Train
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public TrainClass Class { get; set; }
        public int TotalSeats { get; set; }
    }

    public class Schedule
    {
        public int Id { get; set; }
        public int TrainId { get; set; }
        public string TrainName { get; set; } = string.Empty;
        public TrainClass TrainClass { get; set; }
        public int OriginStationId { get; set; }
        public string OriginCode { get; set; } = string.Empty;
        public string OriginName { get; set; } = string.Empty;
        public int DestinationStationId { get; set; }
        public string DestinationCode { get; set; } = string.Empty;
        public string DestinationName { get; set; } = string.Empty;
        public DateTime DepartureTime { get; set; }
        public DateTime ArrivalTime { get; set; }
        public decimal Price { get; set; }
        public int TotalSeats { get; set; }
        public int AvailableSeats { get; set; }
    }

    public class ScheduleSeat
    {
        public int Id { get; set; }
        public int ScheduleId { get; set; }
        public string SeatNumber { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
    }
}
