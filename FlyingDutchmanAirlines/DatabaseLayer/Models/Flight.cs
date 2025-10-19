using System.Collections.Generic;

namespace FlyingDutchmanAirlines.DatabaseLayer.Models
{
    public partial class Flight
    {
        public Flight()
        {
            Booking = new HashSet<Booking>();
        }
        // PRIMARY KEY
        public int FlightNumber { get; set; }

        // TWO FOREIGN KEYS to the SAME table (Airport)
        public int Origin { get; set; } // ← FK #1: Origin 
        public int Destination { get; set; } // ← FK #2: Destination
        public Airport OriginNavigation { get; set; }
        public Airport DestinationNavigation { get; set; }

        // INVERSE NAVIGATION PROPERTY (collection)
        public virtual ICollection<Booking> Booking { get; set; } // All bookings for this flight
    }
}
