using DisasterRescueSystem.Data;
using DisasterRescueSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace DisasterRescueSystem.Services;

public record NearbyAgency(int AgencyId, string Name, string Category, double DistanceKm, string Status, int AvailableTeams, int AvailableResources, string Contact);

public interface INearbyAgencyService
{
    Task<IReadOnlyList<NearbyAgency>> FindNearbyAsync(double latitude, double longitude, double radiusKm);
}

public class NearbyAgencyService : INearbyAgencyService
{
    private readonly ApplicationDbContext _db;
    public NearbyAgencyService(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<NearbyAgency>> FindNearbyAsync(double latitude, double longitude, double radiusKm)
    {
        var agencies = await _db.Agencies.Include(x => x.Resources).Include(x => x.Locations)
            .Where(x => x.Status == AgencyStatus.Approved).ToListAsync();

        return agencies.Select(a =>
        {
            var location = a.Locations.OrderByDescending(x => x.UpdatedAt).FirstOrDefault();
            var lat = location?.Latitude ?? a.Latitude;
            var lng = location?.Longitude ?? a.Longitude;
            var distance = Haversine(latitude, longitude, lat, lng);
            return new NearbyAgency(a.Id, a.Name, a.Category, distance,
                a.IsOperational ? "Operational" : "Unavailable",
                a.Resources.Sum(x => x.AvailableQuantity > 0 ? 1 : 0),
                a.Resources.Sum(x => x.AvailableQuantity), a.ContactNumber);
        }).Where(x => x.DistanceKm <= radiusKm)
          .OrderByDescending(x => x.AvailableResources)
          .ThenBy(x => x.DistanceKm).ToList();
    }

    private static double Haversine(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusKm = 6371;
        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);
        lat1 = DegreesToRadians(lat1);
        lat2 = DegreesToRadians(lat2);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2) * Math.Cos(lat1) * Math.Cos(lat2);
        return 2 * earthRadiusKm * Math.Atan2(Math.Sqrt(h), Math.Sqrt(1 - h));
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;
}
