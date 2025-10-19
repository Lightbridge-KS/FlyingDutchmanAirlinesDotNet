namespace FlyingDutchmanAirlines.DatabaseLayer.Models
{
    public partial class Booking
    {
        public int BookingId { get; set; }

        // FOREIGN KEY PROPERTY (scalar value)
        public int FlightNumber { get; set; } // Store FK value
        public int? CustomerId { get; set; }

        public Customer Customer { get; set; }

        // NAVIGATION PROPERTY (reference to related entity)
        public Flight FlightNumberNavigation { get; set; } // References the Flight
    }
}
